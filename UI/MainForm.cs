using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using TranslatorApp.Models;
using TranslatorApp.Services;
using TranslatorApp.UI.Kontroller;

namespace TranslatorApp.UI
{
    /// <summary>
    /// Ana çeviri penceresi. Arayüz kodla, kart tabanlı bir düzenle oluşturulur;
    /// iş mantığı servis sınıflarındadır: <see cref="ICeviriServisi"/> (API),
    /// <see cref="GecmisServisi"/> (geçmiş), <see cref="SesliOkumaServisi"/> (TTS).
    /// </summary>
    [DesignerCategory("Code")]
    public class MainForm : Form
    {
        private readonly ICeviriServisi _ceviriServisi;
        private readonly GecmisServisi _gecmisServisi;
        private readonly SesliOkumaServisi _sesServisi;

        private CancellationTokenSource? _iptalKaynagi;
        private DurumTuru _sonDurumTuru = DurumTuru.Bilgi;
        private bool _yalnizcaFavoriler;

        // --- Başlık ---
        private readonly BaslikPaneli pnlBaslik = new() { Dock = DockStyle.Top };
        private readonly YuvarlakButon btnTema = new() { Tur = ButonTuru.Baslik, Ikon = Ikon.Ay, Hap = true, Name = "btnTema" };
        private readonly YuklemeCizgisi yukleme = new() { Dock = DockStyle.Top };

        // --- Dil seçimi ---
        private readonly DilKutusu cmbKaynak = YeniDilKutusu("cmbKaynak");
        private readonly DilKutusu cmbHedef = YeniDilKutusu("cmbHedef");
        private readonly YuvarlakButon btnDegistir = new() { Ikon = Ikon.Degistir, Hap = true, Tur = ButonTuru.Ikincil, Name = "btnDegistir" };

        // --- Kaynak kartı ---
        private readonly TextBox txtKaynak = MetinKutusu("txtKaynak", "Çevirmek istediğiniz metni yazın…", saltOkunur: false);
        private readonly Label lblKarakter = Etiket("0 / 500", "ikincil");
        private readonly YuvarlakButon btnTemizle = new() { Ikon = Ikon.Temizle, Tur = ButonTuru.Hayalet, Name = "btnTemizle" };
        private readonly YuvarlakButon btnCevir = new() { Ikon = Ikon.Ceviri, Text = "Çevir", Tur = ButonTuru.Birincil, Name = "btnCevir" };

        // --- Sonuç kartı ---
        private readonly TextBox txtSonuc = MetinKutusu("txtSonuc", "Çeviri burada görünecek", saltOkunur: true);
        private readonly Label lblSaglayici = Etiket("", "ikincil");
        private readonly YuvarlakButon btnKopyala = new() { Ikon = Ikon.Kopyala, Tur = ButonTuru.Hayalet, Name = "btnKopyala" };
        private readonly YuvarlakButon btnSesliOku = new() { Ikon = Ikon.Ses, Tur = ButonTuru.Hayalet, Name = "btnSesliOku" };
        private readonly YuvarlakButon btnDurdur = new() { Ikon = Ikon.Durdur, Tur = ButonTuru.Hayalet, Enabled = false, Name = "btnDurdur" };
        private readonly KartPanel pnlHata = new() { Stil = KartStili.Hata, Dock = DockStyle.Top, Visible = false, Yaricap = 10 };
        private readonly Label lblHata = Etiket("", null);
        private readonly YuvarlakButon btnTekrar = new() { Ikon = Ikon.Yenile, Tur = ButonTuru.Ikincil, Name = "btnTekrar" };

        // --- Sözlük kartı ---
        private readonly DataGridView dgvSozluk = new();
        private readonly Label lblSozlukSayisi = Etiket("", "ikincil");
        private readonly Label lblSozlukBos = BosDurumEtiketi("Çeviri yaptığınızda sözlük anlamları ve alternatif\nçeviriler eşleşme oranlarıyla burada listelenir.");

        // --- Geçmiş kartı ---
        private readonly TextBox txtAra = new() { BorderStyle = BorderStyle.None, PlaceholderText = "Geçmişte ara…", Name = "txtAra" };
        private readonly YuvarlakButon btnTumu = new() { Text = "Tümü", Tur = ButonTuru.Cip, Hap = true, Secili = true };
        private readonly YuvarlakButon btnFavoriler = new() { Ikon = Ikon.Yildiz, Text = "Favoriler", Tur = ButonTuru.Cip, Hap = true };
        private readonly ListBox lstGecmis = new()
        {
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed, Name = "lstGecmis"
        };
        private readonly Label lblGecmisSayisi = Etiket("", "ikincil");
        private readonly Label lblGecmisBos = BosDurumEtiketi("Henüz çeviri yok.\nYaptığınız çeviriler burada saklanır.");
        private readonly YuvarlakButon btnFavori = new() { Ikon = Ikon.Yildiz, Tur = ButonTuru.Hayalet };
        private readonly YuvarlakButon btnSil = new() { Ikon = Ikon.Sil, Tur = ButonTuru.Hayalet };
        private readonly YuvarlakButon btnGecmisTemizle = new() { Ikon = Ikon.Temizle, Tur = ButonTuru.Hayalet };
        private readonly YuvarlakButon btnDisaAktar = new() { Ikon = Ikon.Kaydet, Text = "Dışa aktar", Tur = ButonTuru.Ikincil };

        // --- Durum çubuğu ---
        private readonly Label lblDurum = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };

        private readonly ErrorProvider hataSaglayici = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly ToolTip ipucu = new();
        private readonly System.Windows.Forms.Timer kopyalaZamanlayici = new() { Interval = 1500 };

        public MainForm() : this(new CeviriServisi(), new GecmisServisi(), new SesliOkumaServisi()) { }

