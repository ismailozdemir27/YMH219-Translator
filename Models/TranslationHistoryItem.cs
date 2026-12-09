using System;
using System.Text.Json.Serialization;

namespace TranslatorApp.Models
{
    /// <summary>
    /// Kullanıcının geçmiş çevirilerini kalıcı olarak saklamak ve listelemek için kullanılan kayıt modeli.
    /// </summary>
    public class TranslationHistoryItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [JsonPropertyName("sourceLang")]
        public string SourceLanguageCode { get; set; } = "tr";

        [JsonPropertyName("targetLang")]
        public string TargetLanguageCode { get; set; } = "en";

        [JsonPropertyName("sourceLangName")]
        public string SourceLanguageName { get; set; } = "Türkçe";

        [JsonPropertyName("targetLangName")]
        public string TargetLanguageName { get; set; } = "İngilizce";

        [JsonPropertyName("sourceText")]
        public string SourceText { get; set; } = string.Empty;

        [JsonPropertyName("translatedText")]
        public string TranslatedText { get; set; } = string.Empty;

        [JsonPropertyName("isFavorite")]
        public bool IsFavorite { get; set; } = false;

        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [JsonIgnore]
        public string FormattedDate => CreatedAt.ToString("dd.MM.yyyy HH:mm");

        [JsonIgnore]
        public string PairDisplay => $"{SourceLanguageCode.ToUpperInvariant()} → {TargetLanguageCode.ToUpperInvariant()}";

        [JsonIgnore]
        public string ShortSummary
        {
            get
            {
                string src = SourceText.Replace("\r", " ").Replace("\n", " ").Trim();
                string dst = TranslatedText.Replace("\r", " ").Replace("\n", " ").Trim();
                if (src.Length > 28) src = src.Substring(0, 25) + "...";
                if (dst.Length > 28) dst = dst.Substring(0, 25) + "...";
                string star = IsFavorite ? "★ " : "";
                return $"{star}[{PairDisplay}] {src} ⇒ {dst}";
            }
        }
    }
}
