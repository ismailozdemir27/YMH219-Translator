using System;
using System.Collections.Generic;
using System.Linq;

namespace TranslatorApp.Models
{
    /// <summary>
    /// Çeviri ve sesli okuma (TTS) işlemlerinde desteklenen bir dili temsil eden model.
    /// </summary>
    public class LanguageOption
    {
        public string Code { get; set; } = string.Empty;
        public string TurkishName { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public string CultureCode { get; set; } = string.Empty;

        public override string ToString() => $"{TurkishName} ({Code.ToUpperInvariant()})";

        /// <summary>
        /// Uygulamada hazır menü olarak sunulan desteklenen diller listesi.
        /// </summary>
        public static IReadOnlyList<LanguageOption> SupportedLanguages { get; } = new List<LanguageOption>
        {
            new() { Code = "tr", TurkishName = "Türkçe", NativeName = "Türkçe", CultureCode = "tr-TR" },
            new() { Code = "en", TurkishName = "İngilizce", NativeName = "English", CultureCode = "en-US" },
            new() { Code = "de", TurkishName = "Almanca", NativeName = "Deutsch", CultureCode = "de-DE" },
            new() { Code = "fr", TurkishName = "Fransızca", NativeName = "Français", CultureCode = "fr-FR" },
            new() { Code = "es", TurkishName = "İspanyolca", NativeName = "Español", CultureCode = "es-ES" },
            new() { Code = "it", TurkishName = "İtalyanca", NativeName = "Italiano", CultureCode = "it-IT" },
            new() { Code = "pt", TurkishName = "Portekizce", NativeName = "Português", CultureCode = "pt-PT" },
            new() { Code = "ru", TurkishName = "Rusça", NativeName = "Русский", CultureCode = "ru-RU" },
            new() { Code = "ar", TurkishName = "Arapça", NativeName = "العربية", CultureCode = "ar-SA" },
            new() { Code = "ja", TurkishName = "Japonca", NativeName = "日本語", CultureCode = "ja-JP" },
            new() { Code = "ko", TurkishName = "Korece", NativeName = "한국어", CultureCode = "ko-KR" },
            new() { Code = "zh", TurkishName = "Çince (Basitleştirilmiş)", NativeName = "中文", CultureCode = "zh-CN" },
            new() { Code = "nl", TurkishName = "Hollandaca", NativeName = "Nederlands", CultureCode = "nl-NL" },
            new() { Code = "pl", TurkishName = "Lehçe", NativeName = "Polski", CultureCode = "pl-PL" },
            new() { Code = "el", TurkishName = "Yunanca", NativeName = "Ελληνικά", CultureCode = "el-GR" },
            new() { Code = "az", TurkishName = "Azerice", NativeName = "Azərbaycanca", CultureCode = "az-Latn-AZ" }
        };

        public static LanguageOption? FindByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            return SupportedLanguages.FirstOrDefault(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        }
    }
}
