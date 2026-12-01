using System.Diagnostics;
using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 6: List&lt;int[,]&gt; Yapısıyla Yeniden Düzenlenmiş Sınır Bulma (W7 Slayt 41–48).
/// Değişken ve metot isimleri tamamen anlamlı Türkçe isimlere dönüştürülmüş temiz List&lt;int[,]&gt; yöntemi
/// ile Slayt 46–48'deki Eski 2 Boyutlu Dizi (int[8,9]) yöntemini aynı arayüzde kıyaslar.
/// </summary>
public sealed class FrmHafta07Odev06 : Form
{
    private FastBitmap? _orijinalGoruntu;
    private FastBitmap? _sonucGoruntu;
    private bool _sonCalisanEskiYontem;

    private readonly PictureBox _pbOrijinal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSonuc = ModernTheme.CreateImageBox();
    private readonly Label _lblSonucBaslik;

    // Sol sütun (Slayt 41 düzeni): Sınır Bul (List<int[,]>) + kendi TrackBar'ı + Şablon Seçici
    private readonly ComboBox _cmbSablonTuru;
    private readonly TrackBar _tbYeniEsik;
    private readonly Label _lblYeniEsikDegeri;

    // Sağ sütun (Slayt 41 düzeni): Eski Yöntem (2B Dizi) + kendi TrackBar'ı
    private readonly TrackBar _tbEskiEsik;
    private readonly Label _lblEskiEsikDegeri;

    private readonly Label _lblDurum;

    public FrmHafta07Odev06()
    {
        Text = "Hafta 7 - Ödev 6: List<int[,]> ile Yeniden Düzenlenmiş Sınır Bulma";
        MinimumSize = new Size(1120, 700);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14),
            BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Görüntü Alanı: Sol Orijinal, Sağ Siyah Zemin + Sarı Sınırlar (Slayt 41)
        var goruntuGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        goruntuGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        goruntuGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        goruntuGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        goruntuGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Resim", _pbOrijinal), 0, 0);
        goruntuGrid.Controls.Add(ModernTheme.CreateImageCard("Sınır Bulma Çıktısı (Siyah Zemin · Sarı Kenarlar)", _pbSonuc, out _lblSonucBaslik), 1, 0);

