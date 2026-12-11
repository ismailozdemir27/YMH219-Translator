using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TranslatorApp.UI.Kontroller
{
    public enum ButonTuru
    {
        /// <summary>Dolu vurgu renkli ana eylem düğmesi.</summary>
        Birincil,
        /// <summary>Gri zeminli ikincil düğme.</summary>
        Ikincil,
        /// <summary>Yalnızca simge; üzerine gelince zemin belirir.</summary>
        Hayalet,
        /// <summary>Seçilebilir filtre "çipi".</summary>
        Cip,
        /// <summary>Renkli başlık şeridi üzerindeki yarı saydam düğme.</summary>
        Baslik
    }

    /// <summary>
    /// Yuvarlak köşeli, simge + metin gösterebilen, üzerine gelme/basılma efektli düğme.
    /// Button'dan türediği için klavye, erişilebilirlik ve Click davranışı aynen korunur.
    /// </summary>
    [DesignerCategory("Code")]
    public class YuvarlakButon : Button
    {
        private bool _uzerinde;
        private bool _basili;
        private bool _secili;
        private string _ikon = string.Empty;

        public ButonTuru Tur { get; set; } = ButonTuru.Ikincil;

        /// <summary>Segoe simge karakteri (bkz. <see cref="Ikon"/>).</summary>
        public string Ikon
        {
            get => _ikon;
            set { _ikon = value ?? string.Empty; Invalidate(); }
        }

        /// <summary>Çip türünde seçili durum.</summary>
        public bool Secili
        {
            get => _secili;
            set { _secili = value; Invalidate(); }
        }

        /// <summary>Tamamen yuvarlak (daire / hap) çizim.</summary>
        public bool Hap { get; set; }

        public YuvarlakButon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Height = 36;
            Padding = new Padding(12, 0, 12, 0);
            Font = new Font("Segoe UI Semibold", 9.75f);
        }

        protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; _basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _basili = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _basili = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) PerformLayout(); Invalidate(); }

        public override Size GetPreferredSize(Size proposedSize)
        {
            using var g = CreateGraphics();
            int ikonGenislik = 0;
            if (Ikon.Length > 0)
            {
                using var f = IkonFontu();
                ikonGenislik = (int)Math.Ceiling(g.MeasureString(Ikon, f).Width);
            }
            int metinGenislik = string.IsNullOrEmpty(Text) ? 0 : TextRenderer.MeasureText(Text, Font).Width;
            int bosluk = ikonGenislik > 0 && metinGenislik > 0 ? 4 : 0;
            int genislik = Padding.Horizontal + ikonGenislik + bosluk + metinGenislik;
            return new Size(Math.Max(genislik, Height), Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var t = Tema.Aktif;
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? t.Arkaplan);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            (Color zemin, Color yazi) = Renkler(t);

            var alan = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float yaricap = Hap ? Height / 2f : 9 * DeviceDpi / 96f;
            if (zemin.A > 0)
            {
                using var yol = Cizim.YuvarlakDikdortgen(alan, yaricap);
                using var firca = new SolidBrush(zemin);
                g.FillPath(firca, yol);

                if (Tur == ButonTuru.Cip && !Secili)
                {
                    using var kalem = new Pen(t.Kenar);
                    g.DrawPath(kalem, yol);
                }
            }

            if (Focused && ShowFocusCues)
            {
                using var odak = Cizim.YuvarlakDikdortgen(RectangleF.Inflate(alan, -2, -2), Math.Max(2, yaricap - 2));
                using var kalem = new Pen(Color.FromArgb(160, t.Vurgu), 1.5f) { DashStyle = DashStyle.Dot };
                g.DrawPath(kalem, odak);
            }

            if (!Enabled) yazi = Color.FromArgb(110, yazi);
            IcerikCiz(g, yazi);
        }

        private (Color zemin, Color yazi) Renkler(Tema t)
        {
            float vurgu = _basili ? 0.22f : _uzerinde ? 0.12f : 0f;
            return Tur switch
            {
                ButonTuru.Birincil => (Enabled ? Cizim.Karistir(t.Vurgu, t.Koyu ? Color.White : Color.Black, vurgu) : t.YuzeyHover,
                                       Enabled ? t.VurguUzerine : t.IkincilMetin),
                ButonTuru.Ikincil => (_basili || _uzerinde ? t.YuzeyHover : t.Yuzey, t.Metin),
                ButonTuru.Hayalet => (_basili || _uzerinde ? t.YuzeyHover : Color.Transparent, _uzerinde ? t.Vurgu : t.IkincilMetin),
                ButonTuru.Cip => Secili ? (t.Vurgu, t.VurguUzerine)
                                        : (_uzerinde ? t.YuzeyHover : Parent?.BackColor ?? t.Kart, t.Metin),
                ButonTuru.Baslik => (Color.FromArgb(_basili ? 70 : _uzerinde ? 50 : 30, Color.White), Color.White),
                _ => (t.Yuzey, t.Metin)
            };
        }

        private void IcerikCiz(Graphics g, Color yazi)
        {
            using var ikonFontu = IkonFontu();
            bool ikonVar = Ikon.Length > 0;
            bool metinVar = !string.IsNullOrEmpty(Text);

            SizeF ikonBoyut = ikonVar ? g.MeasureString(Ikon, ikonFontu, PointF.Empty, StringFormat.GenericTypographic) : SizeF.Empty;
            Size metinBoyut = metinVar ? TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding) : Size.Empty;
            float bosluk = ikonVar && metinVar ? 7 * DeviceDpi / 96f : 0;
            float toplam = ikonBoyut.Width + bosluk + metinBoyut.Width;
            float x = (Width - toplam) / 2f;

            if (ikonVar)
            {
                using var firca = new SolidBrush(yazi);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(Ikon, ikonFontu, firca, x, (Height - ikonBoyut.Height) / 2f + 1, StringFormat.GenericTypographic);
            }
            if (metinVar)
            {
                var r = new Rectangle((int)(x + ikonBoyut.Width + bosluk), 0, metinBoyut.Width + 2, Height);
                TextRenderer.DrawText(g, Text, Font, r, yazi,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }

        private Font IkonFontu() => new(Cizim.IkonYaziTipi, Font.SizeInPoints * (string.IsNullOrEmpty(Text) ? 1.2f : 1.0f));
    }
}