        public MainForm(ICeviriServisi ceviriServisi, GecmisServisi gecmisServisi, SesliOkumaServisi sesServisi)
        {
            _ceviriServisi = ceviriServisi;
            _gecmisServisi = gecmisServisi;
            _sesServisi = sesServisi;

            ArayuzuOlustur();
            OlaylariBagla();
            DilleriYukle();

            string? gecmisHatasi = _gecmisServisi.Yukle();
            TemaUygula();
            Durum(gecmisHatasi ?? "Hazır. Metni yazıp Çevir'e basın.", gecmisHatasi == null ? DurumTuru.Bilgi : DurumTuru.Hata);
        }

        /// <summary>96 DPI'ya göre verilen piksel değerini ekran ölçeğine çevirir.</summary>
        private int S(int px) => (int)Math.Round(px * DeviceDpi / 96f);

        // =====================================================================
        //  Arayüz kurulumu
        // =====================================================================

        private void ArayuzuOlustur()
        {
            Text = "YMH219 Translator — Çok Dilli Sözlük ve Çeviri";
            Font = new Font("Segoe UI", 10f);
            Size = new Size(S(1240), S(800));
            MinimumSize = new Size(S(1000), S(660));
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            DoubleBuffered = true;
            Shown += (_, _) => txtKaynak.Focus();

            var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(S(18), S(16), S(18), S(10)) };
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            govde.Controls.Add(SolSutunuOlustur(), 0, 0);
            govde.Controls.Add(GecmisKartiniOlustur(), 1, 0);

            // Dock sırası: önce Fill, sonra kenarlar (son eklenen en dışa yerleşir).
            Controls.Add(govde);
            Controls.Add(DurumCubugunuOlustur());
            yukleme.Height = S(3);
            Controls.Add(yukleme);
            BasligiOlustur();
            Controls.Add(pnlBaslik);

            ipucu.SetToolTip(btnTema, "Açık / koyu tema");
            ipucu.SetToolTip(btnDegistir, "Dilleri ve metinleri yer değiştir (Ctrl+D)");
            ipucu.SetToolTip(btnTemizle, "Metni temizle");
            ipucu.SetToolTip(btnCevir, "Çevir (Ctrl+Enter) — istek sürerken iptal (Esc)");
            ipucu.SetToolTip(btnKopyala, "Çeviriyi panoya kopyala");
            ipucu.SetToolTip(btnSesliOku, "Çeviriyi sesli oku");
            ipucu.SetToolTip(btnDurdur, "Sesli okumayı durdur");
            ipucu.SetToolTip(btnFavori, "Seçili kaydı favorilere ekle / çıkar");
            ipucu.SetToolTip(btnSil, "Seçili kaydı sil (Delete)");
            ipucu.SetToolTip(btnGecmisTemizle, "Tüm geçmişi sil");
            ipucu.SetToolTip(btnDisaAktar, "Geçmişi TXT veya CSV olarak kaydet");
            ipucu.SetToolTip(btnTekrar, "Tekrar dene");

