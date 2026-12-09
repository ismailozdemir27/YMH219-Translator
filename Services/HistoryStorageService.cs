using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using TranslatorApp.Models;

namespace TranslatorApp.Services
{
    /// <summary>
    /// Çeviri geçmişinin JSON formatında kalıcı olarak saklanması, bozuk dosya kurtarımı
    /// ve CSV/TXT/JSON olarak dışa aktarılmasını yöneten servis.
    /// </summary>
    public class HistoryStorageService
    {
        private readonly string _historyFilePath;
        private readonly string _backupFilePath;
        private readonly JsonSerializerOptions _jsonOptions;

        public event Action<string>? OnError;

        public HistoryStorageService(string? customDirectory = null)
        {
            string baseDir = customDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
            _historyFilePath = Path.Combine(baseDir, "translation_history.json");
            _backupFilePath = Path.Combine(baseDir, "translation_history_backup.json");

            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                PropertyNameCaseInsensitive = true
            };
        }

        /// <summary>
        /// Çeviri geçmişini atomik biçimde JSON dosyasına kaydeder.
        /// </summary>
        public bool SaveHistory(IReadOnlyList<TranslationHistoryItem> items)
        {
            if (items == null) return false;

            try
            {
                string json = JsonSerializer.Serialize(items, _jsonOptions);
                string tempFile = _historyFilePath + ".tmp";
                File.WriteAllText(tempFile, json, Encoding.UTF8);

                if (File.Exists(_historyFilePath))
                {
                    File.Copy(_historyFilePath, _backupFilePath, overwrite: true);
                }

                File.Move(tempFile, _historyFilePath, overwrite: true);
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Çeviri geçmişi kaydedilemedi: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Geçmiş kayıtlarını JSON dosyasından yükler; asıl dosya bozuksa yedekten geri yükler.
        /// </summary>
        public List<TranslationHistoryItem> LoadHistory()
        {
            if (File.Exists(_historyFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_historyFilePath, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        var list = JsonSerializer.Deserialize<List<TranslationHistoryItem>>(json, _jsonOptions);
                        if (list != null) return list;
                    }
                }
                catch (Exception ex)
                {
                    OnError?.Invoke($"Geçmiş dosyası okunamadı ({ex.Message}), yedek kontrol ediliyor...");
                }
            }

            if (File.Exists(_backupFilePath))
            {
                try
                {
                    string backupJson = File.ReadAllText(_backupFilePath, Encoding.UTF8);
                    var backupList = JsonSerializer.Deserialize<List<TranslationHistoryItem>>(backupJson, _jsonOptions);
                    if (backupList != null)
                    {
                        SaveHistory(backupList);
                        return backupList;
                    }
                }
                catch { }
            }

            return new List<TranslationHistoryItem>();
        }

        /// <summary>
        /// Geçmişi düz metin (.txt) olarak dışa aktarır.
        /// </summary>
        public void ExportToTxt(
            IReadOnlyList<TranslationHistoryItem> items,
            string destinationPath,
            string studentInfo = "İsmail Özdemir - 250541109")
        {
            using var writer = new StreamWriter(destinationPath, false, Encoding.UTF8);
            writer.WriteLine("================================================================================");
            writer.WriteLine("YMH 219 - ÇOK DİLLİ SÖZLÜK VE ÇEVİRİ GEÇMİŞİ RAPORU");
            writer.WriteLine($"Öğrenci      : {studentInfo}");
            writer.WriteLine($"Rapor Tarihi : {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            writer.WriteLine($"Toplam Kayıt : {items.Count}");
            writer.WriteLine("================================================================================");
            writer.WriteLine();

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                writer.WriteLine($"[{i + 1:D2}] {item.SourceLanguageName} → {item.TargetLanguageName} ({item.FormattedDate})");
                writer.WriteLine($"     Kaynak  : {item.SourceText}");
                writer.WriteLine($"     Çeviri  : {item.TranslatedText}");
                writer.WriteLine("--------------------------------------------------------------------------------");
            }
        }

        /// <summary>
        /// Geçmişi Excel uyumlu UTF-8 BOM CSV olarak dışa aktarır.
        /// </summary>
        public void ExportToCsv(IReadOnlyList<TranslationHistoryItem> items, string destinationPath)
        {
            using var writer = new StreamWriter(destinationPath, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            writer.WriteLine("Tarih;Kaynak Dil;Hedef Dil;Kaynak Metin;Çeviri;Favori");

            foreach (var item in items)
            {
                writer.WriteLine($"{item.FormattedDate};{EscapeCsv(item.SourceLanguageName)};{EscapeCsv(item.TargetLanguageName)};{EscapeCsv(item.SourceText)};{EscapeCsv(item.TranslatedText)};{(item.IsFavorite ? "Evet" : "Hayır")}");
            }
        }

        /// <summary>
        /// Geçmişi JSON dosyası olarak dışa aktarır.
        /// </summary>
        public void ExportToJson(IReadOnlyList<TranslationHistoryItem> items, string destinationPath)
        {
            string json = JsonSerializer.Serialize(items, _jsonOptions);
            File.WriteAllText(destinationPath, json, Encoding.UTF8);
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string clean = value.Replace("\r", " ").Replace("\n", " ");
            if (clean.Contains(';') || clean.Contains('"'))
            {
                return $"\"{clean.Replace("\"", "\"\"")}\"";
            }
            return clean;
        }
    }
}
