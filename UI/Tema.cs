using System.Drawing;
using System.Windows.Forms;

namespace TranslatorApp.UI
{
    /// <summary>Açık / koyu tema renk paleti ve kontrollere uygulanması.</summary>
    public sealed class Tema
    {
        public Color Arkaplan { get; init; }
        public Color Panel { get; init; }
        public Color Metin { get; init; }
        public Color GirdiArkaplan { get; init; }
        public Color Vurgu { get; init; }
        public Color VurguMetin { get; init; }
        public Color Kenar { get; init; }
        public Color Hata { get; init; }
        public Color Basari { get; init; }

        public static readonly Tema Acik = new()
        {
            Arkaplan = Color.FromArgb(243, 245, 249),
            Panel = Color.White,
            Metin = Color.FromArgb(33, 37, 41),
            GirdiArkaplan = Color.White,
            Vurgu = Color.FromArgb(31, 78, 121),
            VurguMetin = Color.White,
            Kenar = Color.FromArgb(206, 212, 218),
            Hata = Color.FromArgb(192, 57, 43),
            Basari = Color.FromArgb(39, 120, 70)
        };

        public static readonly Tema Koyu = new()
        {
            Arkaplan = Color.FromArgb(30, 32, 36),
            Panel = Color.FromArgb(40, 43, 48),
            Metin = Color.FromArgb(230, 232, 235),
            GirdiArkaplan = Color.FromArgb(52, 56, 62),
            Vurgu = Color.FromArgb(77, 141, 201),
            VurguMetin = Color.White,
            Kenar = Color.FromArgb(70, 75, 82),
            Hata = Color.FromArgb(240, 113, 103),
            Basari = Color.FromArgb(110, 200, 140)
        };

        /// <summary>Temayı verilen kontrole ve tüm alt kontrollerine özyinelemeli uygular.</summary>
        public void Uygula(Control kok)
        {
            Boya(kok);
            foreach (Control c in kok.Controls) Uygula(c);
        }

        private void Boya(Control c)
        {
            switch (c)
            {
                case Button b when b.Tag as string == "vurgu":
                    b.FlatStyle = FlatStyle.Flat;
                    b.BackColor = Vurgu;
                    b.ForeColor = VurguMetin;
                    b.FlatAppearance.BorderColor = Vurgu;
                    break;
                case Button b:
                    b.FlatStyle = FlatStyle.Flat;
                    b.BackColor = Panel;
                    b.ForeColor = Metin;
                    b.FlatAppearance.BorderColor = Kenar;
                    break;
                case TextBox or ComboBox or ListBox:
                    c.BackColor = GirdiArkaplan;
                    c.ForeColor = Metin;
                    break;
                case DataGridView g:
                    g.BackgroundColor = GirdiArkaplan;
                    g.GridColor = Kenar;
                    g.EnableHeadersVisualStyles = false;
                    g.ColumnHeadersDefaultCellStyle.BackColor = Panel;
                    g.ColumnHeadersDefaultCellStyle.ForeColor = Metin;
                    g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Panel;
                    g.DefaultCellStyle.BackColor = GirdiArkaplan;
                    g.DefaultCellStyle.ForeColor = Metin;
                    g.DefaultCellStyle.SelectionBackColor = Vurgu;
                    g.DefaultCellStyle.SelectionForeColor = VurguMetin;
                    break;
                case StatusStrip s:
                    s.BackColor = Panel;
                    s.ForeColor = Metin;
                    foreach (ToolStripItem i in s.Items)
                        if (i is not ToolStripStatusLabel { Tag: "durum" }) i.ForeColor = Metin;
                    break;
                case GroupBox:
                    c.BackColor = Panel;
                    c.ForeColor = Metin;
                    break;
                case Form:
                    c.BackColor = Arkaplan;
                    c.ForeColor = Metin;
                    break;
                default:
                    // Panel, etiket, onay kutusu vb. üst kontrolün rengini alır
                    // (üst kontrol önce boyandığı için doğru renk gelir).
                    c.BackColor = c.Parent?.BackColor ?? Arkaplan;
                    c.ForeColor = Metin;
                    break;
            }
        }
    }
}
