using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TranslatorApp.UI.Kontroller
{
    public enum KartStili { Kart, Yuzey, Hata }

    /// <summary>Köşeleri yuvarlatılmış, ince kenarlıklı kart paneli.</summary>
    [DesignerCategory("Code")]
    public class KartPanel : Panel
    {
        public KartStili Stil { get; set; } = KartStili.Kart;
        public int Yaricap { get; set; } = 14;

        public KartPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Padding = new Padding(16, 12, 16, 12);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Köşelerin dışında kalan alan üst kontrolün rengiyle doldurulur.
            e.Graphics.Clear(Parent?.BackColor ?? Tema.Aktif.Arkaplan);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var t = Tema.Aktif;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var alan = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var yol = Cizim.YuvarlakDikdortgen(alan, Yaricap * DeviceDpi / 96f);
            using var firca = new SolidBrush(BackColor);
            g.FillPath(firca, yol);

            if (Stil == KartStili.Kart)
            {
                using var kalem = new Pen(t.Kenar);
                g.DrawPath(kalem, yol);
            }
            else if (Stil == KartStili.Hata)
            {
                using var kalem = new Pen(Cizim.Karistir(t.HataAcik, t.Hata, 0.35f));
                g.DrawPath(kalem, yol);
            }

            base.OnPaint(e);
        }
    }

    /// <summary>Pencerenin üstündeki renkli başlık şeridi (renk temadan gelir).</summary>
    [DesignerCategory("Code")]
    public class BaslikPaneli : Panel
    {
        public BaslikPaneli()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
    }
}
