using System.Threading;
using System.Threading.Tasks;
using TranslatorApp.Models;

namespace TranslatorApp.Services
{
    /// <summary>
    /// Çeviri sağlayıcısı soyutlaması. Arayüz (Form) yalnızca bu sözleşmeyi bilir;
    /// böylece MyMemory yerine başka bir API kullanılmak istendiğinde form kodu değişmez.
    /// </summary>
    public interface ICeviriServisi
    {
        /// <summary>Servisin kullanıcıya gösterilecek adı.</summary>
        string SaglayiciAdi { get; }

        /// <summary>Tek istekte gönderilebilecek en fazla karakter sayısı.</summary>
        int MaksimumKarakter { get; }

        /// <summary>Girdi geçersizse kullanıcıya gösterilecek mesajı, geçerliyse null döner.</summary>
        string? GirdiyiDogrula(string? metin, string? kaynakDil, string? hedefDil);

        /// <summary>
        /// Metni kaynak dilden hedef dile asenkron olarak çevirir.
        /// Hata durumunda istisna fırlatmaz; <see cref="TranslationResult.IsSuccess"/> false döner.
        /// </summary>
        Task<TranslationResult> CevirAsync(string metin, string kaynakDil, string hedefDil,
            CancellationToken iptal = default);
    }
}
