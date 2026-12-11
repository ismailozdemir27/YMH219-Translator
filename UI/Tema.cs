using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TranslatorApp.UI.Kontroller;

namespace TranslatorApp.UI
{
    /// <summary>
    /// Açık / koyu tema renk paleti. Özel kontroller çizim yaparken <see cref="Aktif"/> temayı okur;
    /// standart kontroller ise <see cref="Uygula"/> ile boyanır.
    /// </summary>
    public sealed class Tema
    {
        public bool Koyu { get; init; }
        public Color Arkaplan { get; init; }
        public Color Kart { get; init; }
        public Color Kenar { get; init; }
        public Color Metin { get; init; }
        public Color IkincilMetin { get; init; }
        public Color Vurgu { get; init; }
        public Color VurguUzerine { get; init; }
        public Color VurguAcik { get; init; }
        public Color Baslik { get; init; }
        public Color Yuzey { get; init; }        // arama kutusu, ikincil düğme zemini
        public Color YuzeyHover { get; init; }
        public Color Hata { get; init; }
        public Color HataAcik { get; init; }
        public Color Basari { get; init; }

        public static readonly Tema Acik = new()
        {
            Koyu = false,
            Arkaplan = Color.FromArgb(241, 243, 248),
            Kart = Color.White,
            Kenar = Color.FromArgb(225, 229, 238),
            Metin = Color.FromArgb(28, 33, 45),
            IkincilMetin = Color.FromArgb(107, 114, 128),
            Vurgu = Color.FromArgb(79, 70, 229),
            VurguUzerine = Color.White,
            VurguAcik = Color.FromArgb(238, 240, 255),
            Baslik = Color.FromArgb(67, 56, 202),
            Yuzey = Color.FromArgb(243, 244, 248),
            YuzeyHover = Color.FromArgb(229, 231, 240),
            Hata = Color.FromArgb(220, 38, 38),
            HataAcik = Color.FromArgb(254, 242, 242),
            Basari = Color.FromArgb(22, 163, 74)
        };

        public static readonly Tema KoyuTema = new()
        {
            Koyu = true,
            Arkaplan = Color.FromArgb(17, 19, 25),
            Kart = Color.FromArgb(27, 30, 38),
            Kenar = Color.FromArgb(44, 49, 61),
            Metin = Color.FromArgb(229, 231, 235),
            IkincilMetin = Color.FromArgb(150, 158, 172),
            Vurgu = Color.FromArgb(129, 140, 248),
            VurguUzerine = Color.FromArgb(17, 19, 25),
            VurguAcik = Color.FromArgb(40, 43, 72),
            Baslik = Color.FromArgb(30, 27, 75),
            Yuzey = Color.FromArgb(36, 40, 50),
            YuzeyHover = Color.FromArgb(48, 53, 66),
            Hata = Color.FromArgb(248, 113, 113),
            HataAcik = Color.FromArgb(58, 29, 31),
            Basari = Color.FromArgb(74, 222, 128)
        };

        /// <summary>Şu an kullanılan tema.</summary>
        public static Tema Aktif { get; private set; } = Acik;

        /// <summary>Tema değiştiğinde tetiklenir.</summary>
        public static event EventHandler? Degisti;

        public static void Degistir(Tema yeni)
        {
            Aktif = yeni;
            Degisti?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// Standart kontrolleri özyinelemeli boyar. Etiketlerde Tag = "ikincil" soluk metin,
        /// Tag = "baslik" başlık şeridi üzerindeki beyaz metin anlamına gelir.
        /// </summary>
        public void Uygula(Control kontrol)
        {
            switch (kontrol)
            {
                case Form f:
                    f.BackColor = Arkaplan;
                    f.ForeColor = Metin;
                    BaslikCubugunuAyarla(f);
                    break;
                case BaslikPaneli:
                    kontrol.BackColor = Baslik;
                    kontrol.ForeColor = Color.White;
                    break;
                case KartPanel k:
                    kontrol.BackColor = k.Stil switch
                    {
                        KartStili.Hata => HataAcik,
                        KartStili.Yuzey => Yuzey,
                        _ => Kart
                    };
                    kontrol.ForeColor = Metin;
                    break;
                case TextBox or ListBox or ComboBox:
                    kontrol.BackColor = kontrol.Parent?.BackColor ?? Kart;
                    kontrol.ForeColor = Metin;
                    KaydirmaCubuguTemasi(kontrol);
                    break;
                case DataGridView g:
                    GridBoya(g);
                    break;
                case Label l:
                    l.BackColor = l.Parent?.BackColor ?? Arkaplan;
                    l.ForeColor = (l.Tag as string) switch
                    {
                        "ikincil" => IkincilMetin,
                        "baslik" => Color.White,
                        "baslik-ikincil" => Color.FromArgb(200, 205, 255),
                        "hata" => Hata,
                        _ => Metin
                    };
                    break;
                default:
                    kontrol.BackColor = kontrol.Parent?.BackColor ?? Arkaplan;
                    kontrol.ForeColor = Metin;
                    break;
            }

            kontrol.Invalidate();
            foreach (Control alt in kontrol.Controls) Uygula(alt);
        }

        private void GridBoya(DataGridView g)
        {
            g.BackgroundColor = Kart;
            g.GridColor = Kenar;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Kart;
            g.ColumnHeadersDefaultCellStyle.ForeColor = IkincilMetin;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Kart;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = IkincilMetin;
            g.DefaultCellStyle.BackColor = Kart;
            g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.SelectionBackColor = VurguAcik;
            g.DefaultCellStyle.SelectionForeColor = Metin;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string? appName, string? idList);

        /// <summary>Windows 10/11'de kaydırma çubuklarını koyu temaya uydurur.</summary>
        private void KaydirmaCubuguTemasi(Control c)
        {
            if (!c.IsHandleCreated) return;
            try { SetWindowTheme(c.Handle, Koyu ? "DarkMode_Explorer" : "Explorer", null); }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        }

        // Windows 10 (20H1+) / 11: pencere başlık çubuğunu temaya göre koyu/açık yapar.
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private void BaslikCubugunuAyarla(Form f)
        {
            if (!f.IsHandleCreated) return;
            try
            {
                int deger = Koyu ? 1 : 0;
                DwmSetWindowAttribute(f.Handle, 20, ref deger, sizeof(int));
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // Eski Windows sürümlerinde desteklenmez; görünüm etkilenmez.
            }
        }
    }
}
