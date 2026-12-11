using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TranslatorApp.Models;

namespace TranslatorApp.Services
{
    /// <summary>
    /// MyMemory Translated API (ücretsiz, anahtarsız) üzerinden çeviri yapan servis.
    /// HttpClient ile asenkron GET isteği atar, dönen JSON'u System.Text.Json ile çözümler.
    /// </summary>
    public class CeviriServisi : ICeviriServisi
    {
        private const string TemelAdres = "https://api.mymemory.translated.net/get";

        // HttpClient tek örnek olarak paylaşılır (her istekte yeni örnek soket tüketir).
        private static readonly HttpClient Istemci = new()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        static CeviriServisi()
        {
            Istemci.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
        }

        public string SaglayiciAdi => "MyMemory Translated API";

        // MyMemory ücretsiz kullanımda tek istekte 500 bayt sınırı uygular.
        public int MaksimumKarakter => 500;

        public async Task<TranslationResult> CevirAsync(string metin, string kaynakDil, string hedefDil,
            CancellationToken iptal = default)
        {
            var sonuc = new TranslationResult
            {
                SourceText = metin ?? string.Empty,
                SourceLanguageCode = kaynakDil,
                TargetLanguageCode = hedefDil,
                ProviderName = SaglayiciAdi
            };

            // --- Girdi doğrulama ---
            string? girdiHatasi = GirdiyiDogrula(metin, kaynakDil, hedefDil);
            if (girdiHatasi != null)
            {
                sonuc.ErrorMessage = girdiHatasi;
                return sonuc;
            }

            var kronometre = Stopwatch.StartNew();
            try
            {
                string adres = $"{TemelAdres}?q={Uri.EscapeDataString(metin!.Trim())}" +
                               $"&langpair={ApiDilKodu(kaynakDil)}|{ApiDilKodu(hedefDil)}";

                using HttpResponseMessage yanit = await Istemci.GetAsync(adres, iptal).ConfigureAwait(false);

                if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    sonuc.ErrorMessage = "Günlük ücretsiz çeviri kotası doldu. Lütfen daha sonra tekrar deneyin.";
                    return sonuc;
                }
                if (!yanit.IsSuccessStatusCode)
                {
                    sonuc.ErrorMessage = $"Çeviri servisi hata döndürdü (HTTP {(int)yanit.StatusCode}). " +
                                         "Lütfen biraz sonra tekrar deneyin.";
                    return sonuc;
                }

                string json = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false);
                JsonuCozumle(json, sonuc);
            }
            catch (OperationCanceledException) when (iptal.IsCancellationRequested)
            {
                sonuc.ErrorMessage = "Çeviri isteği kullanıcı tarafından iptal edildi.";
            }
            catch (TaskCanceledException)
            {
                // İptal istenmediği hâlde iptal → HttpClient zaman aşımı.
                sonuc.IsNetworkError = true;
                sonuc.ErrorMessage = "Çeviri servisi zamanında yanıt vermedi (zaman aşımı). " +
                                     "İnternet bağlantınızı kontrol edip tekrar deneyin.";
            }
            catch (HttpRequestException ex)
            {
                sonuc.IsNetworkError = true;
                sonuc.ErrorMessage = AgHatasiMesaji(ex);
            }
            catch (JsonException)
            {
                sonuc.ErrorMessage = "Çeviri servisinden beklenmeyen biçimde bir yanıt alındı.";
            }
            finally
            {
                kronometre.Stop();
                sonuc.ElapsedMs = kronometre.ElapsedMilliseconds;
                sonuc.Timestamp = DateTime.Now;
            }

