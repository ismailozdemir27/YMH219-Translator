using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TranslatorApp.Models;

namespace TranslatorApp.Services
{
    /// <summary>
    /// Harici çeviri web servisine (MyMemory Translated API) HttpClient ve async/await ile bağlanarak
    /// metin çevirisi yapan, JSON cevabını System.Text.Json ile çözümleyen ve ağ hatalarını yöneten servis.
    /// </summary>
    public class CeviriServisi : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        /// <summary>
        /// Çevrimdışı hata yönetimini arayüzden veya testten kolayca doğrulamak için simülasyon anahtarı.
        /// </summary>
        public bool SimulateOfflineMode { get; set; } = false;

        public event Action<string>? OnLog;

        public CeviriServisi(HttpClient? httpClient = null)
        {
            if (httpClient != null)
            {
                _httpClient = httpClient;
                _ownsHttpClient = false;
            }
            else
            {
                _httpClient = new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(20)
                };
                _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0 (.NET 8 WinForms)");
                _ownsHttpClient = true;
            }
        }

        /// <summary>
        /// Verilen metni kaynak dilden hedef dile asenkron olarak çevirir (UI thread'ini bloklamaz).
        /// </summary>
        public async Task<TranslationResult> TranslateAsync(
            string text,
            string sourceLangCode,
            string targetLangCode,
            CancellationToken cancellationToken = default)
        {
            var result = new TranslationResult
            {
                SourceText = text?.Trim() ?? string.Empty,
                SourceLanguageCode = sourceLangCode,
                TargetLanguageCode = targetLangCode,
                Timestamp = DateTime.Now
            };

            if (string.IsNullOrWhiteSpace(result.SourceText))
            {
                result.IsSuccess = false;
                result.ErrorMessage = "Lütfen çevrilecek bir metin veya kelime giriniz.";
                return result;
            }

            if (string.Equals(sourceLangCode, targetLangCode, StringComparison.OrdinalIgnoreCase))
            {
                result.IsSuccess = true;
                result.TranslatedText = result.SourceText;
                result.ElapsedMs = 0;
                return result;
            }

            if (SimulateOfflineMode)
            {
                result.IsSuccess = false;
                result.IsNetworkError = true;
                result.ErrorMessage = "İnternet bağlantısı yok (Çevrimdışı mod). Lütfen bağlantınızı kontrol edip tekrar deneyin.";
                OnLog?.Invoke("[Çevrimdışı] API isteği ağ bağlantısı olmadığı için başarısız oldu.");
                return result;
            }

            var sw = Stopwatch.StartNew();

            try
            {
                // MyMemory API tek istekte ~500 byte önerir; uzun metinleri satır/cümle bazlı bölelim
                var chunks = SplitIntoChunks(result.SourceText, 450);
                var translatedChunks = new List<string>(chunks.Count);
                var matches = new List<DictionaryMatch>();

                foreach (var chunk in chunks)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string encodedText = Uri.EscapeDataString(chunk);
                    string langPair = Uri.EscapeDataString($"{sourceLangCode}|{targetLangCode}");
                    string requestUrl = $"https://api.mymemory.translated.net/get?q={encodedText}&langpair={langPair}";

                    OnLog?.Invoke($"API isteği gönderiliyor: {sourceLangCode} -> {targetLangCode} ({chunk.Length} karakter)");

                    using HttpResponseMessage response = await _httpClient.GetAsync(requestUrl, cancellationToken).ConfigureAwait(false);
                    string jsonBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                    if (!response.IsSuccessStatusCode)
                    {
                        sw.Stop();
                        result.IsSuccess = false;
                        result.IsNetworkError = true;
                        result.ElapsedMs = sw.ElapsedMilliseconds;
                        result.ErrorMessage = $"Çeviri servisi HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) hatası döndürdü.";
                        return result;
                    }

                    using JsonDocument doc = JsonDocument.Parse(jsonBody);
                    JsonElement root = doc.RootElement;

                    int responseStatus = 200;
                    if (root.TryGetProperty("responseStatus", out JsonElement statusEl))
                    {
                        if (statusEl.ValueKind == JsonValueKind.Number)
                            responseStatus = statusEl.GetInt32();
                        else if (statusEl.ValueKind == JsonValueKind.String && int.TryParse(statusEl.GetString(), out int parsed))
                            responseStatus = parsed;
                    }

                    if (!root.TryGetProperty("responseData", out JsonElement responseData) ||
                        !responseData.TryGetProperty("translatedText", out JsonElement translatedEl))
                    {
                        sw.Stop();
                        result.IsSuccess = false;
                        result.ElapsedMs = sw.ElapsedMilliseconds;
                        result.ErrorMessage = "Sunucudan beklenen JSON çeviri yanıtı alınamadı.";
                        return result;
                    }

                    string? translatedSegment = WebUtility.HtmlDecode(translatedEl.GetString() ?? string.Empty);

                    if (responseStatus != 200 && responseStatus != 0)
                    {
                        string details = root.TryGetProperty("responseDetails", out JsonElement detailsEl)
                            ? detailsEl.GetString() ?? translatedSegment
                            : translatedSegment;
                        sw.Stop();
                        result.IsSuccess = false;
                        result.ElapsedMs = sw.ElapsedMilliseconds;
                        result.ErrorMessage = $"API Uyarısı ({responseStatus}): {details}";
                        return result;
                    }

                    translatedChunks.Add(translatedSegment ?? string.Empty);

                    // Sözlük anlamları / alternatif eşleşmeleri çözümle
                    if (matches.Count == 0 && root.TryGetProperty("matches", out JsonElement matchesEl) && matchesEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement item in matchesEl.EnumerateArray())
                        {
                            string seg = WebUtility.HtmlDecode(item.TryGetProperty("segment", out var sEl) ? sEl.GetString() ?? "" : "");
                            string trans = WebUtility.HtmlDecode(item.TryGetProperty("translation", out var tEl) ? tEl.GetString() ?? "" : "");
                            string creator = item.TryGetProperty("created-by", out var cEl) ? cEl.GetString() ?? "Topluluk" : "Topluluk";

                            double quality = 0;
                            if (item.TryGetProperty("match", out var mEl))
                            {
                                if (mEl.ValueKind == JsonValueKind.Number) quality = mEl.GetDouble();
                                else if (mEl.ValueKind == JsonValueKind.String && double.TryParse(mEl.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double q))
                                    quality = q;
                            }

                            if (!string.IsNullOrWhiteSpace(trans) &&
                                !matches.Any(x => x.Translation.Equals(trans, StringComparison.OrdinalIgnoreCase)))
                            {
                                matches.Add(new DictionaryMatch
                                {
                                    Segment = seg,
                                    Translation = trans,
                                    MatchQuality = quality,
                                    CreatedBy = string.IsNullOrWhiteSpace(creator) ? "MyMemory" : creator
                                });
                            }
                        }
                    }
                }

                sw.Stop();
                result.IsSuccess = true;
                result.TranslatedText = string.Join(" ", translatedChunks).Trim();
                result.AlternativeMatches = matches.OrderByDescending(m => m.MatchQuality).Take(10).ToList();
                result.ElapsedMs = sw.ElapsedMilliseconds;

                OnLog?.Invoke($"Çeviri başarılı ({result.ElapsedMs} ms, {result.AlternativeMatches.Count} sözlük eşleşmesi).");
                return result;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                result.IsSuccess = false;
                result.IsNetworkError = true;
                result.ElapsedMs = sw.ElapsedMilliseconds;
                result.ErrorMessage = "Çeviri isteği zaman aşımına uğradı veya kullanıcı tarafından iptal edildi.";
                return result;
            }
            catch (HttpRequestException ex)
            {
                sw.Stop();
                result.IsSuccess = false;
                result.IsNetworkError = true;
                result.ElapsedMs = sw.ElapsedMilliseconds;
                result.ErrorMessage = $"Ağ bağlantı hatası: Çeviri sunucusuna ulaşılamadı. Lütfen internet bağlantınızı kontrol edin.\nDetay: {ex.Message}";
                OnLog?.Invoke($"[Ağ Hatası] {ex.Message}");
                return result;
            }
            catch (JsonException ex)
            {
                sw.Stop();
                result.IsSuccess = false;
                result.ElapsedMs = sw.ElapsedMilliseconds;
                result.ErrorMessage = $"API yanıtı JSON biçiminde çözümlenemedi: {ex.Message}";
                return result;
            }
            catch (Exception ex)
            {
                sw.Stop();
                result.IsSuccess = false;
                result.ElapsedMs = sw.ElapsedMilliseconds;
                result.ErrorMessage = $"Beklenmeyen bir çeviri hatası oluştu: {ex.Message}";
                return result;
            }
        }

        private static List<string> SplitIntoChunks(string text, int maxChunkSize)
        {
            var chunks = new List<string>();
            if (text.Length <= maxChunkSize)
            {
                chunks.Add(text);
                return chunks;
            }

            int offset = 0;
            while (offset < text.Length)
            {
                int remaining = text.Length - offset;
                if (remaining <= maxChunkSize)
                {
                    chunks.Add(text.Substring(offset).Trim());
                    break;
                }

                int splitAt = text.LastIndexOfAny(new[] { '.', '!', '?', '\n', ' ' }, offset + maxChunkSize, maxChunkSize);
                if (splitAt <= offset)
                {
                    splitAt = offset + maxChunkSize;
                }

                chunks.Add(text.Substring(offset, splitAt - offset).Trim());
                offset = splitAt + 1;
            }

            return chunks.Where(c => !string.IsNullOrEmpty(c)).ToList();
        }

        public void Dispose()
        {
            if (_ownsHttpClient)
            {
                _httpClient.Dispose();
            }
        }
    }
}
