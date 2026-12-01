using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 3 (a, b, c, d): İki Resmi Toplama — Manuel Sürgülü Ölçekleme,
/// Ortalama Parlaklıktan Otomatik Ölçekleme ve Direkt Toplama + Normalizasyon Karşılaştırması (W9 Slayt 59–60).
/// </summary>
public sealed class FrmHafta09Odev03 : Form
{
    private FastBitmap? _img1;
    private FastBitmap? _img2;
    private FastBitmap? _manualOut;
    private FastBitmap? _autoOut;
    private FastBitmap? _normOut;

    private readonly PictureBox _pbImg1 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbImg2 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbManual = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAuto = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDirectClip = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDirectNorm = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbK1;
    private readonly TrackBar _tbK2;
    private readonly Label _lblK1;
    private readonly Label _lblK2;
    private readonly Label _lblAutoInfo;
    private readonly Label _lblManualTitle;
    private readonly Label _lblAutoTitle;
    private readonly Label _lblNormTitle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev03()
    {
        Text = "Hafta 9 - Ödev 3: İki Resmi Toplama (Manuel, Otomatik ve Normalizasyon)";
        MinimumSize = new Size(1200, 750);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Butonlar ve Manuel 2 Sürgü
        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad1 = ModernTheme.CreateButton("1. Resim (Koyu)", ModernButtonVariant.Primary);
        var btnLoad2 = ModernTheme.CreateButton("2. Resim (Açık)", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Koyu + Açık Resim Üret", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Tüm Yöntemleri Hesapla", ModernButtonVariant.Accent);
        var btnSaveNorm = ModernTheme.CreateButton("Normalize Sonucu Kaydet", ModernButtonVariant.Secondary);

        _tbK1 = new TrackBar { Minimum = 0, Maximum = 300, Value = 150, TickFrequency = 25, Width = 130, Margin = new Padding(0, 2, 4, 0) };
        _lblK1 = new Label { Text = "k1: 1.50", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2) };
        _tbK2 = new TrackBar { Minimum = 0, Maximum = 300, Value = 60, TickFrequency = 25, Width = 130, Margin = new Padding(0, 2, 4, 0) };
        _lblK2 = new Label { Text = "k2: 0.60", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad1, btnLoad2, btnSample,
            ModernTheme.CreateFieldLabel("a) Manuel k1:"), _tbK1, _lblK1,
            ModernTheme.CreateFieldLabel("k2:"), _tbK2, _lblK2,
            btnApply, btnSaveNorm
        });

        // 2. Otomatik Ölçek Katsayı & Yorum Bilgi Şeridi
        _lblAutoInfo = new Label
        {
            Text = "b) Otomatik Ölçekleme: Resimler yüklendiğinde Ortalama Parlaklık (ort1, ort2) hesaplanıp dengeli k1 ve k2 katsayıları otomatik bulunur.",
            Dock = DockStyle.Fill, AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent, Padding = new Padding(4, 2, 4, 2)
        };

        // 3. 2×3 Karşılaştırma Izgarası (Üstte 2 Giriş + Manuel; Altta Otomatik + Direkt 255 Kırpma + Normalizasyon)
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Giriş 1 (Koyu Resim)", _pbImg1), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Giriş 2 (Açık Resim)", _pbImg2), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("a) Manuel Ölçekli Toplama (k1·R1 + k2·R2)", _pbManual, out _lblManualTitle), 2, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("b) Otomatik Ölçekli Toplama (Ortalama Bazlı)", _pbAuto, out _lblAutoTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("c1) Direkt Toplama (R1 + R2 — 255 Taşmalı)", _pbDirectClip), 1, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("c2) Direkt Toplama + Normalizasyon", _pbDirectNorm, out _lblNormTitle), 2, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("d) Yorum: İki resim yükleyin veya örnek sahneyi üretip Manuel, Otomatik ve Normalizasyonlu toplama kalitesini kıyaslayın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 3 — İki Resmi Toplama (Manuel, Otomatik & Normalizasyon)"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(_lblAutoInfo), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoad1.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _img1 = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbImg1, _img1.ToBitmap());
            if (_img2 is not null) ComputeAll();
        };
        btnLoad2.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _img2 = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbImg2, _img2.ToBitmap());
            if (_img1 is not null) ComputeAll();
        };
        btnSample.Click += (_, _) => GenerateSamplePair();
        btnApply.Click += (_, _) => ComputeAll();
        btnSaveNorm.Click += (_, _) =>
        {
            if (_normOut is null) return;
            using Bitmap bmp = _normOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev3_toplama_normalize.png", this);
        };

        _tbK1.Scroll += (_, _) =>
        {
            _lblK1.Text = $"k1: {_tbK1.Value / 100.0:0.00}";
            if (_img1 is not null && _img2 is not null) UpdateManualOnly();
        };
        _tbK2.Scroll += (_, _) =>
        {
            _lblK2.Text = $"k2: {_tbK2.Value / 100.0:0.00}";
            if (_img1 is not null && _img2 is not null) UpdateManualOnly();
        };

        FormClosed += (_, _) =>
        {
            _pbImg1.Image?.Dispose();
            _pbImg2.Image?.Dispose();
            _pbManual.Image?.Dispose();
            _pbAuto.Image?.Dispose();
            _pbDirectClip.Image?.Dispose();
            _pbDirectNorm.Image?.Dispose();
        };
    }

    private void GenerateSamplePair()
    {
        const int w = 420, h = 280;
        // 1. Koyu göl evi (Slayt 59 sol görseli gibi ortalama parlaklık ~45)
        using (var b1 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b1))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(14, 22, 34));
            g.FillRectangle(new SolidBrush(Color.FromArgb(12, 26, 48)), 0, 185, w, 95);
            g.FillRectangle(new SolidBrush(Color.FromArgb(82, 24, 22)), 145, 108, 130, 82);
            g.FillPolygon(new SolidBrush(Color.FromArgb(105, 32, 28)), new[] { new Point(130, 110), new Point(210, 62), new Point(290, 110) });
            g.FillRectangle(new SolidBrush(Color.FromArgb(95, 98, 105)), 168, 132, 28, 32);
            g.FillRectangle(new SolidBrush(Color.FromArgb(95, 98, 105)), 224, 132, 28, 32);
            _img1 = FastBitmap.FromBitmap(b1);
        }

        // 2. Parlak gün ışığında mimari kubbe & minare (ortalama parlaklık ~155)
        using (var b2 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b2))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(95, 165, 242), Color.FromArgb(195, 225, 252), 90F);
            g.FillRectangle(sky, 0, 0, w, h);
            g.FillPie(new SolidBrush(Color.FromArgb(196, 178, 156)), 145, 95, 195, 150, 180, 180);
            g.FillRectangle(new SolidBrush(Color.FromArgb(204, 154, 128)), 135, 168, 215, 112);
            g.FillRectangle(new SolidBrush(Color.FromArgb(220, 216, 206)), 75, 42, 24, 238);
            g.FillPolygon(new SolidBrush(Color.FromArgb(110, 120, 135)), new[] { new Point(73, 44), new Point(87, 10), new Point(101, 44) });
            g.FillEllipse(new SolidBrush(Color.FromArgb(72, 145, 86)), 10, 195, 120, 95);
            _img2 = FastBitmap.FromBitmap(b2);
        }

        ImageHelper.SetPictureBoxImage(_pbImg1, _img1.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbImg2, _img2.ToBitmap());
        ComputeAll();
    }

    private void UpdateManualOnly()
    {
        if (_img1 is null || _img2 is null) return;
        int w = _img1.Width, h = _img1.Height;
        FastBitmap img2Aligned = MorphologyHelper.ResizeBilinear(_img2, w, h);
        double k1 = _tbK1.Value / 100.0;
        double k2 = _tbK2.Value / 100.0;

        _manualOut = WeightedAdd(_img1, img2Aligned, k1, k2);
        ImageHelper.SetPictureBoxImage(_pbManual, _manualOut.ToBitmap());
        _lblManualTitle.Text = $"a) Manuel Ölçekli (k1={k1:0.00}, k2={k2:0.00})";
    }

    private void ComputeAll()
    {
        if (_img1 is null || _img2 is null)
        {
            MessageBox.Show("Lütfen iki giriş resmini de yükleyin veya örnek sahneyi üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _img1.Width, h = _img1.Height;
        FastBitmap img2Aligned = MorphologyHelper.ResizeBilinear(_img2, w, h);

        // a) Manuel
        double k1 = _tbK1.Value / 100.0;
        double k2 = _tbK2.Value / 100.0;
        _manualOut = WeightedAdd(_img1, img2Aligned, k1, k2);
        ImageHelper.SetPictureBoxImage(_pbManual, _manualOut.ToBitmap());
        _lblManualTitle.Text = $"a) Manuel Ölçekli (k1={k1:0.00}, k2={k2:0.00})";

        // b) Otomatik ortalama parlaklık bazlı ölçekleme (W9 Slayt 60b)
        double mean1 = ComputeMeanBrightness(_img1);
        double mean2 = ComputeMeanBrightness(img2Aligned);
        double autoK1 = Math.Clamp(127.5 / Math.Max(mean1, 1.0), 0.25, 3.0);
        double autoK2 = Math.Clamp(127.5 / Math.Max(mean2, 1.0), 0.25, 3.0);
        // Toplam parlaklığın aşırı taşmaması için orantılı dengeleme
        double estSum = mean1 * autoK1 + mean2 * autoK2;
        if (estSum > 230.0)
        {
            double damp = 230.0 / estSum;
            autoK1 *= damp;
            autoK2 *= damp;
        }

        _autoOut = WeightedAdd(_img1, img2Aligned, autoK1, autoK2);
        ImageHelper.SetPictureBoxImage(_pbAuto, _autoOut.ToBitmap());
        _lblAutoTitle.Text = $"b) Otomatik Ölçek (k1={autoK1:0.2f}, k2={autoK2:0.2f})";
        _lblAutoInfo.Text = $"b) Ortalama Parlaklık: Resim1={mean1:0.1}, Resim2={mean2:0.1} → Otomatik Katsayılar: k1={autoK1:0.2f}, k2={autoK2:0.2f} (her iki resim havuza eşdeğer katkı sağlar).";

        // c) Direkt Toplama (255 kırpma) + Normalizasyon
        int n = w * h;
        int[] rawR = new int[n], rawG = new int[n], rawB = new int[n];
        int minAll = int.MaxValue, maxAll = int.MinValue;
        int clippedCount = 0;

        var directClip = new FastBitmap(w, h);
        int idx = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _img1.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                img2Aligned.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                int r = r1 + r2, g = g1 + g2, b = b1 + b2;
                rawR[idx] = r; rawG[idx] = g; rawB[idx] = b; idx++;

                if (r > 255 || g > 255 || b > 255) clippedCount++;
                if (r < minAll) minAll = r; if (g < minAll) minAll = g; if (b < minAll) minAll = b;
                if (r > maxAll) maxAll = r; if (g > maxAll) maxAll = g; if (b > maxAll) maxAll = b;

                directClip.SetPixel(x, y, (byte)ImageHelper.Clamp(r), (byte)ImageHelper.Clamp(g), (byte)ImageHelper.Clamp(b));
            }
        }

        int targetMin = minAll < 0 ? 0 : Math.Min(minAll, 255);
        int targetMax = maxAll > 255 ? 255 : Math.Max(maxAll, 0);
        double normScale = maxAll > minAll ? (targetMax - targetMin) / (double)(maxAll - minAll) : 1.0;

        var directNorm = new FastBitmap(w, h);
        idx = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                byte r = (byte)ImageHelper.Clamp((int)Math.Round((rawR[idx] - minAll) * normScale + targetMin));
                byte g = (byte)ImageHelper.Clamp((int)Math.Round((rawG[idx] - minAll) * normScale + targetMin));
                byte b = (byte)ImageHelper.Clamp((int)Math.Round((rawB[idx] - minAll) * normScale + targetMin));
                idx++;
                directNorm.SetPixel(x, y, r, g, b);
            }
        }

        _normOut = directNorm;
        ImageHelper.SetPictureBoxImage(_pbDirectClip, directClip.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbDirectNorm, directNorm.ToBitmap());
        _lblNormTitle.Text = $"c2) Normalizasyon ([{minAll}..{maxAll}] → [{targetMin}..{targetMax}])";

        double clippedPct = clippedCount * 100.0 / n;
        _lblStatus.Text = $"d) Yorum: Direkt toplamada piksellerin %{clippedPct:0.1}'i 255'i aşıp beyazladı; Normalizasyon taşmayı tamamen kurtarırken, Otomatik Ölçekleme koyu resmi öne çıkararak en dengeli katkıyı sağladı.";
    }

    private static FastBitmap WeightedAdd(FastBitmap a, FastBitmap b, double k1, double k2)
    {
        int w = a.Width, h = a.Height;
        var dst = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                a.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                b.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                dst.SetPixel(
                    x, y,
                    (byte)ImageHelper.Clamp((int)Math.Round(r1 * k1 + r2 * k2)),
                    (byte)ImageHelper.Clamp((int)Math.Round(g1 * k1 + g2 * k2)),
                    (byte)ImageHelper.Clamp((int)Math.Round(b1 * k1 + b2 * k2)));
            }
        }
        return dst;
    }

    private static double ComputeMeanBrightness(FastBitmap img)
    {
        long sum = 0;
        int w = img.Width, h = img.Height;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                img.GetPixel(x, y, out byte r, out byte g, out byte b);
                sum += r + g + b;
            }
        return sum / (3.0 * w * h);
    }
}
