using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 9: Gelişmiş Gölgeli Yazı İyileştirme (W9 Slayt 64–65).
/// (1) Klasik Çıkarma + Global Eşikleme, (2) Oransal Aydınlatma Düzeltme (Division Normalization),
/// (3) İntegral Görüntü Tabanlı Lokal Adaptif Eşikleme (Lokal Ortalama - C / Sauvola) karşılaştırması.
/// </summary>
public sealed class FrmHafta09Odev09 : Form
{
    private FastBitmap? _docSrc;
    private FastBitmap? _bgSrc;
    private FastBitmap? _divisionOut;
    private FastBitmap? _adaptiveOut;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbClassic = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDivision = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAdaptive = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbGlobalThresh;
    private readonly Label _lblGlobalThresh;
    private readonly NumericUpDown _nudWindowSize;
    private readonly TrackBar _tbAdaptiveC;
    private readonly Label _lblAdaptiveC;
    private readonly CheckBox _chkSauvola;
    private readonly Label _lblDivTitle;
    private readonly Label _lblAdaptTitle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev09()
    {
        Text = "Hafta 9 - Ödev 9: Gelişmiş Gölgeli Yazı İyileştirme (Division & Lokal Adaptif)";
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
        var btnLoadDoc = ModernTheme.CreateButton("1. Gölgeli Yazı Yükle", ModernButtonVariant.Primary);
        var btnLoadBg = ModernTheme.CreateButton("2. Zemin Yükle (Opsiyonel)", ModernButtonVariant.Secondary);
        var btnClearBg = ModernTheme.CreateButton("Zemini Oto Tahmin Et", ModernButtonVariant.Secondary);
        var btnSample = ModernTheme.CreateButton("Örnek Zorlu Gölgeli Sayfa", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("3 Yöntemi Karşılaştır", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Adaptif Çıktıyı Kaydet", ModernButtonVariant.Secondary);

        _tbGlobalThresh = new TrackBar { Minimum = 100, Maximum = 245, Value = 195, TickFrequency = 15, Width = 115, Margin = new Padding(0, 2, 4, 0) };
        _lblGlobalThresh = new Label { Text = "Klasik Eşik: 195", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };

        _nudWindowSize = new NumericUpDown { Minimum = 15, Maximum = 51, Increment = 2, Value = 25, Width = 52, Margin = new Padding(0, 6, 8, 2) };
        _tbAdaptiveC = new TrackBar { Minimum = 2, Maximum = 35, Value = 10, TickFrequency = 5, Width = 115, Margin = new Padding(0, 2, 4, 0) };
        _lblAdaptiveC = new Label { Text = "C: 10", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 8, 2) };
        _chkSauvola = new CheckBox { Text = "Sauvola Modu", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadDoc, btnLoadBg, btnClearBg, btnSample,
            _tbGlobalThresh, _lblGlobalThresh,
            ModernTheme.CreateFieldLabel("Pencere:"), _nudWindowSize,
            ModernTheme.CreateFieldLabel("Sabit C:"), _tbAdaptiveC, _lblAdaptiveC,
            _chkSauvola, btnApply, btnSave
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Yoğun Gölgeli Yazı", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("1. Klasik Çıkarma + Global Eşik (Slayt 65 Sorunu)", _pbClassic), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Oransal Aydınlatma Düzeltme (255 · Yazı / Zemin)", _pbDivision, out _lblDivTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Lokal Adaptif Eşikleme (Ortalama - C / Sauvola)", _pbAdaptive, out _lblAdaptTitle), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Zemin resmi verilmezse büyük pencere lokal zemin tahmini otomatik hesaplanır. 'Örnek Zorlu Gölgeli Sayfa' ile 3 yöntemi kıyaslayın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 9 — Koyu & Açık Bölge Dengeli Gölgeli Yazı İyileştirme"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoadDoc.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _docSrc = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbOriginal, _docSrc.ToBitmap());
            RunAllThree();
        };
        btnLoadBg.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _bgSrc = FastBitmap.FromBitmap(bmp);
            if (_docSrc is not null) RunAllThree();
        };
        btnClearBg.Click += (_, _) =>
        {
            _bgSrc = null;
            if (_docSrc is not null) RunAllThree();
        };
        btnSample.Click += (_, _) => GenerateHardShadowSample();
        btnApply.Click += (_, _) => RunAllThree();
        btnSave.Click += (_, _) =>
        {
            if (_adaptiveOut is null) return;
            using Bitmap bmp = _adaptiveOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev9_adaptif_yazi.png", this);
        };