            lblSaglayici.Text = _ceviriServisi.SaglayiciAdi;
            KarakterSayaciniGuncelle();
        }

        private void BasligiOlustur()
        {
            pnlBaslik.Height = S(72);
            pnlBaslik.Padding = new Padding(S(22), S(10), S(18), S(12));

            var logo = new Label
            {
                Text = Ikon.Ceviri, Font = new Font(Cizim.IkonYaziTipi, 22f), Tag = "baslik",
                AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, S(12), 0)
            };
            var baslik = new Label { Text = "YMH219 Translator", Font = new Font("Segoe UI Semibold", 15f), Tag = "baslik", AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Bottom, Margin = Padding.Empty };
            var altBaslik = new Label { Text = "Çok dilli sözlük ve çeviri  ·  MyMemory API  ·  16 dil", Tag = "baslik-ikincil", AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Margin = Padding.Empty };
            var ogrenci = new Label { Text = "İsmail Özdemir  ·  250541109", Tag = "baslik-ikincil", AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0, 0, S(14), 0) };

            btnTema.Size = new Size(S(40), S(40));
            btnTema.Anchor = AnchorStyles.Right;

            var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, Margin = Padding.Empty };
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            tablo.Controls.Add(logo, 0, 0); tablo.SetRowSpan(logo, 2);
            tablo.Controls.Add(baslik, 1, 0);
            tablo.Controls.Add(altBaslik, 1, 1);
            tablo.Controls.Add(ogrenci, 3, 0); tablo.SetRowSpan(ogrenci, 2);
            tablo.Controls.Add(btnTema, 4, 0); tablo.SetRowSpan(btnTema, 2);
            pnlBaslik.Controls.Add(tablo);
        }

        private Control SolSutunuOlustur()
        {
            var sol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, S(10), 0) };
            sol.RowStyles.Add(new RowStyle(SizeType.Absolute, S(66)));
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

            // --- Dil seçim kartı ---
            btnDegistir.Size = new Size(S(40), S(40));
            btnDegistir.Anchor = AnchorStyles.None;
            btnDegistir.Margin = new Padding(S(10), 0, S(10), 0);
            cmbKaynak.Anchor = cmbHedef.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            cmbKaynak.ItemHeight = cmbHedef.ItemHeight = S(26);

            var dilTablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            dilTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dilTablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dilTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            dilTablo.Controls.Add(cmbKaynak, 0, 0);
            dilTablo.Controls.Add(btnDegistir, 1, 0);
            dilTablo.Controls.Add(cmbHedef, 2, 0);

            var dilKarti = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(S(14), S(6), S(14), S(6)), Margin = new Padding(0, 0, 0, S(12)) };
            dilKarti.Controls.Add(dilTablo);

            // --- Kaynak & sonuç kartları ---
            btnCevir.Height = S(38);
            btnCevir.Padding = new Padding(S(18), 0, S(18), 0);
            btnCevir.AutoSize = true;
            foreach (var b in new[] { btnTemizle, btnKopyala, btnSesliOku, btnDurdur })
                b.Size = new Size(S(34), S(34));

            var kaynakKarti = Kart("KAYNAK METİN",
                baslikSag: new Control[] { btnTemizle },
                govde: txtKaynak,
                altSol: new Control[] { lblKarakter },
                altSag: new Control[] { btnCevir });
            kaynakKarti.Margin = new Padding(0, 0, S(6), S(12));

            btnTekrar.Size = new Size(S(36), S(36));
            var hataIkon = new Label { Text = Ikon.Uyari, Font = new Font(Cizim.IkonYaziTipi, 14f), Tag = "hata", AutoSize = true, Anchor = AnchorStyles.None };
            lblHata.Dock = DockStyle.Fill;
            lblHata.TextAlign = ContentAlignment.MiddleLeft;
            lblHata.AutoSize = false;
            var hataTablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            hataTablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            hataTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            hataTablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            hataTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            hataTablo.Controls.Add(hataIkon, 0, 0);
            hataTablo.Controls.Add(lblHata, 1, 0);
            btnTekrar.Anchor = AnchorStyles.None;
            hataTablo.Controls.Add(btnTekrar, 2, 0);
            pnlHata.Height = S(92);
            pnlHata.Padding = new Padding(S(12), S(6), S(10), S(6));
            pnlHata.Controls.Add(hataTablo);

            var sonucGovde = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            txtSonuc.Dock = DockStyle.Fill;
            sonucGovde.Controls.Add(txtSonuc);
            sonucGovde.Controls.Add(pnlHata);

            var sonucKarti = Kart("ÇEVİRİ",
                baslikSag: Array.Empty<Control>(),
                govde: sonucGovde,
                altSol: new Control[] { lblSaglayici },
                altSag: new Control[] { btnKopyala, btnSesliOku, btnDurdur });
            sonucKarti.Margin = new Padding(S(6), 0, 0, S(12));

            var metinler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            metinler.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            metinler.Controls.Add(kaynakKarti, 0, 0);
            metinler.Controls.Add(sonucKarti, 1, 0);

            // --- Sözlük kartı ---
            SozlukTablosunuHazirla();
            var sozlukGovde = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            sozlukGovde.Controls.Add(dgvSozluk);
            sozlukGovde.Controls.Add(lblSozlukBos);

            var sozlukKarti = Kart("SÖZLÜK  ·  ALTERNATİF ANLAMLAR",
                baslikSag: new Control[] { lblSozlukSayisi },
                govde: sozlukGovde,
                altSol: null, altSag: null);
            sozlukKarti.Margin = Padding.Empty;

            sol.Controls.Add(dilKarti, 0, 0);
            sol.Controls.Add(metinler, 0, 1);
            sol.Controls.Add(sozlukKarti, 0, 2);
            return sol;
        }

        private Control GecmisKartiniOlustur()
        {
            // Arama kutusu: yuvarlak, gri zeminli bir yüzey içinde simge + metin kutusu.
            var araIkon = new Label { Text = Ikon.Ara, Font = new Font(Cizim.IkonYaziTipi, 10f), Tag = "ikincil", AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, 0, S(6), 0) };
            txtAra.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            var araTablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            araTablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            araTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            araTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            araTablo.Controls.Add(araIkon, 0, 0);
            araTablo.Controls.Add(txtAra, 1, 0);
            var araKutusu = new KartPanel { Stil = KartStili.Yuzey, Dock = DockStyle.Top, Height = S(38), Yaricap = 19, Padding = new Padding(S(12), S(4), S(12), S(4)) };
            araKutusu.Controls.Add(araTablo);

            btnTumu.Height = btnFavoriler.Height = S(30);
            btnTumu.AutoSize = btnFavoriler.AutoSize = true;
            btnTumu.Margin = new Padding(0, 0, S(6), 0);
            var filtre = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false, Padding = new Padding(0, S(10), 0, S(8)) };
            filtre.Controls.Add(btnTumu);
            filtre.Controls.Add(btnFavoriler);

            lstGecmis.ItemHeight = Math.Min(255, S(76));
            var liste = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            liste.Controls.Add(lstGecmis);
            liste.Controls.Add(lblGecmisBos);

            var ust = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            ust.Controls.Add(liste);
            ust.Controls.Add(filtre);
            ust.Controls.Add(araKutusu);

            foreach (var b in new[] { btnFavori, btnSil, btnGecmisTemizle })
                b.Size = new Size(S(34), S(34));
            btnDisaAktar.Height = S(34);
            btnDisaAktar.AutoSize = true;

            var kart = Kart("GEÇMİŞ",
                baslikSag: new Control[] { lblGecmisSayisi },
                govde: ust,
                altSol: new Control[] { btnFavori, btnSil, btnGecmisTemizle },
                altSag: new Control[] { btnDisaAktar });
            kart.Margin = new Padding(S(8), 0, 0, 0);
            return kart;
        }

        private Control DurumCubugunuOlustur()
        {
            var kisayol = new Label
            {
                Text = "Ctrl+Enter  çevir   ·   Esc  iptal   ·   Ctrl+D  dilleri değiştir",
                Tag = "ikincil", AutoSize = true, Dock = DockStyle.Right, TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 8.5f)
            };
            var cubuk = new Panel { Dock = DockStyle.Bottom, Height = S(30), Padding = new Padding(S(22), 0, S(22), S(6)) };
            cubuk.Controls.Add(lblDurum);
            cubuk.Controls.Add(kisayol);
            return cubuk;
        }

        /// <summary>
        /// Başlık satırı (küçük büyük harfli başlık + sağda kontroller), gövde ve isteğe bağlı
        /// alt satırdan (solda / sağda kontroller) oluşan bir kart üretir.
        /// </summary>
        private KartPanel Kart(string baslik, Control[] baslikSag, Control govde, Control[]? altSol, Control[]? altSag)
        {
            var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(S(16), S(10), S(12), S(10)) };

            var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = altSol == null && altSag == null ? 2 : 3, Margin = Padding.Empty };
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, S(34)));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var baslikEtiketi = new Label
            {
                Text = baslik, Tag = "ikincil", AutoSize = true, Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI Semibold", 8.5f), Margin = Padding.Empty
            };
            var baslikSatiri = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            baslikSatiri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            baslikSatiri.Controls.Add(baslikEtiketi, 0, 0);
            baslikSatiri.Controls.Add(Akis(baslikSag, sagaYasli: true), 1, 0);
            tablo.Controls.Add(baslikSatiri, 0, 0);

            govde.Dock = DockStyle.Fill;
            govde.Margin = new Padding(0, S(4), 0, S(4));
            tablo.Controls.Add(govde, 0, 1);

            if (altSol != null || altSag != null)
            {
                tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, S(44)));
                var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
                alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                alt.Controls.Add(Akis(altSol ?? Array.Empty<Control>(), sagaYasli: false), 0, 0);
                alt.Controls.Add(Akis(altSag ?? Array.Empty<Control>(), sagaYasli: true), 1, 0);
                tablo.Controls.Add(alt, 0, 2);
            }

            kart.Controls.Add(tablo);
            return kart;
        }

        private FlowLayoutPanel Akis(Control[] kontroller, bool sagaYasli)
        {
            var akis = new FlowLayoutPanel
            {
                AutoSize = true, WrapContents = false, Margin = Padding.Empty,
                Anchor = sagaYasli ? AnchorStyles.Right : AnchorStyles.Left,
                Dock = sagaYasli ? DockStyle.None : DockStyle.Fill
            };
            foreach (var k in kontroller)
            {
                k.Margin = new Padding(S(2), 0, S(2), 0);
                if (k is Label l) { l.AutoSize = true; l.Anchor = AnchorStyles.Left; l.Padding = new Padding(0, S(8), 0, 0); }
                akis.Controls.Add(k);
            }
            return akis;
        }

        private void SozlukTablosunuHazirla()
        {
            var g = dgvSozluk;
            g.Name = "dgvSozluk";
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = g.AllowUserToDeleteRows = g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = S(30);
            g.RowTemplate.Height = S(34);
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5f);
            g.DefaultCellStyle.Padding = new Padding(S(4), 0, S(4), 0);
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Segment", HeaderText = "Kaynak ifade", FillWeight = 34 });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Translation", HeaderText = "Anlam / alternatif çeviri", FillWeight = 38 });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "MatchQuality", HeaderText = "Eşleşme", FillWeight = 16 });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "CreatedBy", HeaderText = "Kaynak", FillWeight = 12 });
            foreach (DataGridViewColumn c in g.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        // --- Kontrol fabrikaları ---

        private static DilKutusu YeniDilKutusu(string ad) => new()
        {
            Name = ad, Font = new Font("Segoe UI", 10.5f), MaxDropDownItems = 12
        };

        private static TextBox MetinKutusu(string ad, string yerTutucu, bool saltOkunur) => new()
        {
            Name = ad, Multiline = true, ScrollBars = ScrollBars.None, BorderStyle = BorderStyle.None,
            ReadOnly = saltOkunur, PlaceholderText = yerTutucu, Font = new Font("Segoe UI", 13f)
        };

        private static Label Etiket(string metin, string? etiketTuru) => new() { Text = metin, Tag = etiketTuru, AutoSize = true };

        private static Label BosDurumEtiketi(string metin) => new()
        {
            Text = metin, Tag = "ikincil", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
        };

        // =====================================================================
        //  Olaylar
        // =====================================================================

        private void DilleriYukle()
        {
            cmbKaynak.Items.AddRange(LanguageOption.SupportedLanguages.Cast<object>().ToArray());
            cmbHedef.Items.AddRange(LanguageOption.SupportedLanguages.Cast<object>().ToArray());
            cmbKaynak.SelectedItem = LanguageOption.FindByCode("tr");
            cmbHedef.SelectedItem = LanguageOption.FindByCode("en");
        }

        private void OlaylariBagla()
        {
            btnCevir.Click += async (_, _) => await CevirVeyaIptalEtAsync();
            btnTekrar.Click += async (_, _) => await CevirVeyaIptalEtAsync();
            btnTemizle.Click += (_, _) => Temizle();
            btnKopyala.Click += (_, _) => Kopyala();
            btnSesliOku.Click += (_, _) => SesliOku();
            btnDurdur.Click += (_, _) => _sesServisi.Durdur();
            btnDegistir.Click += (_, _) => DilleriDegistir();
            btnTema.Click += (_, _) =>
            {
                Tema.Degistir(Tema.Aktif.Koyu ? Tema.Acik : Tema.KoyuTema);
                TemaUygula();
            };

            cmbKaynak.DrawItem += DilKutusuCiz;
            cmbHedef.DrawItem += DilKutusuCiz;
            cmbKaynak.SelectedIndexChanged += (_, _) => hataSaglayici.SetError(cmbHedef, "");
            cmbHedef.SelectedIndexChanged += (_, _) => hataSaglayici.SetError(cmbHedef, "");

            foreach (var kutu in new[] { txtKaynak, txtSonuc })
            {
                kutu.TextChanged += (_, _) => KaydirmaCubugunuAyarla(kutu);
                kutu.Resize += (_, _) => KaydirmaCubugunuAyarla(kutu);
            }

            txtKaynak.TextChanged += (_, _) =>
            {
                KarakterSayaciniGuncelle();
                hataSaglayici.SetError(txtKaynak, "");
                pnlHata.Visible = false;
            };

            dgvSozluk.CellPainting += SozlukHucresiCiz;
            dgvSozluk.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex < 0) return;
                txtSonuc.Text = dgvSozluk.Rows[e.RowIndex].Cells["Translation"].Value?.ToString() ?? txtSonuc.Text;
                Durum("Seçilen anlam çeviri olarak kullanıldı.", DurumTuru.Basari);
            };

            _gecmisServisi.Degisti += (_, _) => GecmisiListele();
            txtAra.TextChanged += (_, _) => GecmisiListele();
            btnTumu.Click += (_, _) => FiltreSec(false);
            btnFavoriler.Click += (_, _) => FiltreSec(true);
            lstGecmis.DrawItem += GecmisOgesiCiz;
            lstGecmis.SelectedIndexChanged += (_, _) => btnFavori.Ikon = (lstGecmis.SelectedItem as TranslationHistoryItem)?.IsFavorite == true ? Ikon.DoluYildiz : Ikon.Yildiz;
            lstGecmis.DoubleClick += (_, _) => GecmistenYukle();
            lstGecmis.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Delete) GecmisKaydiniSil();
                else if (e.KeyCode == Keys.Enter) GecmistenYukle();
            };
            lstGecmis.Resize += (_, _) => lstGecmis.Invalidate();
            btnFavori.Click += (_, _) => FavoriDegistir();
            btnSil.Click += (_, _) => GecmisKaydiniSil();
            btnGecmisTemizle.Click += (_, _) => GecmisiTemizle();
            btnDisaAktar.Click += (_, _) => DisaAktar();

            kopyalaZamanlayici.Tick += (_, _) => { kopyalaZamanlayici.Stop(); btnKopyala.Ikon = Ikon.Kopyala; };

            _sesServisi.OkumaBitti += (_, _) => GuvenliCalistir(() => btnDurdur.Enabled = false);
            if (!_sesServisi.Kullanilabilir)
            {
                btnSesliOku.Enabled = false;
                ipucu.SetToolTip(btnSesliOku, "Bu bilgisayarda konuşma motoru bulunamadı");
            }

            FormClosing += (_, _) =>
            {
                _iptalKaynagi?.Cancel();
                _sesServisi.Dispose();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Tema.Aktif.Uygula(this); // başlık çubuğu rengi pencere tutamacı gerektirir
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Enter:
                    _ = CevirVeyaIptalEtAsync();
                    return true;
                case Keys.Escape when _iptalKaynagi != null:
                    _iptalKaynagi.Cancel();
                    return true;
                case Keys.Control | Keys.D when btnDegistir.Enabled:
                    DilleriDegistir();
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // =====================================================================
        //  Çeviri (asenkron)
        // =====================================================================

        private async Task CevirVeyaIptalEtAsync()
        {
            // İstek sürüyorsa aynı düğme iptal işlevi görür.
            if (_iptalKaynagi != null)
            {
                _iptalKaynagi.Cancel();
                return;
            }

            var kaynak = cmbKaynak.SelectedItem as LanguageOption;
            var hedef = cmbHedef.SelectedItem as LanguageOption;

            // Ağa çıkmadan önce girdi kontrolü (servis de ayrıca kontrol eder).
            string? hata = _ceviriServisi.GirdiyiDogrula(txtKaynak.Text, kaynak?.Code, hedef?.Code);
            if (hata != null)
            {
                Control hedefKontrol = string.IsNullOrWhiteSpace(txtKaynak.Text) ||
                                       txtKaynak.Text.Trim().Length > _ceviriServisi.MaksimumKarakter
                    ? txtKaynak : cmbHedef;
                hataSaglayici.SetError(hedefKontrol, hata);
                Durum(hata, DurumTuru.Hata);
                hedefKontrol.Focus();
                return;
            }

            MesgulModu(true);
            _iptalKaynagi = new CancellationTokenSource();
            TranslationResult sonuc;
            try
            {
                // await: istek sürerken arayüz iş parçacığı serbest kalır, form donmaz.
                sonuc = await _ceviriServisi.CevirAsync(
                    txtKaynak.Text, kaynak!.Code, hedef!.Code, _iptalKaynagi.Token);
            }
            catch (Exception ex)
            {
                // Servis hataları sonuç nesnesiyle döner; buraya yalnızca beklenmeyen durumlar düşer.
                sonuc = new TranslationResult { ErrorMessage = "Beklenmeyen bir hata oluştu: " + ex.Message };
            }
            finally
            {
                _iptalKaynagi.Dispose();
                _iptalKaynagi = null;
                MesgulModu(false);
            }

            // Arayüz normal hâline döndükten sonra sonuç / hata gösterilir.
            SonucuGoster(sonuc);
        }

        private void SonucuGoster(TranslationResult sonuc)
        {
            dgvSozluk.Rows.Clear();
            SozlukBosDurumu();

            if (!sonuc.IsSuccess)
            {
                Durum(sonuc.ErrorMessage, DurumTuru.Hata);
                bool iptal = sonuc.ErrorMessage.Contains("iptal");
                if (!iptal)
                {
                    // Hata, sonuç kartının üstünde "Tekrar dene" düğmeli bir bant olarak gösterilir.
                    lblHata.Text = (sonuc.IsNetworkError ? "Bağlantı hatası\n" : "Çeviri yapılamadı\n") + sonuc.ErrorMessage;
                    pnlHata.Visible = true;
                    System.Media.SystemSounds.Exclamation.Play();
                }
                lblSaglayici.Text = $"{_ceviriServisi.SaglayiciAdi}  ·  {sonuc.ElapsedMs} ms";
                return;
            }

            pnlHata.Visible = false;
            txtSonuc.Text = sonuc.TranslatedText;
            lblSaglayici.Text = $"{_ceviriServisi.SaglayiciAdi}  ·  {sonuc.ElapsedMs} ms";
            foreach (DictionaryMatch m in sonuc.AlternativeMatches)
                dgvSozluk.Rows.Add(m.Segment, m.Translation, m.MatchQuality, m.CreatedBy);
            dgvSozluk.ClearSelection();
            SozlukBosDurumu();

            _gecmisServisi.Ekle(sonuc);
            Durum($"Çeviri tamamlandı ({sonuc.SourceLanguageCode.ToUpperInvariant()} → {sonuc.TargetLanguageCode.ToUpperInvariant()}), " +
                  $"{sonuc.AlternativeMatches.Count} sözlük eşleşmesi bulundu.", DurumTuru.Basari);
        }

        private void MesgulModu(bool mesgul)
        {
            yukleme.Aktif = mesgul;
            btnCevir.Text = mesgul ? "İptal" : "Çevir";
            btnCevir.Ikon = mesgul ? Ikon.Durdur : Ikon.Ceviri;
            txtKaynak.ReadOnly = mesgul;
            cmbKaynak.Enabled = cmbHedef.Enabled = btnDegistir.Enabled = btnTekrar.Enabled = !mesgul;
            if (mesgul)
            {
                pnlHata.Visible = false;
                Durum("Çeviri servisine istek gönderiliyor…", DurumTuru.Bilgi);
            }
        }

        // =====================================================================
        //  Yardımcı işlemler
        // =====================================================================

        private void DilleriDegistir()
        {
            object? k = cmbKaynak.SelectedItem;
            cmbKaynak.SelectedItem = cmbHedef.SelectedItem;
            cmbHedef.SelectedItem = k;

            if (!string.IsNullOrWhiteSpace(txtSonuc.Text))
            {
                txtKaynak.Text = txtSonuc.Text;
                txtSonuc.Clear();
                dgvSozluk.Rows.Clear();
                SozlukBosDurumu();
            }
            Durum("Diller yer değiştirdi.", DurumTuru.Bilgi);
        }

        private void Temizle()
        {
            _sesServisi.Durdur();
            txtKaynak.Clear();
            txtSonuc.Clear();
            dgvSozluk.Rows.Clear();
            SozlukBosDurumu();
            hataSaglayici.Clear();
            pnlHata.Visible = false;
            lblSaglayici.Text = _ceviriServisi.SaglayiciAdi;
            Durum("Temizlendi.", DurumTuru.Bilgi);
            txtKaynak.Focus();
        }

        private void Kopyala()
        {
            if (string.IsNullOrWhiteSpace(txtSonuc.Text))
            {
                Durum("Kopyalanacak bir çeviri yok.", DurumTuru.Hata);
                return;
            }
            try
            {
                Clipboard.SetText(txtSonuc.Text);
                btnKopyala.Ikon = ""; // onay işareti, kısa süre sonra geri döner
                kopyalaZamanlayici.Start();
                Durum("Çeviri panoya kopyalandı.", DurumTuru.Basari);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                Durum("Pano şu anda başka bir uygulama tarafından kullanılıyor.", DurumTuru.Hata);
            }
        }

        private void SesliOku()
        {
            var hedef = cmbHedef.SelectedItem as LanguageOption;
            bool basladi = _sesServisi.Oku(txtSonuc.Text, hedef?.CultureCode ?? "en-US", out string? not);
            btnDurdur.Enabled = basladi;
            if (!basladi) Durum(not!, DurumTuru.Hata);
            else Durum(not ?? "Çeviri sesli okunuyor…", DurumTuru.Bilgi);
        }

        private void KarakterSayaciniGuncelle()
        {
            int uzunluk = txtKaynak.Text.Trim().Length;
            int sinir = _ceviriServisi.MaksimumKarakter;
            lblKarakter.Text = $"{uzunluk} / {sinir}";
            lblKarakter.ForeColor = uzunluk > sinir ? Tema.Aktif.Hata : Tema.Aktif.IkincilMetin;
        }

        /// <summary>Kaydırma çubuğu yalnızca metin kutuya sığmadığında görünür.</summary>
        private static void KaydirmaCubugunuAyarla(TextBox kutu)
        {
            int genislik = Math.Max(10, kutu.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            int yukseklik = TextRenderer.MeasureText(kutu.Text + "W", kutu.Font, new Size(genislik, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            var gereken = yukseklik > kutu.ClientSize.Height ? ScrollBars.Vertical : ScrollBars.None;
            if (kutu.ScrollBars != gereken) kutu.ScrollBars = gereken;
        }

        private void SozlukBosDurumu()
        {
            bool bos = dgvSozluk.Rows.Count == 0;
            dgvSozluk.Visible = !bos;
            lblSozlukBos.Visible = bos;
            lblSozlukSayisi.Text = bos ? "" : $"{dgvSozluk.Rows.Count} sonuç";
        }

        // --- Geçmiş ---

        private void FiltreSec(bool favoriler)
        {
            _yalnizcaFavoriler = favoriler;
            btnTumu.Secili = !favoriler;
            btnFavoriler.Secili = favoriler;
            GecmisiListele();
        }

        private void GecmisiListele()
        {
            var secili = lstGecmis.SelectedItem as TranslationHistoryItem;
            var liste = _gecmisServisi.Filtrele(txtAra.Text, _yalnizcaFavoriler).ToList();

            lstGecmis.BeginUpdate();
            lstGecmis.Items.Clear();
            lstGecmis.Items.AddRange(liste.Cast<object>().ToArray());
            if (secili != null && liste.Contains(secili)) lstGecmis.SelectedItem = secili;
            lstGecmis.EndUpdate();

            bool bos = liste.Count == 0;
            lstGecmis.Visible = !bos;
            lblGecmisBos.Visible = bos;
            lblGecmisBos.Text = _gecmisServisi.Kayitlar.Count == 0
                ? "Henüz çeviri yok.\nYaptığınız çeviriler burada saklanır."
                : "Bu filtreye uyan kayıt yok.";
            lblGecmisSayisi.Text = $"{_gecmisServisi.Kayitlar.Count} kayıt";
        }

        private TranslationHistoryItem? SeciliKayit()
        {
            if (lstGecmis.SelectedItem is TranslationHistoryItem k) return k;
            Durum("Lütfen geçmişten bir kayıt seçin.", DurumTuru.Hata);
            return null;
        }

        private void GecmistenYukle()
        {
            if (SeciliKayit() is not { } k) return;
            cmbKaynak.SelectedItem = LanguageOption.FindByCode(k.SourceLanguageCode);
            cmbHedef.SelectedItem = LanguageOption.FindByCode(k.TargetLanguageCode);
            txtKaynak.Text = k.SourceText;
            txtSonuc.Text = k.TranslatedText;
            dgvSozluk.Rows.Clear();
            SozlukBosDurumu();
            Durum($"Geçmişten yüklendi: {k.FormattedDate}", DurumTuru.Bilgi);
        }

        private void FavoriDegistir()
        {
            if (SeciliKayit() is not { } k) return;
            _gecmisServisi.FavoriDegistir(k);
            btnFavori.Ikon = k.IsFavorite ? Ikon.DoluYildiz : Ikon.Yildiz;
            Durum(k.IsFavorite ? "Favorilere eklendi." : "Favorilerden çıkarıldı.", DurumTuru.Basari);
        }

        private void GecmisKaydiniSil()
        {
            if (SeciliKayit() is not { } k) return;
            _gecmisServisi.Sil(k);
            Durum("Kayıt geçmişten silindi.", DurumTuru.Bilgi);
        }

        private void GecmisiTemizle()
        {
            if (_gecmisServisi.Kayitlar.Count == 0) return;
            var onay = MessageBox.Show(this, $"{_gecmisServisi.Kayitlar.Count} kaydın tamamı silinsin mi? (Favoriler dahil)",
                "Geçmişi Temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (onay != DialogResult.Yes) return;
            _gecmisServisi.Temizle();
            Durum("Geçmiş temizlendi.", DurumTuru.Bilgi);
        }

        private void DisaAktar()
        {
            var kayitlar = _gecmisServisi.Filtrele(txtAra.Text, _yalnizcaFavoriler).ToList();
            if (kayitlar.Count == 0)
            {
                Durum("Dışa aktarılacak kayıt yok.", DurumTuru.Hata);
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Title = "Çeviri geçmişini dışa aktar",
                Filter = "Metin dosyası (*.txt)|*.txt|CSV - Excel (*.csv)|*.csv",
                FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmm}"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _gecmisServisi.DisaAktar(dlg.FileName, kayitlar);
                Durum($"{kayitlar.Count} kayıt dışa aktarıldı: {dlg.FileName}", DurumTuru.Basari);
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Dışa Aktarma Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        //  Özel çizimler
        // =====================================================================

        /// <summary>Dil kutusu: Türkçe ad kalın, yerel ad ve kod soluk renkte.</summary>
        private void DilKutusuCiz(object? sender, DrawItemEventArgs e)
        {
            if (sender is not ComboBox kutu || e.Index < 0) return;
            var t = Tema.Aktif;
            if (kutu.Items[e.Index] is not LanguageOption dil) return;
            bool kapali = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool secili = (e.State & DrawItemState.Selected) != 0 && !kapali;

            using (var zemin = new SolidBrush(secili ? t.VurguAcik : kutu.BackColor))
                e.Graphics.FillRectangle(zemin, e.Bounds);

            using var kalin = new Font("Segoe UI Semibold", kutu.Font.SizeInPoints);
            var r = new Rectangle(e.Bounds.X + S(6), e.Bounds.Y, e.Bounds.Width - S(6), e.Bounds.Height);
            var bayrak = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics, dil.TurkishName, kalin, r, secili ? t.Vurgu : t.Metin, bayrak);

            int w = TextRenderer.MeasureText(e.Graphics, dil.TurkishName, kalin, r.Size, bayrak).Width;
            var r2 = new Rectangle(r.X + w + S(8), r.Y, Math.Max(0, r.Width - w - S(8)), r.Height);
            TextRenderer.DrawText(e.Graphics, $"{dil.NativeName}  ·  {dil.Code.ToUpperInvariant()}", kutu.Font, r2, t.IkincilMetin, bayrak);
        }

        /// <summary>Geçmiş öğesi: dil çifti rozeti + tarih, kaynak metin (kalın), çeviri (soluk).</summary>
        private void GecmisOgesiCiz(object? sender, DrawItemEventArgs e)
        {
            var t = Tema.Aktif;
            var g = e.Graphics;
            using (var zemin = new SolidBrush(lstGecmis.BackColor)) g.FillRectangle(zemin, e.Bounds);
            if (e.Index < 0 || e.Index >= lstGecmis.Items.Count) return;

            if (lstGecmis.Items[e.Index] is not TranslationHistoryItem k) return;
            bool secili = (e.State & DrawItemState.Selected) != 0;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var kutu = new RectangleF(e.Bounds.X + 1, e.Bounds.Y + S(3), e.Bounds.Width - 3, e.Bounds.Height - S(6));
            using (var yol = Cizim.YuvarlakDikdortgen(kutu, S(10)))
            {
                if (secili)
                {
                    using var f = new SolidBrush(t.VurguAcik);
                    g.FillPath(f, yol);
                }
                else
                {
                    using var p = new Pen(t.Kenar);
                    g.DrawPath(p, yol);
                }
            }

            int x = (int)kutu.X + S(12);
            int genislik = (int)kutu.Width - S(24);
            int y = (int)kutu.Y + S(8);

            // Dil çifti rozeti
            using var kucuk = new Font("Segoe UI Semibold", 7.75f);
            string cift = k.PairDisplay;
            Size rozetMetin = TextRenderer.MeasureText(g, cift, kucuk, Size.Empty, TextFormatFlags.NoPadding);
            var rozet = new RectangleF(x, y, rozetMetin.Width + S(12), rozetMetin.Height + S(4));
            using (var yol = Cizim.YuvarlakDikdortgen(rozet, rozet.Height / 2))
            using (var f = new SolidBrush(secili ? t.Kart : t.VurguAcik))
                g.FillPath(f, yol);
            TextRenderer.DrawText(g, cift, kucuk, Rectangle.Round(rozet), t.Vurgu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // Tarih ve favori yıldızı (sağda)
            var sag = new Rectangle(x, y, genislik, (int)rozet.Height);
            TextRenderer.DrawText(g, k.FormattedDate, kucuk, sag, t.IkincilMetin,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (k.IsFavorite)
            {
                int tarihW = TextRenderer.MeasureText(g, k.FormattedDate, kucuk, Size.Empty, TextFormatFlags.NoPadding).Width;
                using var ikon = new Font(Cizim.IkonYaziTipi, 9f);
                var yildiz = new Rectangle(x, y, genislik - tarihW - S(6), (int)rozet.Height);
                TextRenderer.DrawText(g, Ikon.DoluYildiz, ikon, yildiz, Color.FromArgb(245, 158, 11),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            // Kaynak ve çeviri metinleri (tek satır, taşanlar "…")
            var bayrak = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            int satir1 = (int)rozet.Bottom + S(5);
            using var kalin = new Font("Segoe UI Semibold", 9.75f);
            TextRenderer.DrawText(g, TekSatir(k.SourceText), kalin, new Rectangle(x, satir1, genislik, kalin.Height), t.Metin, bayrak);
            using var normal = new Font("Segoe UI", 9.25f);
            TextRenderer.DrawText(g, TekSatir(k.TranslatedText), normal, new Rectangle(x, satir1 + kalin.Height + S(1), genislik, normal.Height), t.IkincilMetin, bayrak);
        }

        private static string TekSatir(string s) => s.Replace("\r", " ").Replace("\n", " ").Trim();

        /// <summary>Eşleşme sütununda yüzdeyi küçük bir ilerleme çubuğu olarak çizer.</summary>
        private void SozlukHucresiCiz(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != dgvSozluk.Columns["MatchQuality"]!.Index || e.Graphics == null) return;

            var t = Tema.Aktif;
            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            double oran = Math.Clamp(Convert.ToDouble(e.Value ?? 0) / 100.0, 0, 1);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int pad = S(6);
            string metin = $"%{oran * 100:0}";
            int metinW = TextRenderer.MeasureText(metin, dgvSozluk.Font).Width;
            var cubuk = new RectangleF(e.CellBounds.X + pad, e.CellBounds.Y + e.CellBounds.Height / 2f - S(3),
                Math.Max(S(10), e.CellBounds.Width - pad * 3 - metinW), S(6));

            Color renk = oran >= 0.8 ? t.Basari : oran >= 0.6 ? t.Vurgu : Color.FromArgb(245, 158, 11);
            using (var yol = Cizim.YuvarlakDikdortgen(cubuk, S(3)))
            using (var f = new SolidBrush(t.Yuzey)) g.FillPath(f, yol);
            if (oran > 0)
            {
                var dolu = new RectangleF(cubuk.X, cubuk.Y, Math.Max(cubuk.Height, (float)(cubuk.Width * oran)), cubuk.Height);
                using var yol = Cizim.YuvarlakDikdortgen(dolu, S(3));
                using var f = new SolidBrush(renk);
                g.FillPath(f, yol);
            }

            var metinAlan = new Rectangle((int)cubuk.Right + pad, e.CellBounds.Y, metinW + pad, e.CellBounds.Height);
            TextRenderer.DrawText(g, metin, dgvSozluk.Font, metinAlan, t.Metin, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            e.Handled = true;
        }

        // --- Durum / tema ---

        private enum DurumTuru { Bilgi, Basari, Hata }

        private void Durum(string mesaj, DurumTuru tur)
        {
            _sonDurumTuru = tur;
            lblDurum.Text = "●  " + mesaj.Replace("\n", " ");
            lblDurum.ForeColor = tur switch
            {
                DurumTuru.Hata => Tema.Aktif.Hata,
                DurumTuru.Basari => Tema.Aktif.Basari,
                _ => Tema.Aktif.IkincilMetin
            };
        }

        private void TemaUygula()
        {
            SuspendLayout();
            Tema.Aktif.Uygula(this);
            btnTema.Ikon = Tema.Aktif.Koyu ? Ikon.Gunes : Ikon.Ay;
            KarakterSayaciniGuncelle();
            Durum(lblDurum.Text.TrimStart('●', ' '), _sonDurumTuru);
            ResumeLayout(true);
            Invalidate(true);
        }

        private void GuvenliCalistir(Action eylem)
        {
            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke(eylem);
            else eylem();
        }
    }
}
