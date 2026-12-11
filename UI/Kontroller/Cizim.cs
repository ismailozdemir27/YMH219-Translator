using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TranslatorApp.UI.Kontroller
{
    /// <summary>Özel kontrollerin ortak çizim yardımcıları.</summary>
    internal static class Cizim
    {
        /// <summary>Windows 10/11 ile gelen simge yazı tipi (Segoe Fluent Icons yoksa MDL2).</summary>
        public static readonly string IkonYaziTipi = YaziTipiVarMi("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        public static GraphicsPath YuvarlakDikdortgen(RectangleF r, float yaricap)
        {
            var yol = new GraphicsPath();
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d <= 1)
            {
                yol.AddRectangle(r);
                return yol;
            }
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        public static Color Karistir(Color a, Color b, float oran) => Color.FromArgb(
            (int)(a.A + (b.A - a.A) * oran),
            (int)(a.R + (b.R - a.R) * oran),
            (int)(a.G + (b.G - a.G) * oran),
            (int)(a.B + (b.B - a.B) * oran));

        private static bool YaziTipiVarMi(string ad)
        {
            using var f = new Font(ad, 10f);
            return f.Name.Equals(ad, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Segoe MDL2 / Fluent simge kodları.</summary>
    internal static class Ikon
    {
        public const string Ceviri = "";
        public const string Degistir = "";
        public const string Kopyala = "";
        public const string Ses = "";
        public const string Durdur = "";
        public const string Temizle = "";
        public const string Sil = "";
        public const string Yildiz = "";
        public const string DoluYildiz = "";
        public const string Kaydet = "";
        public const string Ara = "";
        public const string Ay = "";
        public const string Gunes = "";
        public const string Uyari = "";
        public const string Yenile = "";
        public const string Gecmis = "";
        public const string Kitap = "";
    }
}