        _tbGlobalThresh.Scroll += (_, _) =>
        {
            _lblGlobalThresh.Text = $"Klasik Eşik: {_tbGlobalThresh.Value}";
            if (_docSrc is not null) RunAllThree();
        };
        _tbAdaptiveC.Scroll += (_, _) =>
        {
            _lblAdaptiveC.Text = $"C: {_tbAdaptiveC.Value}";
            if (_docSrc is not null) RunAllThree();
        };
        _nudWindowSize.ValueChanged += (_, _) => { if (_docSrc is not null) RunAllThree(); };
        _chkSauvola.CheckedChanged += (_, _) => { if (_docSrc is not null) RunAllThree(); };

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbClassic.Image?.Dispose();
            _pbDivision.Image?.Dispose();
            _pbAdaptive.Image?.Dispose();
        };
    }

    private void GenerateHardShadowSample()
    {
        const int w = 460, h = 300;
        var bgFb = new FastBitmap(w, h);
        // Solda çok karanlık (26), sağda parlak (246) sert telefon ışığı gölgesi
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double t = (x * 0.85 + y * 0.15) / w;
                byte illum = (byte)ImageHelper.Clamp((int)Math.Round(24 + 224 * Math.Pow(Math.Clamp(t, 0, 1), 1.25)));
                bgFb.SetPixel(x, y, illum, illum, illum);
            }
        }

        using var textBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(textBmp))
        {
            g.Clear(Color.White);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var headFont = new Font("Georgia", 15F, FontStyle.Bold);
            using var bodyFont = new Font("Georgia", 10.5F, FontStyle.Regular);
            g.DrawString("SONNET FOR LENA — GÖLGE TESTİ", headFont, Brushes.Black, 24, 24);
            string[] lines =
            [
                "Koyu bölgede (sol taraf) aydınlatma çok düşük olduğu",
                "için klasik çıkarma yönteminde harf kontrastı kaybolur.",
                "Açık bölgede (sağ taraf) ise aynı eşik harf aralarını",
                "doldurur. Oransal bölme (255 * Yazı / Zemin) ve Lokal",
                "Adaptif eşikleme (Sauvola / Lokal Ortalama - C) tüm",
                "sayfada harfleri eşit netlikte kurtarır.",
                "0123456789 · Çanakkale Onsekiz Mart Üniversitesi",
                "Görüntü İşleme Hafta 9 — Ödev 9 Karşılaştırma Testi"
            ];
            for (int i = 0; i < lines.Length; i++)
                g.DrawString(lines[i], bodyFont, Brushes.Black, 24, 68 + i * 26);
        }

        FastBitmap textMask = FastBitmap.FromBitmap(textBmp);
        var docFb = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bgFb.GetPixel(x, y, out byte illum, out _, out _);
                textMask.GetPixel(x, y, out byte ink, out _, out _);
                double refl = 0.25 + 0.75 * (ink / 255.0);
                byte val = (byte)ImageHelper.Clamp((int)Math.Round(illum * refl));
                docFb.SetPixel(x, y, val, val, val);
            }
        }

        _docSrc = docFb;
        _bgSrc = bgFb;
        ImageHelper.SetPictureBoxImage(_pbOriginal, _docSrc.ToBitmap());
        RunAllThree();
    }

    private void RunAllThree()
    {
        if (_docSrc is null)
        {
            MessageBox.Show("Lütfen önce gölgeli yazı görüntüsü yükleyin veya örnek sayfa üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _docSrc.Width, h = _docSrc.Height;
        byte[,] docGray = FilterHelper.ToGrayMatrix(_docSrc);

        // Zemin resmi varsa hizala; yoksa büyük pencere (41×41) üst-yüzdelik/ortalama zemin tahmini üret
        byte[,] bgGray;
        string bgMode;
        if (_bgSrc is not null)
        {
            bgGray = FilterHelper.ToGrayMatrix(MorphologyHelper.ResizeBilinear(_bgSrc, w, h));
            bgMode = "Yüklü Zemin";
        }
        else
        {
            bgGray = EstimateBackgroundIllumination(docGray, w, h, radius: 20);
            bgMode = "Oto Tahmini Zemin";
        }

        int globalT = _tbGlobalThresh.Value;
        var classicOut = new FastBitmap(w, h);
        var divGrayFb = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int doc = docGray[y, x];
                int bg = bgGray[y, x];

                // 1) Klasik Çıkarma + Global Eşik (Slayt 65)
                int neg = 255 - Math.Abs(doc - bg);
                byte cb = neg > globalT ? (byte)255 : (byte)0;
                classicOut.SetPixel(x, y, cb, cb, cb);

                // 2) Oransal Aydınlatma Düzeltme (Division Normalization): Clamp(255 * Yazi / Max(Zemin, 1))
                byte divVal = (byte)ImageHelper.Clamp((int)Math.Round(255.0 * doc / Math.Max(bg, 1)));
                divGrayFb.SetPixel(x, y, divVal, divVal, divVal);
            }
        }

        int divOtsu = MorphologyHelper.ComputeOtsuThreshold(divGrayFb);
        _divisionOut = MorphologyHelper.Binarize(divGrayFb, divOtsu);

        // 3) İntegral Görüntü tabanlı O(1) Lokal Adaptif Eşikleme (Lokal Ortalama - C veya Sauvola)
        int win = FilterHelper.EnsureOddSize((int)_nudWindowSize.Value);
        int rad = win / 2;
        int cConst = _tbAdaptiveC.Value;
        bool useSauvola = _chkSauvola.Checked;

        var integ = new double[h + 1, w + 1];
        var integSq = new double[h + 1, w + 1];
        for (int y = 0; y < h; y++)
        {
            double rowSum = 0, rowSq = 0;
            for (int x = 0; x < w; x++)
            {
                double v = docGray[y, x];
                rowSum += v;
                rowSq += v * v;
                integ[y + 1, x + 1] = integ[y, x + 1] + rowSum;
                integSq[y + 1, x + 1] = integSq[y, x + 1] + rowSq;
            }
        }

        var adaptOut = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            int y1 = Math.Max(0, y - rad);
            int y2 = Math.Min(h - 1, y + rad);
            for (int x = 0; x < w; x++)
            {
                int x1 = Math.Max(0, x - rad);
                int x2 = Math.Min(w - 1, x + rad);
                int area = (x2 - x1 + 1) * (y2 - y1 + 1);

                double sum = integ[y2 + 1, x2 + 1] - integ[y1, x2 + 1] - integ[y2 + 1, x1] + integ[y1, x1];
                double mean = sum / area;

                double localThresh;
                if (useSauvola)
                {
                    double sumSq = integSq[y2 + 1, x2 + 1] - integSq[y1, x2 + 1] - integSq[y2 + 1, x1] + integSq[y1, x1];
                    double variance = Math.Max(0.0, (sumSq / area) - mean * mean);
                    double std = Math.Sqrt(variance);
                    double k = Math.Clamp(cConst / 40.0, 0.05, 0.5);
                    localThresh = mean * (1.0 + k * ((std / 128.0) - 1.0));
                }
                else
                {
                    localThresh = mean - cConst;
                }

                byte bw = docGray[y, x] > localThresh ? (byte)255 : (byte)0;
                adaptOut.SetPixel(x, y, bw, bw, bw);
            }
        }

        _adaptiveOut = adaptOut;
        ImageHelper.SetPictureBoxImage(_pbClassic, classicOut.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbDivision, _divisionOut.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAdaptive, adaptOut.ToBitmap());

        _lblDivTitle.Text = $"2. Oransal Bölme ({bgMode}) + Otsu={divOtsu}";
        _lblAdaptTitle.Text = $"3. Lokal Adaptif ({(useSauvola ? "Sauvola" : "Ort - C")}, {win}×{win}, C={cConst})";
        _lblStatus.Text = $"Karşılaştırma tamamlandı: Oransal Bölme ({bgMode}) ve Lokal Adaptif ({win}×{win}) hem karanlık sol gölgede hem parlak sağ bölgede harfleri dengeli korudu.";
    }

    private static byte[,] EstimateBackgroundIllumination(byte[,] gray, int w, int h, int radius)
    {
        // Zemin kağıdı mürekkepten daha parlaktır: büyük pencerede maksimum/parlak kapanım yaklaşımı + düzleştirme
        var maxPass = new byte[h, w];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                byte maxV = 0;
                int x1 = Math.Max(0, x - radius), x2 = Math.Min(w - 1, x + radius);
                for (int nx = x1; nx <= x2; nx += 2)
                    if (gray[y, nx] > maxV) maxV = gray[y, nx];
                maxPass[y, x] = maxV;
            }
        }

        var est = new byte[h, w];
        for (int y = 0; y < h; y++)
        {
            int y1 = Math.Max(0, y - radius), y2 = Math.Min(h - 1, y + radius);
            for (int x = 0; x < w; x++)
            {
                byte maxV = 0;
                for (int ny = y1; ny <= y2; ny += 2)
                    if (maxPass[ny, x] > maxV) maxV = maxPass[ny, x];
                est[y, x] = Math.Max((byte)1, maxV);
            }
        }
        return est;
    }
}
