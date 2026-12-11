using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using TranslatorApp.Models;
using TranslatorApp.Services;

namespace TranslatorApp.UI
{
    /// <summary>
    /// Ana çeviri penceresi. Arayüz kodla oluşturulur; iş mantığı servis sınıflarındadır:
    /// <see cref="ICeviriServisi"/> (API), <see cref="GecmisServisi"/> (geçmiş), <see cref="SesliOkumaServisi"/> (TTS).
    /// </summary>
    [DesignerCategory("Code")]
    public class MainForm : Form
    {
        private readonly ICeviriServisi _ceviriServisi;
        private readonly GecmisServisi _gecmisServisi;
        private readonly SesliOkumaServisi _sesServisi;

        private CancellationTokenSource? _iptalKaynagi;
        private Tema _tema = Tema.Acik;

        // --- Kontroller ---
        private readonly ComboBox cmbKaynak = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
        private readonly ComboBox cmbHedef = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
        private readonly Button btnDegistir = new() { Text = "⇄", Width = 46, Height = 30 };
        private readonly CheckBox chkKoyuTema = new() { Text = "Koyu tema", AutoSize = true, Anchor = AnchorStyles.Right };

        private readonly TextBox txtKaynak = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12f) };
        private readonly TextBox txtSonuc = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, ReadOnly = true, Font = new Font("Segoe UI", 12f) };
        private readonly Label lblKarakter = new() { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleRight, Height = 20 };
        private readonly Label lblSaglayici = new() { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleRight, Height = 20 };

        private readonly Button btnCevir = new() { Text = "Çevir  (Ctrl+Enter)", Width = 170, Height = 34, Tag = "vurgu" };
        private readonly Button btnTemizle = new() { Text = "Temizle", Width = 90, Height = 34 };
        private readonly Button btnKopyala = new() { Text = "Kopyala", Width = 90, Height = 34 };
        private readonly Button btnSesliOku = new() { Text = "🔊 Sesli Oku", Width = 120, Height = 34 };
        private readonly Button btnDurdur = new() { Text = "■ Durdur", Width = 90, Height = 34, Enabled = false };

        private readonly DataGridView dgvSozluk = new();

        private readonly TextBox txtAra = new() { Dock = DockStyle.Fill, PlaceholderText = "Geçmişte ara..." };
        private readonly CheckBox chkFavoriler = new() { Text = "Yalnızca favoriler", AutoSize = true };
        private readonly ListBox lstGecmis = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
        private readonly Button btnFavori = new() { Text = "★ Favori", Width = 80, Height = 30 };
        private readonly Button btnSil = new() { Text = "Sil", Width = 55, Height = 30 };
        private readonly Button btnGecmisTemizle = new() { Text = "Tümünü Sil", Width = 90, Height = 30 };
        private readonly Button btnDisaAktar = new() { Text = "Dışa Aktar", Width = 90, Height = 30 };

        private readonly StatusStrip durumCubugu = new();
        private readonly ToolStripStatusLabel lblDurum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft, Tag = "durum" };
        private readonly ToolStripProgressBar prgIstek = new() { Style = ProgressBarStyle.Marquee, Visible = false, Width = 120 };
        private readonly ToolStripStatusLabel lblSure = new();

        private readonly ErrorProvider hataSaglayici = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private readonly ToolTip ipucu = new();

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
            Durum(gecmisHatasi ?? "Hazır. Metni girip Çevir'e basın.", gecmisHatasi == null ? DurumTuru.Bilgi : DurumTuru.Hata);
        }

        // =====================================================================
        //  Arayüz kurulumu
        // =====================================================================

        private void ArayuzuOlustur()
        {
            Text = "YMH 219 - Çok Dilli Sözlük ve Çeviri | İsmail Özdemir (250541109)";
            Font = new Font("Segoe UI", 10f);
            Size = new Size(1180, 740);
            MinimumSize = new Size(960, 620);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            txtKaynak.Name = "txtKaynak";
            txtSonuc.Name = "txtSonuc";
            btnCevir.Name = "btnCevir";
            chkKoyuTema.Name = "chkKoyuTema";
            Shown += (_, _) => txtKaynak.Focus();

            // Yüksek DPI'da yazıların kesilmemesi için düğmeler metne göre genişler.
            foreach (var b in new[] { btnCevir, btnTemizle, btnKopyala, btnSesliOku, btnDurdur,
                                      btnFavori, btnSil, btnGecmisTemizle, btnDisaAktar })
            {
                b.AutoSize = true;
                b.AutoSizeMode = AutoSizeMode.GrowOnly;
                b.Padding = new Padding(6, 0, 6, 0);
            }

            // --- Dil seçim çubuğu ---
            var dilCubugu = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 6, Padding = new Padding(0, 0, 0, 6) };
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dilCubugu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            dilCubugu.Controls.Add(Etiket("Kaynak dil:"), 0, 0);
            dilCubugu.Controls.Add(cmbKaynak, 1, 0);
            dilCubugu.Controls.Add(btnDegistir, 2, 0);
            dilCubugu.Controls.Add(Etiket("Hedef dil:"), 3, 0);
            dilCubugu.Controls.Add(cmbHedef, 4, 0);
            dilCubugu.Controls.Add(chkKoyuTema, 5, 0);

            // --- Metin alanları ---
            var grpKaynak = new GroupBox { Text = "Kaynak Metin", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpKaynak.Controls.Add(txtKaynak);
            grpKaynak.Controls.Add(lblKarakter);

            var grpSonuc = new GroupBox { Text = "Çeviri", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpSonuc.Controls.Add(txtSonuc);
            grpSonuc.Controls.Add(lblSaglayici);

            var metinler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            metinler.Controls.Add(grpKaynak, 0, 0);
            metinler.Controls.Add(grpSonuc, 1, 0);

            // --- İşlem düğmeleri ---
            var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Padding = new Padding(0, 4, 0, 4) };
            dugmeler.Controls.AddRange(new Control[] { btnCevir, btnTemizle, btnKopyala, btnSesliOku, btnDurdur });

            // --- Sözlük tablosu ---
            dgvSozluk.Dock = DockStyle.Fill;
            dgvSozluk.ReadOnly = true;
            dgvSozluk.AllowUserToAddRows = false;
            dgvSozluk.AllowUserToDeleteRows = false;
            dgvSozluk.AllowUserToResizeRows = false;
            dgvSozluk.RowHeadersVisible = false;
            dgvSozluk.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvSozluk.MultiSelect = false;
            dgvSozluk.BorderStyle = BorderStyle.None;
            dgvSozluk.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvSozluk.Columns.Add(new DataGridViewTextBoxColumn { Name = "Segment", HeaderText = "Kaynak İfade", FillWeight = 35 });
            dgvSozluk.Columns.Add(new DataGridViewTextBoxColumn { Name = "Translation", HeaderText = "Anlam / Alternatif Çeviri", FillWeight = 40 });
            dgvSozluk.Columns.Add(new DataGridViewTextBoxColumn { Name = "MatchQuality", HeaderText = "Eşleşme %", FillWeight = 10 });
            dgvSozluk.Columns.Add(new DataGridViewTextBoxColumn { Name = "CreatedBy", HeaderText = "Kaynak", FillWeight = 15 });

            var grpSozluk = new GroupBox { Text = "Sözlük / Alternatif Anlamlar (çift tıkla: çeviri olarak kullan)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpSozluk.Controls.Add(dgvSozluk);

            var solPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0, 0, 8, 0) };
            solPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            solPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            solPanel.Controls.Add(dilCubugu, 0, 0);
            solPanel.Controls.Add(metinler, 0, 1);
            solPanel.Controls.Add(dugmeler, 0, 2);
            solPanel.Controls.Add(grpSozluk, 0, 3);

            // --- Geçmiş paneli ---
            var gecmisDugmeleri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 4, 0, 0) };
            gecmisDugmeleri.Controls.AddRange(new Control[] { btnFavori, btnSil, btnGecmisTemizle, btnDisaAktar });

            var gecmisDuzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            gecmisDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            gecmisDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            gecmisDuzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            gecmisDuzen.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            gecmisDuzen.Controls.Add(txtAra, 0, 0);
            gecmisDuzen.Controls.Add(chkFavoriler, 0, 1);
            gecmisDuzen.Controls.Add(lstGecmis, 0, 2);
            gecmisDuzen.Controls.Add(gecmisDugmeleri, 0, 3);

            var grpGecmis = new GroupBox { Text = "Çeviri Geçmişi (çift tıkla: yeniden yükle)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpGecmis.Controls.Add(gecmisDuzen);

            // --- Kök düzen ---
            var kok = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10) };
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            kok.Controls.Add(solPanel, 0, 0);
            kok.Controls.Add(grpGecmis, 1, 0);

            durumCubugu.Items.AddRange(new ToolStripItem[] { lblDurum, prgIstek, lblSure });

            Controls.Add(kok);
            Controls.Add(durumCubugu);

            ipucu.SetToolTip(btnDegistir, "Kaynak ve hedef dili (ve metinleri) yer değiştir");
            ipucu.SetToolTip(btnSesliOku, "Çevrilen metni hedef dilin sesiyle oku");
            ipucu.SetToolTip(btnDisaAktar, "Geçmişi TXT veya CSV dosyasına kaydet");
            lblSaglayici.Text = $"Servis: {_ceviriServisi.SaglayiciAdi}";
            KarakterSayaciniGuncelle();
        }

        private static Label Etiket(string metin) =>
            new() { Text = metin, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) };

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
            btnTemizle.Click += (_, _) => Temizle();
            btnKopyala.Click += (_, _) => Kopyala();
            btnSesliOku.Click += (_, _) => SesliOku();
            btnDurdur.Click += (_, _) => _sesServisi.Durdur();
            btnDegistir.Click += (_, _) => DilleriDegistir();
            chkKoyuTema.CheckedChanged += (_, _) => { _tema = chkKoyuTema.Checked ? Tema.Koyu : Tema.Acik; TemaUygula(); };

            txtKaynak.TextChanged += (_, _) => { KarakterSayaciniGuncelle(); hataSaglayici.SetError(txtKaynak, ""); };
            cmbKaynak.SelectedIndexChanged += (_, _) => hataSaglayici.SetError(cmbHedef, "");
            cmbHedef.SelectedIndexChanged += (_, _) => hataSaglayici.SetError(cmbHedef, "");

            dgvSozluk.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0)
                    txtSonuc.Text = dgvSozluk.Rows[e.RowIndex].Cells["Translation"].Value?.ToString() ?? txtSonuc.Text;
            };

            _gecmisServisi.Degisti += (_, _) => GecmisiListele();
            txtAra.TextChanged += (_, _) => GecmisiListele();
            chkFavoriler.CheckedChanged += (_, _) => GecmisiListele();
            lstGecmis.DoubleClick += (_, _) => GecmistenYukle();
            lstGecmis.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) GecmisKaydiniSil(); };
            btnFavori.Click += (_, _) => FavoriDegistir();
            btnSil.Click += (_, _) => GecmisKaydiniSil();
            btnGecmisTemizle.Click += (_, _) => GecmisiTemizle();
            btnDisaAktar.Click += (_, _) => DisaAktar();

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

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Enter))
            {
                _ = CevirVeyaIptalEtAsync();
                return true;
            }
            if (keyData == Keys.Escape && _iptalKaynagi != null)
            {
                _iptalKaynagi.Cancel();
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

            // Arayüz normal hâline döndükten sonra sonuç / hata mesajı gösterilir.
            SonucuGoster(sonuc);
        }

        private void SonucuGoster(TranslationResult sonuc)
        {
            lblSure.Text = $"{sonuc.ElapsedMs} ms";
            dgvSozluk.Rows.Clear();

            if (!sonuc.IsSuccess)
            {
                Durum(sonuc.ErrorMessage, DurumTuru.Hata);
                if (sonuc.IsNetworkError)
                {
                    MessageBox.Show(this, sonuc.ErrorMessage, "Bağlantı Hatası",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else if (!sonuc.ErrorMessage.Contains("iptal"))
                {
                    MessageBox.Show(this, sonuc.ErrorMessage, "Çeviri Yapılamadı",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            txtSonuc.Text = sonuc.TranslatedText;
            foreach (DictionaryMatch m in sonuc.AlternativeMatches)
                dgvSozluk.Rows.Add(m.Segment, m.Translation, m.MatchQuality, m.CreatedBy);

            _gecmisServisi.Ekle(sonuc);
            Durum($"Çeviri tamamlandı ({sonuc.SourceLanguageCode.ToUpperInvariant()} → {sonuc.TargetLanguageCode.ToUpperInvariant()}), " +
                  $"{sonuc.AlternativeMatches.Count} sözlük eşleşmesi bulundu.", DurumTuru.Basari);
        }

        private void MesgulModu(bool mesgul)
        {
            prgIstek.Visible = mesgul;
            btnCevir.Text = mesgul ? "İptal  (Esc)" : "Çevir  (Ctrl+Enter)";
            txtKaynak.ReadOnly = mesgul;
            cmbKaynak.Enabled = cmbHedef.Enabled = btnDegistir.Enabled = !mesgul;
            UseWaitCursor = false;
            if (mesgul)
            {
                Durum("Çeviri servisine istek gönderiliyor...", DurumTuru.Bilgi);
                lblSure.Text = "";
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
            }
            Durum("Diller yer değiştirdi.", DurumTuru.Bilgi);
        }

        private void Temizle()
        {
            _sesServisi.Durdur();
            txtKaynak.Clear();
            txtSonuc.Clear();
            dgvSozluk.Rows.Clear();
            hataSaglayici.Clear();
            lblSure.Text = "";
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
            else Durum(not ?? "Çeviri sesli okunuyor...", DurumTuru.Bilgi);
        }

        private void KarakterSayaciniGuncelle()
        {
            int uzunluk = txtKaynak.Text.Trim().Length;
            int sinir = _ceviriServisi.MaksimumKarakter;
            lblKarakter.Text = $"{uzunluk} / {sinir}";
            lblKarakter.ForeColor = uzunluk > sinir ? _tema.Hata : _tema.Metin;
        }

        // --- Geçmiş ---

        private void GecmisiListele()
        {
            var secili = lstGecmis.SelectedItem as TranslationHistoryItem;
            var liste = _gecmisServisi.Filtrele(txtAra.Text, chkFavoriler.Checked).ToList();

            lstGecmis.BeginUpdate();
            lstGecmis.DataSource = null;
            lstGecmis.DisplayMember = nameof(TranslationHistoryItem.ShortSummary);
            lstGecmis.DataSource = liste;
            if (secili != null && liste.Contains(secili)) lstGecmis.SelectedItem = secili;
            else lstGecmis.ClearSelected();
            lstGecmis.EndUpdate();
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
            Durum($"Geçmişten yüklendi: {k.FormattedDate}", DurumTuru.Bilgi);
        }

        private void FavoriDegistir()
        {
            if (SeciliKayit() is not { } k) return;
            _gecmisServisi.FavoriDegistir(k);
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
            var kayitlar = _gecmisServisi.Filtrele(txtAra.Text, chkFavoriler.Checked).ToList();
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

        // --- Durum / tema ---

        private enum DurumTuru { Bilgi, Basari, Hata }

        private void Durum(string mesaj, DurumTuru tur)
        {
            lblDurum.Text = mesaj;
            lblDurum.ForeColor = tur switch
            {
                DurumTuru.Hata => _tema.Hata,
                DurumTuru.Basari => _tema.Basari,
                _ => _tema.Metin
            };
        }

        private void TemaUygula()
        {
            SuspendLayout();
            _tema.Uygula(this);
            KarakterSayaciniGuncelle();
            lblDurum.ForeColor = _tema.Metin;
            ResumeLayout();
        }

        private void GuvenliCalistir(Action eylem)
        {
            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke(eylem);
            else eylem();
        }
    }
}
