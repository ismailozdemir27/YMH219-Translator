using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using TranslatorApp.Models;

namespace TranslatorApp.Services
{
    /// <summary>
    /// Çeviri geçmişini bellekte tutar, JSON dosyasına kaydeder/yükler ve TXT/CSV olarak dışa aktarır.
    /// Dosya: %LocalAppData%\YMH219-Translator\translation_history.json
    /// </summary>
    public class GecmisServisi
    {
        private const int MaksimumKayit = 200;

        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Türkçe karakterler okunur kalsın
        };

        private readonly List<TranslationHistoryItem> _kayitlar = new();

        public string DosyaYolu { get; }

        /// <summary>Geçmiş her değiştiğinde tetiklenir (arayüz listeyi yenilesin diye).</summary>
        public event EventHandler? Degisti;

        public GecmisServisi(string? dosyaYolu = null)
        {
            DosyaYolu = dosyaYolu ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "YMH219-Translator", "translation_history.json");
        }

        /// <summary>Kayıtlar, en yeni en üstte olacak şekilde.</summary>
        public IReadOnlyList<TranslationHistoryItem> Kayitlar => _kayitlar;

        /// <summary>Dosyadan yükler. Dosya yoksa/bozuksa boş geçmişle devam eder; hata mesajı döner.</summary>
        public string? Yukle()
        {
            _kayitlar.Clear();
            try
            {
                if (File.Exists(DosyaYolu))
                {
                    string json = File.ReadAllText(DosyaYolu, Encoding.UTF8);
                    var liste = JsonSerializer.Deserialize<List<TranslationHistoryItem>>(json, JsonAyarlari);
                    if (liste != null)
                        _kayitlar.AddRange(liste.OrderByDescending(k => k.CreatedAt).Take(MaksimumKayit));
                }
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return $"Çeviri geçmişi okunamadı, boş geçmişle başlatıldı. ({ex.Message})";
            }
            finally
            {
                Degisti?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Başarılı bir çeviri sonucunu geçmişe ekler ve dosyaya kaydeder.</summary>
        public TranslationHistoryItem Ekle(TranslationResult sonuc)
        {
            var kayit = new TranslationHistoryItem
            {
                SourceLanguageCode = sonuc.SourceLanguageCode,
                TargetLanguageCode = sonuc.TargetLanguageCode,
                SourceLanguageName = LanguageOption.FindByCode(sonuc.SourceLanguageCode)?.TurkishName ?? sonuc.SourceLanguageCode,
                TargetLanguageName = LanguageOption.FindByCode(sonuc.TargetLanguageCode)?.TurkishName ?? sonuc.TargetLanguageCode,
                SourceText = sonuc.SourceText.Trim(),
                TranslatedText = sonuc.TranslatedText,
                CreatedAt = sonuc.Timestamp
            };

            // Aynı çeviri zaten en üstteyse tekrar ekleme.
            var ilk = _kayitlar.FirstOrDefault();
            if (ilk != null && ilk.SourceText == kayit.SourceText && ilk.PairDisplay == kayit.PairDisplay)
            {
                ilk.TranslatedText = kayit.TranslatedText;
                ilk.CreatedAt = kayit.CreatedAt;
                kayit = ilk;
            }
            else
            {
                _kayitlar.Insert(0, kayit);
                // Sınır aşılırsa favori olmayan en eski kayıtları at.
                while (_kayitlar.Count > MaksimumKayit)
                {
                    var eski = _kayitlar.LastOrDefault(k => !k.IsFavorite) ?? _kayitlar.Last();
                    _kayitlar.Remove(eski);
                }
            }

            Kaydet();
            return kayit;
        }

        public void FavoriDegistir(TranslationHistoryItem kayit)
        {
            kayit.IsFavorite = !kayit.IsFavorite;
            Kaydet();
        }

        public void Sil(TranslationHistoryItem kayit)
        {
            if (_kayitlar.Remove(kayit)) Kaydet();
        }

        public void Temizle()
        {
            _kayitlar.Clear();
            Kaydet();
        }

        /// <summary>Arama metni ve "yalnızca favoriler" seçeneğine göre filtreler.</summary>
        public IEnumerable<TranslationHistoryItem> Filtrele(string? arama, bool yalnizcaFavoriler)
        {
            IEnumerable<TranslationHistoryItem> sorgu = _kayitlar;
            if (yalnizcaFavoriler) sorgu = sorgu.Where(k => k.IsFavorite);
            if (!string.IsNullOrWhiteSpace(arama))
            {
                string a = arama.Trim();
                sorgu = sorgu.Where(k =>
                    k.SourceText.Contains(a, StringComparison.CurrentCultureIgnoreCase) ||
                    k.TranslatedText.Contains(a, StringComparison.CurrentCultureIgnoreCase));
            }
            return sorgu;
        }

        /// <summary>Geçmişi .txt veya .csv dosyasına aktarır (uzantıya göre biçim seçilir).</summary>
        public void DisaAktar(string hedefYol, IEnumerable<TranslationHistoryItem> kayitlar)
        {
            var sb = new StringBuilder();
            bool csv = Path.GetExtension(hedefYol).Equals(".csv", StringComparison.OrdinalIgnoreCase);

            if (csv)
            {
                sb.AppendLine("Tarih;Kaynak Dil;Hedef Dil;Kaynak Metin;Çeviri;Favori");
                foreach (var k in kayitlar)
                    sb.AppendLine(string.Join(";", k.FormattedDate, k.SourceLanguageName, k.TargetLanguageName,
                        CsvKacis(k.SourceText), CsvKacis(k.TranslatedText), k.IsFavorite ? "Evet" : "Hayır"));
            }
            else
            {
                sb.AppendLine("YMH219 Translator - Çeviri Geçmişi");
                sb.AppendLine($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}");
                sb.AppendLine(new string('=', 50));
                foreach (var k in kayitlar)
                {
                    sb.AppendLine($"[{k.FormattedDate}] {k.SourceLanguageName} → {k.TargetLanguageName}{(k.IsFavorite ? "  ★" : "")}");
                    sb.AppendLine($"  {k.SourceText}");
                    sb.AppendLine($"  ⇒ {k.TranslatedText}");
                    sb.AppendLine(new string('-', 50));
                }
            }

            // BOM'lu UTF-8: Excel'in Türkçe karakterleri doğru açması için.
            File.WriteAllText(hedefYol, sb.ToString(), new UTF8Encoding(true));
        }

        private void Kaydet()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DosyaYolu)!);
                File.WriteAllText(DosyaYolu, JsonSerializer.Serialize(_kayitlar, JsonAyarlari), Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Kaydedilemese bile uygulama çalışmaya devam eder; geçmiş bellekte kalır.
                System.Diagnostics.Debug.WriteLine($"Geçmiş kaydedilemedi: {ex.Message}");
            }
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        private static string CsvKacis(string deger)
        {
            string tekSatir = deger.Replace("\r", " ").Replace("\n", " ");
            return tekSatir.IndexOfAny(new[] { ';', '"' }) >= 0
                ? "\"" + tekSatir.Replace("\"", "\"\"") + "\""
                : tekSatir;
        }
    }
}
