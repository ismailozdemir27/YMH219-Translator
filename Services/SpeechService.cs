using System;
using System.Globalization;
using System.Linq;
using System.Speech.Synthesis;

namespace TranslatorApp.Services
{
    /// <summary>
    /// Kaynak veya çevrilen metni seçilen dil kültürüne uygun ses motoruyla sesli okuyan TTS servisi.
    /// </summary>
    public class SpeechService : IDisposable
    {
        private readonly SpeechSynthesizer? _synthesizer;
        private bool _isSpeaking = false;

        public event Action<bool>? OnSpeakingStateChanged;
        public event Action<string>? OnStatusMessage;

        public bool IsSpeaking => _isSpeaking;

        public SpeechService()
        {
            try
            {
                _synthesizer = new SpeechSynthesizer();
                _synthesizer.SpeakCompleted += (s, e) =>
                {
                    _isSpeaking = false;
                    OnSpeakingStateChanged?.Invoke(false);
                    OnStatusMessage?.Invoke("Sesli okuma tamamlandı.");
                };
                _synthesizer.Volume = 100;
                _synthesizer.Rate = 0;
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"TTS motoru başlatılamadı: {ex.Message}");
            }
        }

        /// <summary>
        /// Belirtilen metni istenen dil kodu/kültür koduna en uygun yüklü ses ile asenkron olarak seslendirir.
        /// </summary>
        public void Speak(string text, string cultureCode = "en-US")
        {
            if (_synthesizer == null || string.IsNullOrWhiteSpace(text)) return;

            try
            {
                Stop();
                SelectVoiceForCulture(cultureCode);
                _isSpeaking = true;
                OnSpeakingStateChanged?.Invoke(true);
                OnStatusMessage?.Invoke($"🔊 Metin seslendiriliyor ({cultureCode})...");
                _synthesizer.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                _isSpeaking = false;
                OnSpeakingStateChanged?.Invoke(false);
                OnStatusMessage?.Invoke($"Sesli okuma hatası: {ex.Message}");
            }
        }

        public void Stop()
        {
            if (_synthesizer == null) return;

            try
            {
                if (_isSpeaking || _synthesizer.State == SynthesizerState.Speaking)
                {
                    _synthesizer.SpeakAsyncCancelAll();
                }
            }
            catch { }
            finally
            {
                _isSpeaking = false;
                OnSpeakingStateChanged?.Invoke(false);
            }
        }

        private void SelectVoiceForCulture(string cultureCode)
        {
            if (_synthesizer == null || string.IsNullOrWhiteSpace(cultureCode)) return;

            try
            {
                string twoLetter = cultureCode.Split('-')[0];
                var voices = _synthesizer.GetInstalledVoices();

                var exact = voices.FirstOrDefault(v =>
                    v != null && v.Enabled && v.VoiceInfo?.Culture != null &&
                    v.VoiceInfo.Culture.Name.Equals(cultureCode, StringComparison.OrdinalIgnoreCase));

                var langMatch = exact ?? voices.FirstOrDefault(v =>
                    v != null && v.Enabled && v.VoiceInfo?.Culture != null &&
                    v.VoiceInfo.Culture.TwoLetterISOLanguageName.Equals(twoLetter, StringComparison.OrdinalIgnoreCase));

                if (langMatch?.VoiceInfo?.Name != null)
                {
                    _synthesizer.SelectVoice(langMatch.VoiceInfo.Name);
                }
            }
            catch { }
        }

        public void Dispose()
        {
            Stop();
            _synthesizer?.Dispose();
        }
    }
}
