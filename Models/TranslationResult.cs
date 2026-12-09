using System;
using System.Collections.Generic;

namespace TranslatorApp.Models
{
    /// <summary>
    /// API tarafından döndürülen sözlük anlamı / alternatif çeviri eşleşmesi.
    /// </summary>
    public class DictionaryMatch
    {
        public string Segment { get; set; } = string.Empty;
        public string Translation { get; set; } = string.Empty;
        public double MatchQuality { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// Çeviri servisi çağrısının sonucunu, alternatif sözlük eşleşmelerini ve hata/süre bilgisini taşır.
    /// </summary>
    public class TranslationResult
    {
        public bool IsSuccess { get; set; }
        public string SourceLanguageCode { get; set; } = string.Empty;
        public string TargetLanguageCode { get; set; } = string.Empty;
        public string SourceText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public string ProviderName { get; set; } = "MyMemory Translated API";
        public long ElapsedMs { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsNetworkError { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public List<DictionaryMatch> AlternativeMatches { get; set; } = new();
    }
}
