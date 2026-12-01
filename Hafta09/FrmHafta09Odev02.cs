using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 2: Arka Plan Çıkarma ile Gölgeli Kağıttan Yazı Okuma (W9 Slayt 30–34).
/// Orijinal + Gölgeli Boş Kağıt → Mutlak Fark |R1 - R2| → Negatif (255 - Fark) → TrackBar (varsayılan 170) ile Net Yazı.
/// </summary>
public sealed class FrmHafta09Odev02 : Form
{
    private FastBitmap? _docImage;
    private FastBitmap? _bgShadowImage;
    private FastBitmap? _thresholdedText;

    private readonly PictureBox _pbDoc = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBg = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDirectFail = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAbsDiff = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbNegative = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbFinalText = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThreshold;
    private readonly Label _lblFinalTitle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev02()
    {
        Text = "Hafta 9 - Ödev 2: Arka Plan Çıkarma ile Gölgeli Kağıttan Yazı Okuma";
        MinimumSize = new Size(1180, 740);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadDoc = ModernTheme.CreateButton("1. Gölgeli Yazılı Kağıt", ModernButtonVariant.Primary);
        var btnLoadBg = ModernTheme.CreateButton("2. Gölgeli Boş Kağıt (Zemin)", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Gölgeli Sayfa Üret", ModernButtonVariant.Secondary);
        var btnRun = ModernTheme.CreateButton("Yazıyı Temizle", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Net Yazıyı Kaydet", ModernButtonVariant.Secondary);

        _tbThreshold = new TrackBar { Minimum = 0, Maximum = 255, Value = 170, TickFrequency = 25, Width = 170, Margin = new Padding(0, 2, 4, 0) };
        _lblThreshold = new Label { Text = "Eşik: 170", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadDoc, btnLoadBg, btnSample,
            ModernTheme.CreateFieldLabel("Negatif Eşik (Slayt 32):"), _tbThreshold, _lblThreshold,
            btnRun, btnSave
        });

        // 2×3 Aşamalı Akış Izgarası (W9 Slayt 30–33)
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Gölgeli Yazılı Kağıt", _pbDoc), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Gölgeli Boş Kağıt (Arka Plan)", _pbBg), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Karşılaştırma: Direkt Eşikleme (100 — Başarısız)", _pbDirectFail), 2, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Mutlak Fark |Resim1 - Resim2|", _pbAbsDiff), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. Negatif Görüntü (255 - Fark)", _pbNegative), 1, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("5. Eşiklenmiş Net Yazı (Eşik=170)", _pbFinalText, out _lblFinalTitle), 2, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Aynı açıdan çekilmiş gölgeli yazılı kağıt ve boş kağıt yükleyin ya da 'Örnek Gölgeli Sayfa Üret' ile adımları izleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 2 — Arka Plan Çıkarma ile Gölgeli Kağıttan Yazı Okuma"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoadDoc.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _docImage = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbDoc, _docImage.ToBitmap());
            if (_bgShadowImage is not null) ProcessDocument();
        };
        btnLoadBg.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _bgShadowImage = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbBg, _bgShadowImage.ToBitmap());
            if (_docImage is not null) ProcessDocument();
        };
        btnSample.Click += (_, _) => GenerateShadowedPageSample();
        btnRun.Click += (_, _) => ProcessDocument();
        btnSave.Click += (_, _) =>
        {
            if (_thresholdedText is null) return;
            using Bitmap bmp = _thresholdedText.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev2_net_yazi.png", this);
        };
        _tbThreshold.Scroll += (_, _) =>
        {
            _lblThreshold.Text = $"Eşik: {_tbThreshold.Value}";
            if (_docImage is not null && _bgShadowImage is not null) ProcessDocument();
        };

        FormClosed += (_, _) =>
        {
            _pbDoc.Image?.Dispose();
            _pbBg.Image?.Dispose();
            _pbDirectFail.Image?.Dispose();
            _pbAbsDiff.Image?.Dispose();
            _pbNegative.Image?.Dispose();
            _pbFinalText.Image?.Dispose();
        };
    }

    private void GenerateShadowedPageSample()
    {
        const int w = 440, h = 300;
        // Önce gölgeli boş kağıt oluştur (soldan koyu gölge → sağa aydınlık)
        var bgFb = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double t = (x * 0.80 + y * 0.20) / w;
                byte lum = (byte)ImageHelper.Clamp((int)Math.Round(42 + 205 * Math.Pow(Math.Clamp(t, 0, 1), 0.85)));
                bgFb.SetPixel(x, y, lum, lum, lum);
            }
        }

        // Yazı maskesi oluştur (kağıt mürekkebi reflektansı * aydınlatma)
        using var textMaskBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(textMaskBmp))
        {
            g.Clear(Color.White);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var titleFont = new Font("Georgia", 16F, FontStyle.Bold);
            using var bodyFont = new Font("Georgia", 11F, FontStyle.Regular);
            g.DrawString("GÖRÜNTÜ İŞLEME DERSİ", titleFont, Brushes.Black, 36, 30);
            string[] lines =
            [
                "Arka plan çıkarma yöntemi homojen olmayan",
                "aydınlatma ve yan gölge altında çekilmiş",
                "belgelerdeki yazıları ayırmak için kullanılır.",
                "",
                "Adım 1: |Yazılı Kağıt - Boş Kağıt|",
                "Adım 2: Negatif = 255 - Mutlak Fark",
                "Adım 3: Sürgü (Eşik = 170) ile Netleştirme",
                "Çanakkale Onsekiz Mart Üniversitesi - 2026"
            ];
            for (int i = 0; i < lines.Length; i++)
                g.DrawString(lines[i], bodyFont, Brushes.Black, 36, 74 + i * 24);
        }

        FastBitmap maskFb = FastBitmap.FromBitmap(textMaskBmp);
        var docFb = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bgFb.GetPixel(x, y, out byte illum, out _, out _);
                maskFb.GetPixel(x, y, out byte ink, out _, out _);
                // Fiziksel aydınlatma modeli: I = Aydınlatma * Reflektans (yazı mürekkebi %22 reflektans)
                double refl = 0.22 + 0.78 * (ink / 255.0);
                byte val = (byte)ImageHelper.Clamp((int)Math.Round(illum * refl));
                docFb.SetPixel(x, y, val, val, val);
            }
        }

        _docImage = docFb;
        _bgShadowImage = bgFb;
        ImageHelper.SetPictureBoxImage(_pbDoc, _docImage.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbBg, _bgShadowImage.ToBitmap());
        ProcessDocument();
    }

    private void ProcessDocument()
    {
        if (_docImage is null || _bgShadowImage is null)
        {
            MessageBox.Show("Lütfen hem gölgeli yazılı kağıdı hem de boş gölgeli arka plan kağıdını yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _docImage.Width;
        int h = _docImage.Height;
        FastBitmap bgAligned = MorphologyHelper.ResizeBilinear(_bgShadowImage, w, h);
        int thresh = _tbThreshold.Value;

        FastBitmap directFail = MorphologyHelper.Binarize(_docImage, 100);
        var absDiff = new FastBitmap(w, h);
        var negative = new FastBitmap(w, h);
        var finalBin = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _docImage.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                bgAligned.GetPixel(x, y, out byte r2, out byte g2, out byte b2);

                int dr = Math.Abs(r1 - r2);
                int dg = Math.Abs(g1 - g2);
                int db = Math.Abs(b1 - b2);
                absDiff.SetPixel(x, y, (byte)dr, (byte)dg, (byte)db);

                byte nr = (byte)(255 - dr);
                byte ng = (byte)(255 - dg);
                byte nb = (byte)(255 - db);
                negative.SetPixel(x, y, nr, ng, nb);

                int negGray = (nr + ng + nb) / 3;
                byte bw = negGray > thresh ? (byte)255 : (byte)0;
                finalBin.SetPixel(x, y, bw, bw, bw);
            }
        }

        _thresholdedText = finalBin;
        ImageHelper.SetPictureBoxImage(_pbDirectFail, directFail.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAbsDiff, absDiff.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbNegative, negative.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbFinalText, finalBin.ToBitmap());

        _lblFinalTitle.Text = $"5. Eşiklenmiş Net Yazı (Eşik = {thresh})";
        _lblStatus.Text = $"Arka plan çıkarma tamamlandı: Direkt eşiklemede gölge siyah blok oluştururken, Fark → Negatif → Eşik ({thresh}) yazıları temiz şekilde ayırdı.";
    }
}
