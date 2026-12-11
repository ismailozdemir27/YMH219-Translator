using System;
using System.Globalization;
using System.Linq;
using System.Speech.Synthesis;

namespace TranslatorApp.Services
{
    /// <summary>
    /// System.Speech ile çevrilen metni sesli okur. Hedef dile uygun bir Windows sesi
    /// yüklü değilse varsayılan sesle okur ve bunu çağırana bildirir.
    /// </summary>
    public sealed class SesliOkumaServisi : IDisposable
    {
        private readonly SpeechSynthesizer? _sentezleyici;

        /// <summary>Okuma bittiğinde veya iptal edildiğinde tetiklenir.</summary>
        public event EventHandler? OkumaBitti;

        public bool Kullanilabilir => _sentezleyici != null;

        public bool OkuyorMu => _sentezleyici?.State == SynthesizerState.Speaking;

        public SesliOkumaServisi()
        {
            try
            {
                _sentezleyici = new SpeechSynthesizer();
                _sentezleyici.SetOutputToDefaultAudioDevice();
                _sentezleyici.SpeakCompleted += (_, _) => OkumaBitti?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception)
            {
                // Ses aygıtı / konuşma motoru yoksa servis devre dışı kalır, uygulama çökmez.
                _sentezleyici = null;
            }
        }

        /// <summary>
        /// Metni asenkron (arayüzü dondurmadan) okumaya başlar.
        /// Dönüş: okuma başladıysa true. <paramref name="not"/>: kullanıcıya gösterilecek bilgi/hata notu.
        /// </summary>
        public bool Oku(string metin, string kulturKodu, out string? not)
        {
            not = null;
            if (_sentezleyici == null)
            {
                not = "Bu bilgisayarda konuşma motoru kullanılamıyor.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(metin))
            {
                not = "Okunacak bir çeviri yok.";
                return false;
            }

            Durdur();

            var ses = SesBul(kulturKodu);
            if (ses != null)
            {
                _sentezleyici.SelectVoice(ses.Name);
            }
            else
            {
                var varsayilan = _sentezleyici.GetInstalledVoices().FirstOrDefault(v => v.Enabled);
                if (varsayilan != null) _sentezleyici.SelectVoice(varsayilan.VoiceInfo.Name);
                not = $"Bu dil ({kulturKodu}) için yüklü bir Windows sesi bulunamadı; varsayılan ses kullanılıyor.";
            }

            _sentezleyici.SpeakAsync(metin);
            return true;
        }

        public void Durdur()
        {
            if (_sentezleyici != null && _sentezleyici.State != SynthesizerState.Ready)
                _sentezleyici.SpeakAsyncCancelAll();
        }

        private VoiceInfo? SesBul(string kulturKodu)
        {
            if (_sentezleyici == null || string.IsNullOrWhiteSpace(kulturKodu)) return null;

            var sesler = _sentezleyici.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo).ToList();

            // Önce tam kültür (tr-TR), sonra yalnızca dil (tr) eşleşmesi.
            var tam = sesler.FirstOrDefault(v => v.Culture.Name.Equals(kulturKodu, StringComparison.OrdinalIgnoreCase));
            if (tam != null) return tam;

            string dil;
            try { dil = new CultureInfo(kulturKodu).TwoLetterISOLanguageName; }
            catch (CultureNotFoundException) { dil = kulturKodu.Split('-')[0]; }

            return sesler.FirstOrDefault(v => v.Culture.TwoLetterISOLanguageName.Equals(dil, StringComparison.OrdinalIgnoreCase));
        }

        public void Dispose()
        {
            Durdur();
            _sentezleyici?.Dispose();
        }
    }
}