        // 2. Alt 3 Sütunlu Kontrol Paneli (Slayt 41 Düzeni: Sol Yeni List<int[,]>, Orta Resim Seç, Sağ Eski 2B Dizi)
        var altPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37F));
        altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
        altPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37F));

        // --- Sol Sütun: Sınır Bul (List<int[,]>) ---
        var solStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        var solUstFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };
        var btnSinirBulYeni = ModernTheme.CreateButton("Sınır Bul (List<int[,]>)", ModernButtonVariant.Accent);
        _cmbSablonTuru = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 108,
            Margin = new Padding(4, 6, 4, 2)
        };
        _cmbSablonTuru.Items.AddRange(["Kirsch", "Robinson", "Compass", "Sobel"]);
        _cmbSablonTuru.SelectedIndex = 0;
        solUstFlow.Controls.Add(btnSinirBulYeni);
        solUstFlow.Controls.Add(ModernTheme.CreateFieldLabel("Şablon:"));
        solUstFlow.Controls.Add(_cmbSablonTuru);

        _tbYeniEsik = new TrackBar
        {
            Minimum = 5, Maximum = 250, Value = 50, TickFrequency = 25,
            Dock = DockStyle.Fill, Margin = new Padding(4, 4, 4, 0)
        };
        _lblYeniEsikDegeri = new Label
        {
            Text = "List<int[,]> Eşik Değeri: 50",
            AutoSize = true,
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(6, 0, 4, 2)
        };
        solStack.Controls.Add(solUstFlow, 0, 0);
        solStack.Controls.Add(_tbYeniEsik, 0, 1);
        solStack.Controls.Add(_lblYeniEsikDegeri, 0, 2);

        // --- Orta Sütun: Resim Seç, Örnek Üret, Kaydet ---
        var ortaFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12, 4, 12, 4),
            BackColor = Color.Transparent
        };
        var btnResimSec = ModernTheme.CreateButton("Resim Seç", ModernButtonVariant.Primary, width: 175, height: 36);
        var btnOrnekResim = ModernTheme.CreateButton("Örnek Test Resmi Üret", ModernButtonVariant.Secondary, width: 175, height: 32);
        var btnKaydet = ModernTheme.CreateButton("Sonucu Kaydet", ModernButtonVariant.Secondary, width: 175, height: 32);
        ortaFlow.Controls.AddRange(new Control[] { btnResimSec, btnOrnekResim, btnKaydet });

        // --- Sağ Sütun: Eski Yöntem (2B Dizi — int[8,9]) ---
        var sagStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        var sagUstFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };
        var btnEskiYontem = ModernTheme.CreateButton("Eski Yöntem (2B Dizi)", ModernButtonVariant.Primary);
        var lblEskiBilgi = ModernTheme.CreateFieldLabel("int[8, 9] · Kirsch 8 Yön");
        sagUstFlow.Controls.Add(btnEskiYontem);
        sagUstFlow.Controls.Add(lblEskiBilgi);

        _tbEskiEsik = new TrackBar
        {
            Minimum = 5, Maximum = 250, Value = 50, TickFrequency = 25,
            Dock = DockStyle.Fill, Margin = new Padding(4, 4, 4, 0)
        };
        _lblEskiEsikDegeri = new Label
        {
            Text = "Eski Yöntem Eşik Değeri: 50",
            AutoSize = true,
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(6, 0, 4, 2)
        };
        sagStack.Controls.Add(sagUstFlow, 0, 0);
        sagStack.Controls.Add(_tbEskiEsik, 0, 1);
        sagStack.Controls.Add(_lblEskiEsikDegeri, 0, 2);

        altPanel.Controls.Add(ModernTheme.CreateToolbarCard(solStack, "Yeni Temiz Yapı — List<int[,]>"), 0, 0);
        altPanel.Controls.Add(ModernTheme.CreateToolbarCard(ortaFlow, "Görüntü İşlemleri"), 1, 0);
        altPanel.Controls.Add(ModernTheme.CreateToolbarCard(sagStack, "Eski Yapı — 2 Boyutlu int[8, 9] Dizi"), 2, 0);

        _lblDurum = ModernTheme.CreateStatusLabel("Resim seçin ve sol taraftan 'Sınır Bul (List<int[,]>)' ya da sağ taraftan 'Eski Yöntem (2B Dizi)' algoritmasını çalıştırın.");

        root.Controls.Add(goruntuGrid, 0, 0);
        root.Controls.Add(altPanel, 0, 1);
        root.Controls.Add(_lblDurum, 0, 2);
        Controls.Add(root);

        // Olay bağlantıları
        btnResimSec.Click += (_, _) => ResimSec();
        btnOrnekResim.Click += (_, _) => OrnekResimUret();
        btnKaydet.Click += (_, _) => SonucuKaydet();
        btnSinirBulYeni.Click += (_, _) => CalistirYeniYontem();
        btnEskiYontem.Click += (_, _) => CalistirEskiYontem();

        _cmbSablonTuru.SelectedIndexChanged += (_, _) =>
        {
            if (_orijinalGoruntu is not null && !_sonCalisanEskiYontem) CalistirYeniYontem();
        };
        _tbYeniEsik.Scroll += (_, _) => _lblYeniEsikDegeri.Text = $"List<int[,]> Eşik Değeri: {_tbYeniEsik.Value}";
        _tbYeniEsik.MouseUp += (_, _) =>
        {
            if (_orijinalGoruntu is not null) CalistirYeniYontem();
        };
        _tbEskiEsik.Scroll += (_, _) => _lblEskiEsikDegeri.Text = $"Eski Yöntem Eşik Değeri: {_tbEskiEsik.Value}";
        _tbEskiEsik.MouseUp += (_, _) =>
        {
            if (_orijinalGoruntu is not null) CalistirEskiYontem();
        };

        FormClosed += (_, _) =>
        {
            _pbOrijinal.Image?.Dispose();
            _pbSonuc.Image?.Dispose();
        };
    }

    private void ResimSec()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;

        _orijinalGoruntu = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOrijinal, _orijinalGoruntu.ToBitmap());
        _lblDurum.Text = $"Resim yüklendi ({_orijinalGoruntu.Width}×{_orijinalGoruntu.Height}).";
        CalistirYeniYontem();
    }

    private void OrnekResimUret()
    {
        const int genislik = 460, yukseklik = 320;
        using var bmp = new Bitmap(genislik, yukseklik);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var arkaplan = new LinearGradientBrush(new Rectangle(0, 0, genislik, yukseklik), Color.FromArgb(228, 236, 246), Color.FromArgb(200, 214, 232), 90F);
            g.FillRectangle(arkaplan, 0, 0, genislik, yukseklik);

            // Farklı parlaklık ve açılarda nesneler
            g.FillRectangle(new SolidBrush(Color.FromArgb(62, 82, 114)), 40, 60, 120, 200);
            g.FillPolygon(new SolidBrush(Color.FromArgb(165, 68, 58)), new[] { new Point(30, 60), new Point(100, 18), new Point(170, 60) });
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 2; c++)
                    g.FillRectangle(new SolidBrush(Color.FromArgb(236, 242, 250)), 58 + c * 46, 82 + r * 54, 30, 34);

            g.FillEllipse(new SolidBrush(Color.FromArgb(52, 128, 96)), 215, 70, 115, 115);
            g.FillPolygon(new SolidBrush(Color.FromArgb(196, 132, 46)), new[] { new Point(345, 250), new Point(405, 90), new Point(440, 250) });
            g.DrawLine(new Pen(Color.FromArgb(30, 41, 59), 4), 200, 235, 360, 195);
        }

        _orijinalGoruntu = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOrijinal, _orijinalGoruntu.ToBitmap());
        CalistirYeniYontem();
    }

    private void CalistirYeniYontem()
    {
        if (_orijinalGoruntu is null)
        {
            MessageBox.Show("Lütfen önce 'Resim Seç' ile bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            _sonCalisanEskiYontem = false;
            CompassMatrixType sablonTuru = _cmbSablonTuru.SelectedIndex switch
            {
                1 => CompassMatrixType.Robinson,
                2 => CompassMatrixType.Compass,
                3 => CompassMatrixType.Sobel8,
                _ => CompassMatrixType.Kirsch
            };
            int esikDegeri = _tbYeniEsik.Value;

            var kronometre = Stopwatch.StartNew();
            _sonucGoruntu = SinirBulListYontemi(_orijinalGoruntu, sablonTuru, esikDegeri, out int kenarPikselSayisi);
            kronometre.Stop();

            ImageHelper.SetPictureBoxImage(_pbSonuc, _sonucGoruntu.ToBitmap());
            _lblSonucBaslik.Text = $"Yeni Yöntem: List<int[,]> ({sablonTuru}) · Eşik={esikDegeri} · {kronometre.ElapsedMilliseconds} ms";
            _lblDurum.Text = $"List<int[,]> ({sablonTuru}) tamamlandı: {kenarPikselSayisi:N0} sarı kenar pikseli bulundu ({kronometre.ElapsedMilliseconds} ms).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void CalistirEskiYontem()
    {
        if (_orijinalGoruntu is null)
        {
            MessageBox.Show("Lütfen önce 'Resim Seç' ile bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            _sonCalisanEskiYontem = true;
            int esikDegeri = _tbEskiEsik.Value;

            var kronometre = Stopwatch.StartNew();
            _sonucGoruntu = SinirBulEskiIkiBoyutluDizi(_orijinalGoruntu, esikDegeri, out int kenarPikselSayisi);
            kronometre.Stop();

            ImageHelper.SetPictureBoxImage(_pbSonuc, _sonucGoruntu.ToBitmap());
            _lblSonucBaslik.Text = $"Eski Yöntem: 2B Dizi int[8, 9] (Kirsch) · Eşik={esikDegeri} · {kronometre.ElapsedMilliseconds} ms";
            _lblDurum.Text = $"Eski 2B Dizi (int[8,9]) tamamlandı: {kenarPikselSayisi:N0} sarı kenar pikseli bulundu ({kronometre.ElapsedMilliseconds} ms).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    /// <summary>
    /// Slayt 42–45'teki dağınık değişken isimlerinin (cr, cl, cu, cd, cld, clu, crd, cru, getD, getMaxD)
    /// tamamen anlamlı Türkçe isimler ve List&lt;int[,]&gt; şablon listesiyle yeniden düzenlenmiş hali.
    /// </summary>
    private static FastBitmap SinirBulListYontemi(
        FastBitmap kaynakGoruntu,
        CompassMatrixType sablonTuru,
        int esikDegeri,
        out int kenarPikselSayisi)
    {
        List<int[,]> sablonMatrisleri = FilterHelper.GetCompassTemplates(sablonTuru);
        byte[,] griMatris = FilterHelper.ToGrayMatrix(kaynakGoruntu);
        int genislik = kaynakGoruntu.Width;
        int yukseklik = kaynakGoruntu.Height;

        // Kirsch katsayıları (+5/-3) daha büyük yanıt ürettiği için 3'e bölünerek ortak eşik skalasına çekilir
        double olcekBolen = sablonTuru == CompassMatrixType.Kirsch ? 3.0 : 1.0;

        var cikisGoruntu = new FastBitmap(genislik, yukseklik);
        kenarPikselSayisi = 0;

        for (int y = 1; y < yukseklik - 1; y++)
        {
            for (int x = 1; x < genislik - 1; x++)
            {
                int solUstPiksel = griMatris[y - 1, x - 1];
                int ustPiksel = griMatris[y - 1, x];
                int sagUstPiksel = griMatris[y - 1, x + 1];
                int solPiksel = griMatris[y, x - 1];
                int merkezPiksel = griMatris[y, x];
                int sagPiksel = griMatris[y, x + 1];
                int solAltPiksel = griMatris[y + 1, x - 1];
                int altPiksel = griMatris[y + 1, x];
                int sagAltPiksel = griMatris[y + 1, x + 1];

                int enYuksekKenarGucu = MaksimumKenarGucuHesapla(
                    sablonMatrisleri,
                    solUstPiksel, ustPiksel, sagUstPiksel,
                    solPiksel, merkezPiksel, sagPiksel,
                    solAltPiksel, altPiksel, sagAltPiksel);

                double normalizeKenarGucu = enYuksekKenarGucu / olcekBolen;
                if (normalizeKenarGucu >= esikDegeri)
                {
                    cikisGoruntu.SetPixel(x, y, 255, 255, 0); // Sarı kenar çizgisi
                    kenarPikselSayisi++;
                }
                else
                {
                    cikisGoruntu.SetPixel(x, y, 0, 0, 0); // Siyah zemin
                }
            }
        }

        return cikisGoruntu;
    }

    private static int MaksimumKenarGucuHesapla(
        List<int[,]> sablonMatrisleri,
        int solUstPiksel, int ustPiksel, int sagUstPiksel,
        int solPiksel, int merkezPiksel, int sagPiksel,
        int solAltPiksel, int altPiksel, int sagAltPiksel)
    {
        int enBuyukDeger = int.MinValue;

        for (int i = 0; i < sablonMatrisleri.Count; i++)
        {
            int kenarDegeri = KenarDegeriHesapla(
                sablonMatrisleri[i],
                solUstPiksel, ustPiksel, sagUstPiksel,
                solPiksel, merkezPiksel, sagPiksel,
                solAltPiksel, altPiksel, sagAltPiksel);

            if (kenarDegeri > enBuyukDeger)
            {
                enBuyukDeger = kenarDegeri;
            }
        }

        return Math.Max(0, enBuyukDeger);
    }

    private static int KenarDegeriHesapla(
        int[,] sablon,
        int solUstPiksel, int ustPiksel, int sagUstPiksel,
        int solPiksel, int merkezPiksel, int sagPiksel,
        int solAltPiksel, int altPiksel, int sagAltPiksel)
    {
        int toplam =
            sablon[0, 0] * solUstPiksel + sablon[0, 1] * ustPiksel + sablon[0, 2] * sagUstPiksel +
            sablon[1, 0] * solPiksel + sablon[1, 1] * merkezPiksel + sablon[1, 2] * sagPiksel +
            sablon[2, 0] * solAltPiksel + sablon[2, 1] * altPiksel + sablon[2, 2] * sagAltPiksel;

        return Math.Abs(toplam);
    }

    /// <summary>
    /// Slayt 46–48'deki eski 2 boyutlu dizi (int[8, 9]) yaklaşımı:
    /// 8 adet Kirsch şablonunu tek bir 2 boyutlu dizide saklayıp satır bazında çarpar.
    /// </summary>
    private static FastBitmap SinirBulEskiIkiBoyutluDizi(
        FastBitmap kaynakGoruntu,
        int esikDegeri,
        out int kenarPikselSayisi)
    {
        int[,] eskiSablonMatrisi =
        {
            {  5,  5,  5, -3,  0, -3, -3, -3, -3 },
            { -3,  5,  5, -3,  0,  5, -3, -3, -3 },
            { -3, -3,  5, -3,  0,  5, -3, -3,  5 },
            { -3, -3, -3, -3,  0,  5, -3,  5,  5 },
            { -3, -3, -3, -3,  0, -3,  5,  5,  5 },
            { -3, -3, -3,  5,  0, -3,  5,  5, -3 },
            {  5, -3, -3,  5,  0, -3,  5, -3, -3 },
            {  5,  5, -3,  5,  0, -3, -3, -3, -3 }
        };

        byte[,] griMatris = FilterHelper.ToGrayMatrix(kaynakGoruntu);
        int genislik = kaynakGoruntu.Width;
        int yukseklik = kaynakGoruntu.Height;

        var cikisGoruntu = new FastBitmap(genislik, yukseklik);
        int[] komsuPikseller = new int[9];
        kenarPikselSayisi = 0;

        for (int y = 1; y < yukseklik - 1; y++)
        {
            for (int x = 1; x < genislik - 1; x++)
            {
                komsuPikseller[0] = griMatris[y - 1, x - 1];
                komsuPikseller[1] = griMatris[y - 1, x];
                komsuPikseller[2] = griMatris[y - 1, x + 1];
                komsuPikseller[3] = griMatris[y, x - 1];
                komsuPikseller[4] = griMatris[y, x];
                komsuPikseller[5] = griMatris[y, x + 1];
                komsuPikseller[6] = griMatris[y + 1, x - 1];
                komsuPikseller[7] = griMatris[y + 1, x];
                komsuPikseller[8] = griMatris[y + 1, x + 1];

                int enBuyukYanit = 0;
                for (int yon = 0; yon < 8; yon++)
                {
                    int toplam = 0;
                    for (int k = 0; k < 9; k++)
                    {
                        toplam += eskiSablonMatrisi[yon, k] * komsuPikseller[k];
                    }

                    int mutlakYanit = Math.Abs(toplam);
                    if (mutlakYanit > enBuyukYanit)
                    {
                        enBuyukYanit = mutlakYanit;
                    }
                }

                if ((enBuyukYanit / 3.0) >= esikDegeri)
                {
                    cikisGoruntu.SetPixel(x, y, 255, 255, 0); // Sarı sınır
                    kenarPikselSayisi++;
                }
                else
                {
                    cikisGoruntu.SetPixel(x, y, 0, 0, 0); // Siyah zemin
                }
            }
        }

        return cikisGoruntu;
    }

    private void SonucuKaydet()
    {
        if (_sonucGoruntu is null)
        {
            MessageBox.Show("Kaydedilecek sınır çıktısı henüz oluşturulmadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using Bitmap bmp = _sonucGoruntu.ToBitmap();
        ImageHelper.SaveImageDialog(bmp, "hafta7_odev6_sinir_bulma.png");
    }
}