            return sonuc;
        }

        /// <summary>Girdi geçersizse kullanıcıya gösterilecek mesajı, geçerliyse null döner.</summary>
        public string? GirdiyiDogrula(string? metin, string? kaynakDil, string? hedefDil)
        {
            if (string.IsNullOrWhiteSpace(metin))
                return "Lütfen çevrilecek bir metin girin.";
            if (metin.Trim().Length > MaksimumKarakter)
                return $"Metin en fazla {MaksimumKarakter} karakter olabilir (şu an {metin.Trim().Length}).";
            if (string.IsNullOrWhiteSpace(kaynakDil) || string.IsNullOrWhiteSpace(hedefDil))
                return "Lütfen kaynak ve hedef dili seçin.";
            if (string.Equals(kaynakDil, hedefDil, StringComparison.OrdinalIgnoreCase))
                return "Kaynak ve hedef dil aynı olamaz.";
            return null;
        }

        /// <summary>
        /// MyMemory JSON yanıtını çözümler. Not: API bazı alanları (responseStatus, quality)
        /// kimi zaman sayı kimi zaman metin olarak döndürdüğü için JsonDocument ile esnek okunur.
        /// </summary>
        internal static void JsonuCozumle(string json, TranslationResult sonuc)
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            JsonElement kok = belge.RootElement;

            int durum = SayiOku(kok, "responseStatus", 200);
            if (durum != 200)
            {
                string detay = MetinOku(kok, "responseDetails");
                sonuc.ErrorMessage = durum == 429 || detay.Contains("QUOTA", StringComparison.OrdinalIgnoreCase)
                                     || detay.Contains("ALL AVAILABLE FREE", StringComparison.OrdinalIgnoreCase)
                    ? "Günlük ücretsiz çeviri kotası doldu. Lütfen daha sonra tekrar deneyin."
                    : $"Çeviri servisi isteği reddetti: {(string.IsNullOrWhiteSpace(detay) ? "bilinmeyen hata" : detay)}";
                return;
            }

            if (!kok.TryGetProperty("responseData", out JsonElement veri) ||
                string.IsNullOrWhiteSpace(MetinOku(veri, "translatedText")))
            {
                sonuc.ErrorMessage = "Servis boş bir çeviri döndürdü.";
                return;
            }

            sonuc.TranslatedText = WebUtility.HtmlDecode(MetinOku(veri, "translatedText")).Trim();
            sonuc.IsSuccess = true;

            if (kok.TryGetProperty("matches", out JsonElement eslesmeler) &&
                eslesmeler.ValueKind == JsonValueKind.Array)
            {
                var liste = new List<DictionaryMatch>();
                foreach (JsonElement e in eslesmeler.EnumerateArray())
                {
                    string ceviri = WebUtility.HtmlDecode(MetinOku(e, "translation")).Trim();
                    if (string.IsNullOrWhiteSpace(ceviri)) continue;

                    liste.Add(new DictionaryMatch
                    {
                        Segment = WebUtility.HtmlDecode(MetinOku(e, "segment")).Trim(),
                        Translation = ceviri,
                        MatchQuality = Math.Round(OndalikOku(e, "match") * 100, 0),
                        CreatedBy = MetinOku(e, "created-by")
                    });
                }

                // Aynı çevirinin tekrarlarını ayıkla, en yüksek eşleşmeyi öne al.
                sonuc.AlternativeMatches = liste
                    .GroupBy(m => m.Translation, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.OrderByDescending(m => m.MatchQuality).First())
                    .OrderByDescending(m => m.MatchQuality)
                    .ToList();
            }
        }

        /// <summary>Uygulamadaki dil kodunu MyMemory'nin beklediği koda dönüştürür.</summary>
        private static string ApiDilKodu(string kod) => kod.ToLowerInvariant() switch
        {
            "zh" => "zh-CN",
            _ => kod.ToLowerInvariant()
        };

        private static string AgHatasiMesaji(HttpRequestException ex)
        {
            if (ex.InnerException is SocketException soket)
            {
                return soket.SocketErrorCode switch
                {
                    SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain =>
                        "Çeviri sunucusuna ulaşılamadı. İnternet bağlantınız yok gibi görünüyor; " +
                        "bağlantınızı kontrol edip tekrar deneyin.",
                    _ => "Çeviri sunucusuyla bağlantı kurulamadı. İnternet bağlantınızı kontrol edip tekrar deneyin."
                };
            }
            return "Ağ hatası nedeniyle çeviri yapılamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.";
        }

        // --- Esnek JSON okuma yardımcıları ---

        private static string MetinOku(JsonElement e, string ad)
        {
            if (!e.TryGetProperty(ad, out JsonElement d)) return string.Empty;
            return d.ValueKind switch
            {
                JsonValueKind.String => d.GetString() ?? string.Empty,
                JsonValueKind.Number => d.GetRawText(),
                _ => string.Empty
            };
        }

        private static double OndalikOku(JsonElement e, string ad)
        {
            if (!e.TryGetProperty(ad, out JsonElement d)) return 0;
            if (d.ValueKind == JsonValueKind.Number && d.TryGetDouble(out double sayi)) return sayi;
            if (d.ValueKind == JsonValueKind.String &&
                double.TryParse(d.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out sayi)) return sayi;
            return 0;
        }

        private static int SayiOku(JsonElement e, string ad, int varsayilan)
        {
            if (!e.TryGetProperty(ad, out JsonElement d)) return varsayilan;
            if (d.ValueKind == JsonValueKind.Number && d.TryGetInt32(out int sayi)) return sayi;
            if (d.ValueKind == JsonValueKind.String && int.TryParse(d.GetString(), out sayi)) return sayi;
            return varsayilan;
        }
    }
}
