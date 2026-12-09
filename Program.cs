using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using TranslatorApp.Models;
using TranslatorApp.Services;

namespace TranslatorApp
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana giriş noktası.
        /// --verify-api parametresi ile MyMemory API bağlantısı, JSON ayrıştırma, çevrimdışı hata yönetimi ve geçmiş dışa aktarma testleri çalıştırılabilir.
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            if (args != null && args.Any(a => a.Equals("--verify-api", StringComparison.OrdinalIgnoreCase)))
            {
                return RunCliVerifyApiAsync().GetAwaiter().GetResult();
            }

            using var placeholderForm = new Form
            {
                Text = "YMH 219 - Çok Dilli Sözlük ve Çeviri (Servisler Hazır - UI 3. Aşama) | İsmail Özdemir (250541109)",
                Width = 880,
                Height = 520,
                StartPosition = FormStartPosition.CenterScreen
            };

            Application.Run(placeholderForm);
            return 0;
        }

        private static async Task<int> RunCliVerifyApiAsync()
        {
            try
            {
                using var service = new CeviriServisi();
                service.OnLog += msg => Console.WriteLine(msg);

                // 1. Cümle çevirisi (TR -> EN)
                var res1 = await service.TranslateAsync("Nesne tabanlı programlama çok eğlenceli!", "tr", "en");
                Console.WriteLine($"[TR->EN] Success={res1.IsSuccess} | Çeviri=\"{res1.TranslatedText}\" | Süre={res1.ElapsedMs}ms | Matches={res1.AlternativeMatches.Count}");

                // 2. Sözlük kelime çevirisi (EN -> TR)
                var res2 = await service.TranslateAsync("computer", "en", "tr");
                Console.WriteLine($"[EN->TR] Success={res2.IsSuccess} | Çeviri=\"{res2.TranslatedText}\" | Matches={res2.AlternativeMatches.Count}");
                foreach (var m in res2.AlternativeMatches.Take(3))
                {
                    Console.WriteLine($"   - Sözlük Eşleşmesi: \"{m.Translation}\" (Kalite: {m.MatchQuality:P0}, Kaynak: {m.CreatedBy})");
                }

                // 3. Boş metin ve çevrimdışı hata yönetimi testi
                var emptyRes = await service.TranslateAsync("   ", "tr", "en");
                Console.WriteLine($"[EMPTY-INPUT] Success={emptyRes.IsSuccess} | Msg=\"{emptyRes.ErrorMessage}\"");

                service.SimulateOfflineMode = true;
                var offlineRes = await service.TranslateAsync("Merhaba", "tr", "en");
                Console.WriteLine($"[OFFLINE-TEST] Success={offlineRes.IsSuccess} | NetworkErr={offlineRes.IsNetworkError} | Msg=\"{offlineRes.ErrorMessage}\"");
                service.SimulateOfflineMode = false;

                // 4. HistoryStorageService ve Export testi
                string tempDir = Path.Combine(Path.GetTempPath(), "ymh219_tr_verify_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                try
                {
                    var historySvc = new HistoryStorageService(tempDir);
                    var items = new List<TranslationHistoryItem>
                    {
                        new()
                        {
                            SourceLanguageCode = "tr", TargetLanguageCode = "en",
                            SourceLanguageName = "Türkçe", TargetLanguageName = "İngilizce",
                            SourceText = res1.SourceText, TranslatedText = res1.TranslatedText,
                            IsFavorite = true
                        },
                        new()
                        {
                            SourceLanguageCode = "en", TargetLanguageCode = "tr",
                            SourceLanguageName = "İngilizce", TargetLanguageName = "Türkçe",
                            SourceText = res2.SourceText, TranslatedText = res2.TranslatedText
                        }
                    };

                    bool saved = historySvc.SaveHistory(items);
                    var loaded = historySvc.LoadHistory();
                    Console.WriteLine($"[HISTORY] Saved={saved} | LoadedCount={loaded.Count}");

                    string txtPath = Path.Combine(tempDir, "gecmis.txt");
                    string csvPath = Path.Combine(tempDir, "gecmis.csv");
                    string jsonPath = Path.Combine(tempDir, "gecmis.json");

                    historySvc.ExportToTxt(loaded, txtPath);
                    historySvc.ExportToCsv(loaded, csvPath);
                    historySvc.ExportToJson(loaded, jsonPath);

                    Console.WriteLine($"[EXPORT] TXT={new FileInfo(txtPath).Length}B, CSV={new FileInfo(csvPath).Length}B, JSON={new FileInfo(jsonPath).Length}B");
                }
                finally
                {
                    Directory.Delete(tempDir, recursive: true);
                }

                return (res1.IsSuccess && res2.IsSuccess && !emptyRes.IsSuccess && offlineRes.IsNetworkError) ? 0 : 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[EXCEPTION] {ex}");
                return 1;
            }
        }
    }
}
