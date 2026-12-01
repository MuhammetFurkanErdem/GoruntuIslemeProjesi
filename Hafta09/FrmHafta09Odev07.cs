using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 7: Değişken Çevre Işığına Dayanıklı Fabrika Otomasyon Nesne Ayırma (W9 Slayt 63).
/// Ortam ışığı değiştikçe basit sabit eşiklemenin bozulduğunu solda,
/// kazanç düzeltmeli (Bg_adapted = Bg * Mean_frame / Mean_bg) + lokal adaptif yöntemin sabit kalitesini sağda canlı kıyaslar.
/// </summary>
public sealed class FrmHafta09Odev07 : Form
{
    private FastBitmap? _refEmptyBelt;
    private FastBitmap? _baseProductBelt;
    private readonly System.Windows.Forms.Timer _dayCycleTimer = new() { Interval = 140 };
    private int _cycleStep;

    private readonly PictureBox _pbCurrentLight = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSimpleFail = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAdaptiveSuccess = ModernTheme.CreateImageBox();

    private readonly Label _lblLightTitle;
    private readonly Label _lblSimpleTitle;
    private readonly Label _lblAdaptiveTitle;

    private readonly TrackBar _tbLightLevel;
    private readonly Label _lblLightLevel;
    private readonly TrackBar _tbSimpleThresh;
    private readonly RoundedButton _btnCycle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev07()
    {
        Text = "Hafta 9 - Ödev 7: Değişken Işığa Dayanıklı Fabrika Nesne Ayırma";
        MinimumSize = new Size(1180, 720);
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
        var btnLoadBg = ModernTheme.CreateButton("Boş Bant Yükle", ModernButtonVariant.Primary);
        var btnLoadObj = ModernTheme.CreateButton("Ürünlü Bant Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Fabrika Bandı Üret", ModernButtonVariant.Secondary);
        _btnCycle = ModernTheme.CreateButton("Gün Işığı Döngüsü ▶", ModernButtonVariant.Accent);

        _tbLightLevel = new TrackBar { Minimum = 25, Maximum = 210, Value = 100, TickFrequency = 25, Width = 155, Margin = new Padding(0, 2, 4, 0) };
        _lblLightLevel = new Label { Text = "Ortam Işığı: %100", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        _tbSimpleThresh = new TrackBar { Minimum = 20, Maximum = 220, Value = 125, TickFrequency = 25, Width = 115, Margin = new Padding(0, 2, 6, 0) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadBg, btnLoadObj, btnSample, _btnCycle,
            ModernTheme.CreateFieldLabel("Işık Şiddeti:"), _tbLightLevel, _lblLightLevel,
            ModernTheme.CreateFieldLabel("Basit Sabit Eşik:"), _tbSimpleThresh
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Anlık Kamera Görüntüsü (Değişken Ortam Işığı)", _pbCurrentLight, out _lblLightTitle), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Klasik Sabit Eşikleme (Işık Değişince Bozulur)", _pbSimpleFail, out _lblSimpleTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Adaptif Kazanç Düzeltmeli Ayırma (Sabit Kalite)", _pbAdaptiveSuccess, out _lblAdaptiveTitle), 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Ortam Işığı sürgüsünü oynatın veya 'Gün Işığı Döngüsü'nü başlatıp klasik yöntem ile ışığa duyarsız adaptif yöntemin farkını gözlemleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 7 — Değişken Ortam Işığına Dayanıklı Fabrika Otomasyon Sistemi"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoadBg.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _refEmptyBelt = FastBitmap.FromBitmap(bmp);
            if (_baseProductBelt is not null) EvaluateAtCurrentLight();
        };
        btnLoadObj.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _baseProductBelt = FastBitmap.FromBitmap(bmp);
            if (_refEmptyBelt is not null) EvaluateAtCurrentLight();
        };
        btnSample.Click += (_, _) => GenerateFactorySamples();
        _btnCycle.Click += (_, _) => ToggleDayCycle();
        _tbLightLevel.Scroll += (_, _) =>
        {
            _lblLightLevel.Text = $"Ortam Işığı: %{_tbLightLevel.Value}";
            if (_refEmptyBelt is not null && _baseProductBelt is not null) EvaluateAtCurrentLight();
        };
        _tbSimpleThresh.Scroll += (_, _) =>
        {
            if (_refEmptyBelt is not null && _baseProductBelt is not null) EvaluateAtCurrentLight();
        };

        _dayCycleTimer.Tick += (_, _) =>
        {
            _cycleStep = (_cycleStep + 1) % 36;
            double wave = Math.Sin(_cycleStep * 2.0 * Math.PI / 36.0);
            int light = (int)Math.Round(115 + 80 * wave); // %35 (akşam) .. %195 (öğle güneşi)
            _tbLightLevel.Value = Math.Clamp(light, _tbLightLevel.Minimum, _tbLightLevel.Maximum);
            _lblLightLevel.Text = $"Ortam Işığı: %{_tbLightLevel.Value}";
            EvaluateAtCurrentLight();
        };

        // Başlangıçta hazır fabrika sahnesi yüklü gelsin
        GenerateFactorySamples();

        FormClosed += (_, _) =>
        {
            _dayCycleTimer.Stop();
            _dayCycleTimer.Dispose();
            _pbCurrentLight.Image?.Dispose();
            _pbSimpleFail.Image?.Dispose();
            _pbAdaptiveSuccess.Image?.Dispose();
        };
    }

