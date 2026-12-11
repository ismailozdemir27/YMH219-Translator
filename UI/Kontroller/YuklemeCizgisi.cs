using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace TranslatorApp.UI.Kontroller
{
    /// <summary>
    /// İstek sürerken soldan sağa kayan ince yükleme çizgisi.
    /// System.Windows.Forms.Timer arayüz iş parçacığında çalışır; animasyon, await sırasında
    /// arayüzün donmadığını da görsel olarak gösterir.
    /// </summary>
    [DesignerCategory("Code")]
    public class YuklemeCizgisi : Control
    {
        private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 16 };
        private float _konum;
        private bool _aktif;

        public YuklemeCizgisi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 3;
            _zamanlayici.Tick += (_, _) =>
            {
                _konum += 0.018f;
                if (_konum > 1.4f) _konum = -0.4f;
                Invalidate();
            };
        }

        public bool Aktif
        {
            get => _aktif;
            set
            {
                _aktif = value;
                _konum = -0.4f;
                _zamanlayici.Enabled = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var t = Tema.Aktif;
            e.Graphics.Clear(Parent?.BackColor ?? t.Arkaplan);
            if (!_aktif) return;

            using var zemin = new SolidBrush(Color.FromArgb(50, t.Vurgu));
            e.Graphics.FillRectangle(zemin, ClientRectangle);

            float genislik = Width * 0.35f;
            float x = _konum * Width;
            using var parca = new SolidBrush(t.Vurgu);
            e.Graphics.FillRectangle(parca, x, 0, genislik, Height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _zamanlayici.Dispose();
            base.Dispose(disposing);
        }
    }
}
