using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace TranslatorApp.UI.Kontroller
{
    /// <summary>
    /// Kenarlığı ve ok düğmesi temaya göre yeniden çizilen açılır liste.
    /// (Standart düz ComboBox, koyu temada beyaz kenarlık ve gri ok kutusu çizer.)
    /// </summary>
    [DesignerCategory("Code")]
    public class DilKutusu : ComboBox
    {
        private const int WM_PAINT = 0x000F;

        public DilKutusu()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != WM_PAINT || !IsHandleCreated) return;

            var t = Tema.Aktif;
            using var g = Graphics.FromHwnd(Handle);
            int okGenislik = SystemInformation.VerticalScrollBarWidth + 2;
            var ok = new Rectangle(Width - okGenislik - 1, 1, okGenislik, Height - 2);

            // Ok kutusunu ve kenarlığı arka plan rengiyle ört, yerine ince bir "chevron" çiz.
            using (var zemin = new SolidBrush(BackColor)) g.FillRectangle(zemin, ok);
            using (var kenar = new Pen(Focused || DroppedDown ? t.Vurgu : BackColor))
                g.DrawRectangle(kenar, 0, 0, Width - 1, Height - 1);
            using (var ic = new Pen(BackColor))
                g.DrawRectangle(ic, 1, 1, Width - 3, Height - 3);

            using var ikon = new Font(Cizim.IkonYaziTipi, 8f);
            TextRenderer.DrawText(g, "", ikon, ok, Enabled ? t.IkincilMetin : t.Kenar,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }
}