    private void ToggleDayCycle()
    {
        if (_dayCycleTimer.Enabled)
        {
            _dayCycleTimer.Stop();
            _btnCycle.Text = "Gün Işığı Döngüsü ▶";
        }
        else
        {
            if (_refEmptyBelt is null || _baseProductBelt is null) GenerateFactorySamples();
            _dayCycleTimer.Start();
            _btnCycle.Text = "Döngüyü Durdur ⏸";
        }
    }

    private void GenerateFactorySamples()
    {
        const int w = 400, h = 280;
        using var bgBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bgBmp))
        {
            using var belt = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(165, 172, 182), Color.FromArgb(135, 142, 152), 20F);
            g.FillRectangle(belt, 0, 0, w, h);
            using var linePen = new Pen(Color.FromArgb(125, 132, 142), 2);
            for (int x = 25; x < w; x += 50) g.DrawLine(linePen, x, 0, x, h);
        }

        using var objBmp = (Bitmap)bgBmp.Clone();
        using (var g = Graphics.FromImage(objBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Bant üzerinde 2 mekanik parça (dişli çark + vida/kapak)
            g.FillEllipse(new SolidBrush(Color.FromArgb(52, 60, 74)), 72, 74, 118, 118);
            g.FillEllipse(new SolidBrush(Color.FromArgb(150, 156, 166)), 108, 110, 46, 46);
            g.FillRectangle(new SolidBrush(Color.FromArgb(62, 74, 52)), 235, 92, 115, 86);
            g.FillEllipse(new SolidBrush(Color.FromArgb(148, 154, 164)), 275, 116, 36, 36);
        }

        _refEmptyBelt = FastBitmap.FromBitmap(bgBmp);
        _baseProductBelt = FastBitmap.FromBitmap(objBmp);
        EvaluateAtCurrentLight();
    }

    private void EvaluateAtCurrentLight()
    {
        if (_refEmptyBelt is null || _baseProductBelt is null) return;
        int w = _baseProductBelt.Width, h = _baseProductBelt.Height;
        FastBitmap bgAligned = MorphologyHelper.ResizeBilinear(_refEmptyBelt, w, h);

        double lightGain = _tbLightLevel.Value / 100.0;
        // Anlık ortam ışığı altında yakalanmış kareyi simüle et (+ hafif yönlü gölge değişimi)
        var liveFrame = new FastBitmap(w, h);
        double sumFrame = 0, sumBg = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _baseProductBelt.GetPixel(x, y, out byte r, out byte g, out byte b);
                double gradShift = 0.88 + 0.24 * (x / (double)w);
                double factor = lightGain * gradShift;
                byte lr = (byte)ImageHelper.Clamp((int)Math.Round(r * factor));
                byte lg = (byte)ImageHelper.Clamp((int)Math.Round(g * factor));
                byte lb = (byte)ImageHelper.Clamp((int)Math.Round(b * factor));
                liveFrame.SetPixel(x, y, lr, lg, lb);

                sumFrame += (lr + lg + lb) / 3.0;
                bgAligned.GetPixel(x, y, out byte br, out byte bg, out byte bb);
                sumBg += (br + bg + bb) / 3.0;
            }
        }

        double meanFrame = sumFrame / (w * h);
        double meanBg = Math.Max(1.0, sumBg / (w * h));
        double adaptGain = meanFrame / meanBg;

        // 1. Klasik Sabit Eşikleme (ters eşik)
        int simpleThresh = _tbSimpleThresh.Value;
        FastBitmap simpleBin = MorphologyHelper.Binarize(liveFrame, simpleThresh, invert: true);

        // 2. Işığa Duyarsız Adaptif Yöntem:
        // Bg_adapted = Bg * (Mean_frame / Mean_bg) + Oransal Fark |1 - Live / Bg_adapted| → Otsu + Morfoloji
        var adaptDiff = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                liveFrame.GetPixel(x, y, out byte lr, out byte lg, out byte lb);
                bgAligned.GetPixel(x, y, out byte br, out byte bg, out byte bb);

                double liveGray = lr * 0.299 + lg * 0.587 + lb * 0.114;
                double bgGray = (br * 0.299 + bg * 0.587 + bb * 0.114) * adaptGain;
                // Işıktan bağımsız normalize bağıl fark (parlaklık çarpanı sadeleşir!)
                double relDiff = Math.Abs(liveGray - bgGray) / Math.Max(15.0, bgGray);
                byte score = (byte)ImageHelper.Clamp((int)Math.Round(relDiff * 280.0));
                adaptDiff.SetPixel(x, y, score, score, score);
            }
        }

        int otsuT = Math.Max(32, MorphologyHelper.ComputeOtsuThreshold(adaptDiff));
        FastBitmap adaptiveBin = MorphologyHelper.Binarize(adaptDiff, otsuT, invert: false);
        adaptiveBin = MorphologyHelper.ApplyMorphology(adaptiveBin, MorphOperation.Opening, StructuringElement.Square3x3, 128, 1);
        adaptiveBin = MorphologyHelper.ApplyMorphology(adaptiveBin, MorphOperation.Closing, StructuringElement.Square3x3, 128, 1);

        int simplePx = CountWhite(simpleBin);
        int adaptPx = CountWhite(adaptiveBin);

        ImageHelper.SetPictureBoxImage(_pbCurrentLight, liveFrame.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbSimpleFail, simpleBin.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAdaptiveSuccess, adaptiveBin.ToBitmap());

        _lblLightTitle.Text = $"1. Anlık Işık: %{_tbLightLevel.Value} · Ort. Parlaklık: {meanFrame:0.0}";
        _lblSimpleTitle.Text = $"2. Sabit Eşik ({simpleThresh}) · Alan: %{simplePx * 100.0 / (w * h):0.1}";
        _lblAdaptiveTitle.Text = $"3. Adaptif (Kazanç ×{adaptGain:0.2f}) · Alan: %{adaptPx * 100.0 / (w * h):0.1}";
        _lblStatus.Text = $"Işık %{_tbLightLevel.Value} iken Kazanç Düzeltmesi (×{adaptGain:0.2f}) + Bağıl Fark + Otsu ({otsuT}) nesne alanını %{adaptPx * 100.0 / (w * h):0.1} düzeyinde kararlı korudu.";
    }

    private static int CountWhite(FastBitmap fb)
    {
        int c = 0;
        for (int y = 0; y < fb.Height; y++)
            for (int x = 0; x < fb.Width; x++)
            {
                fb.GetPixel(x, y, out byte r, out _, out _);
                if (r >= 128) c++;
            }
        return c;
    }
}
