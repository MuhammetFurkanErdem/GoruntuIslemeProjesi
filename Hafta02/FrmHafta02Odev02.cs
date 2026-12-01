using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev02 : Form
{
    private FastBitmap? _originalFast;
    private FastBitmap? _grayFast;

    private int[] _grayHist = new int[256];
    private int[] _redHist = new int[256];
    private int[] _greenHist = new int[256];
    private int[] _blueHist = new int[256];

    private readonly TabControl _tabControl;

    // Sekme 1 (Gri)
    private readonly PictureBox _pbGrayResult;
    private readonly PictureBox _pbGrayHist;
    private readonly TrackBar _trkGrayLow;
    private readonly TrackBar _trkGrayHigh;
    private readonly Label _lblGrayRange;
    private readonly ListBox _lstGrayCounts;
    private readonly TextBox _txtGrayMax;

    // Sekme 2 (RGB)
    private readonly PictureBox _pbRgbOriginal;
    private readonly PictureBox _pbRgbResult;
    private readonly PictureBox _pbHistR;
    private readonly PictureBox _pbHistG;
    private readonly PictureBox _pbHistB;
    private readonly TrackBar _trkRLow;
    private readonly TrackBar _trkRHigh;
    private readonly TrackBar _trkGLow;
    private readonly TrackBar _trkGHigh;
    private readonly TrackBar _trkBLow;
    private readonly TrackBar _trkBHigh;
    private readonly Label _lblRRange;
    private readonly Label _lblGRange;
    private readonly Label _lblBRange;

    private readonly Label _lblInfo;

    public FrmHafta02Odev02()
    {
        Text = "Hafta 2 — Ödev 2: Çift Sürgülü Histogramlı Eşikleme (Gri & Renkli RGB)";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbGrayResult = ModernTheme.CreateImageBox();
        _pbGrayHist = ModernTheme.CreateImageBox();
        _pbRgbOriginal = ModernTheme.CreateImageBox();
        _pbRgbResult = ModernTheme.CreateImageBox();
        _pbHistR = ModernTheme.CreateImageBox();
        _pbHistG = ModernTheme.CreateImageBox();
        _pbHistB = ModernTheme.CreateImageBox();

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 14, 16, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Üst araç çubuğu
        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sürgüleri Sıfırla", ModernButtonVariant.Secondary, width: 130);
        btnSifirla.Click += (_, _) => ResetThresholds();

        var btnKaydet = ModernTheme.CreateButton("Aktif Sonucu Kaydet", ModernButtonVariant.Secondary, width: 155);
        btnKaydet.Click += (_, _) => SaveActiveResult();

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "ÇİFT SÜRGÜLÜ HİSTOGRAMLI EŞİKLEME");

        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 6)
        };

        // --- SEKME 1: GRİ EŞİKLEME ---
        var tabGray = new TabPage("1) Gri Eşikleme (Histogram + Çift Sürgü + Ton Dökümü)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };

        var grayGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        grayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        grayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        grayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));

        // Orta kolon: Histogram + tam altında 2 TrackBar
        var grayHistPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        grayHistPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        grayHistPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grayHistPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grayHistPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblGrayRange = new Label
        {
            Text = "Alt Sınır: 0   |   Üst Sınır: 255",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(8, 4, 4, 2)
        };

        _trkGrayLow = CreateThresholdTrackBar(0);
        _trkGrayHigh = CreateThresholdTrackBar(255);
        _trkGrayLow.ValueChanged += (_, _) => ApplyGrayThreshold();
        _trkGrayHigh.ValueChanged += (_, _) => ApplyGrayThreshold();

        grayHistPanel.Controls.Add(ModernTheme.CreateImageCard("Gri Histogram (Sarı Çubuk · 50'lik Kırmızı Kılavuz)", _pbGrayHist), 0, 0);
        grayHistPanel.Controls.Add(_lblGrayRange, 0, 1);
        grayHistPanel.Controls.Add(WrapSliderRow("Alt:", _trkGrayLow), 0, 2);
        grayHistPanel.Controls.Add(WrapSliderRow("Üst:", _trkGrayHigh), 0, 3);

        // Sağ kolon: ListBox (Renk:0=...) + Maks.Piks=...
        var rightCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(6),
            BorderRadius = 10
        };
        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblListTitle = new Label
        {
            Text = "0–255 Ton Adetleri",
            Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            Padding = new Padding(2, 0, 0, 6)
        };

        _lstGrayCounts = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9F),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false
        };

        var pnlMax = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 0),
            BackColor = Color.Transparent
        };
        var lblMax = ModernTheme.CreateFieldLabel("Maks.Piks =");
        lblMax.Margin = new Padding(0, 6, 6, 0);
        _txtGrayMax = new TextBox
        {
            ReadOnly = true,
            Width = 105,
            Font = ModernTheme.FontMono,
            Text = "0",
            BackColor = ModernTheme.Background
        };
        pnlMax.Controls.Add(lblMax);
        pnlMax.Controls.Add(_txtGrayMax);

        rightStack.Controls.Add(lblListTitle, 0, 0);
        rightStack.Controls.Add(_lstGrayCounts, 0, 1);
        rightStack.Controls.Add(pnlMax, 0, 2);
        rightCard.Controls.Add(rightStack);

        grayGrid.Controls.Add(ModernTheme.CreateImageCard("Gri Eşiklenmiş Görüntü ([Alt, Üst] Arası Korunur)", _pbGrayResult), 0, 0);
        grayGrid.Controls.Add(grayHistPanel, 1, 0);
        grayGrid.Controls.Add(rightCard, 2, 0);
        tabGray.Controls.Add(grayGrid);

        // --- SEKME 2: RENKLİ RGB EŞİKLEME ---
        var tabRgb = new TabPage("2) Renkli RGB Eşikleme (3 Kanal Histogram + 6 Sürgü)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };

        var rgbRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        rgbRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        rgbRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));

        var rgbImages = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        rgbImages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        rgbImages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        rgbImages.Controls.Add(ModernTheme.CreateImageCard("Orijinal Renkli Görüntü", _pbRgbOriginal), 0, 0);
        rgbImages.Controls.Add(ModernTheme.CreateImageCard("RGB Kanal Eşiklenmiş Sonuç", _pbRgbResult), 1, 0);

        var rgbHists = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        rgbHists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        rgbHists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        rgbHists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        _trkRLow = CreateThresholdTrackBar(0);
        _trkRHigh = CreateThresholdTrackBar(255);
        _trkGLow = CreateThresholdTrackBar(0);
        _trkGHigh = CreateThresholdTrackBar(255);
        _trkBLow = CreateThresholdTrackBar(0);
        _trkBHigh = CreateThresholdTrackBar(255);

        _trkRLow.ValueChanged += (_, _) => ApplyRgbThreshold();
        _trkRHigh.ValueChanged += (_, _) => ApplyRgbThreshold();
        _trkGLow.ValueChanged += (_, _) => ApplyRgbThreshold();
        _trkGHigh.ValueChanged += (_, _) => ApplyRgbThreshold();
        _trkBLow.ValueChanged += (_, _) => ApplyRgbThreshold();
        _trkBHigh.ValueChanged += (_, _) => ApplyRgbThreshold();

        rgbHists.Controls.Add(BuildChannelColumn("Kırmızı (R) Histogram", _pbHistR, _trkRLow, _trkRHigh, Color.FromArgb(220, 38, 38), out _lblRRange), 0, 0);
        rgbHists.Controls.Add(BuildChannelColumn("Yeşil (G) Histogram", _pbHistG, _trkGLow, _trkGHigh, Color.FromArgb(22, 163, 74), out _lblGRange), 1, 0);
        rgbHists.Controls.Add(BuildChannelColumn("Mavi (B) Histogram", _pbHistB, _trkBLow, _trkBHigh, Color.FromArgb(37, 99, 235), out _lblBRange), 2, 0);

        rgbRoot.Controls.Add(rgbImages, 0, 0);
        rgbRoot.Controls.Add(rgbHists, 0, 1);
        tabRgb.Controls.Add(rgbRoot);

        _tabControl.TabPages.Add(tabGray);
        _tabControl.TabPages.Add(tabRgb);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin; Gri ve Renkli RGB sekmelerinde çift sürgülü eşiklemeyi canlı test edebilirsiniz.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static TrackBar CreateThresholdTrackBar(int initialValue) => new()
    {
        Minimum = 0,
        Maximum = 255,
        Value = initialValue,
        TickFrequency = 50,
        Dock = DockStyle.Fill,
        AutoSize = false,
        Height = 28
    };

    private static TableLayoutPanel WrapSliderRow(string prefix, TrackBar trk)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(6, 0, 6, 0),
            BackColor = Color.Transparent
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36F));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var lbl = new Label
        {
            Text = prefix,
            Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        row.Controls.Add(lbl, 0, 0);
        row.Controls.Add(trk, 1, 0);
        return row;
    }

    private static Panel BuildChannelColumn(string title, PictureBox pb, TrackBar low, TrackBar high, Color accent, out Label rangeLabel)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        rangeLabel = new Label
        {
            Text = "[0 .. 255]",
            Font = ModernTheme.FontMono,
            ForeColor = accent,
            AutoSize = true,
            Padding = new Padding(8, 2, 4, 0)
        };

        panel.Controls.Add(ModernTheme.CreateImageCard(title, pb), 0, 0);
        panel.Controls.Add(rangeLabel, 0, 1);
        panel.Controls.Add(WrapSliderRow("Alt:", low), 0, 2);
        panel.Controls.Add(WrapSliderRow("Üst:", high), 0, 3);
        return panel;
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalFast = FastBitmap.FromBitmap(loaded);
        using Bitmap grayBmp = ImageHelper.ToGrayscale(loaded);
        _grayFast = FastBitmap.FromBitmap(grayBmp);

        _grayHist = HistogramHelper.ComputeHistogram(_grayFast, HistogramChannel.Gray);
        _redHist = HistogramHelper.ComputeHistogram(_originalFast, HistogramChannel.Red);
        _greenHist = HistogramHelper.ComputeHistogram(_originalFast, HistogramChannel.Green);
        _blueHist = HistogramHelper.ComputeHistogram(_originalFast, HistogramChannel.Blue);

        PopulateGrayListBox();
        ImageHelper.SetPictureBoxImage(_pbRgbOriginal, _originalFast.ToBitmap());

        ApplyGrayThreshold();
        ApplyRgbThreshold();

        _lblInfo.Text = $"Görüntü Yüklendi: {_originalFast.Width} × {_originalFast.Height} px  ·  Histogramlar ve ton dökümü hesaplandı.";
    }

    private void PopulateGrayListBox()
    {
        _lstGrayCounts.BeginUpdate();
        try
        {
            _lstGrayCounts.Items.Clear();
            int maxCount = 0;
            for (int i = 0; i < 256; i++)
            {
                _lstGrayCounts.Items.Add($"Renk:{i}={_grayHist[i]}");
                if (_grayHist[i] > maxCount) maxCount = _grayHist[i];
            }
            _txtGrayMax.Text = maxCount.ToString();
        }
        finally
        {
            _lstGrayCounts.EndUpdate();
        }
    }

    private void ResetThresholds()
    {
        _trkGrayLow.Value = 0;
        _trkGrayHigh.Value = 255;
        _trkRLow.Value = 0;
        _trkRHigh.Value = 255;
        _trkGLow.Value = 0;
        _trkGHigh.Value = 255;
        _trkBLow.Value = 0;
        _trkBHigh.Value = 255;
        ApplyGrayThreshold();
        ApplyRgbThreshold();
    }

    private void ApplyGrayThreshold()
    {
        int low = Math.Min(_trkGrayLow.Value, _trkGrayHigh.Value);
        int high = Math.Max(_trkGrayLow.Value, _trkGrayHigh.Value);
        _lblGrayRange.Text = $"Alt Sınır: {low}   |   Üst Sınır: {high}";

        if (_grayFast is null) return;

        var dst = new FastBitmap(_grayFast.Width, _grayFast.Height);
        byte[] srcPx = _grayFast.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            byte gray = srcPx[i];
            byte val = (gray >= low && gray <= high) ? gray : (byte)0;
            dstPx[i] = val;
            dstPx[i + 1] = val;
            dstPx[i + 2] = val;
            dstPx[i + 3] = 255;
        }

        ImageHelper.SetPictureBoxImage(_pbGrayResult, dst.ToBitmap());

        var markers = new HistogramMarker[]
        {
            new(low, Color.FromArgb(56, 189, 248), $"Alt:{low}"),
            new(high, Color.FromArgb(244, 63, 94), $"Üst:{high}")
        };
        ImageHelper.SetPictureBoxImage(
            _pbGrayHist,
            HistogramHelper.DrawHistogram(_grayHist, 360, 220, HistogramChannel.Gray, markers, (low, high)));
    }

    private void ApplyRgbThreshold()
    {
        int rLow = Math.Min(_trkRLow.Value, _trkRHigh.Value);
        int rHigh = Math.Max(_trkRLow.Value, _trkRHigh.Value);
        int gLow = Math.Min(_trkGLow.Value, _trkGHigh.Value);
        int gHigh = Math.Max(_trkGLow.Value, _trkGHigh.Value);
        int bLow = Math.Min(_trkBLow.Value, _trkBHigh.Value);
        int bHigh = Math.Max(_trkBLow.Value, _trkBHigh.Value);

        _lblRRange.Text = $"R: [{rLow} .. {rHigh}]";
        _lblGRange.Text = $"G: [{gLow} .. {gHigh}]";
        _lblBRange.Text = $"B: [{bLow} .. {bHigh}]";

        if (_originalFast is null) return;

        var dst = new FastBitmap(_originalFast.Width, _originalFast.Height);
        byte[] srcPx = _originalFast.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            byte b = srcPx[i];
            byte g = srcPx[i + 1];
            byte r = srcPx[i + 2];

            dstPx[i] = (b >= bLow && b <= bHigh) ? b : (byte)0;
            dstPx[i + 1] = (g >= gLow && g <= gHigh) ? g : (byte)0;
            dstPx[i + 2] = (r >= rLow && r <= rHigh) ? r : (byte)0;
            dstPx[i + 3] = srcPx[i + 3];
        }

        ImageHelper.SetPictureBoxImage(_pbRgbResult, dst.ToBitmap());

        ImageHelper.SetPictureBoxImage(_pbHistR, HistogramHelper.DrawHistogram(_redHist, 320, 170, HistogramChannel.Red,
            [new(rLow, Color.White, $"{rLow}"), new(rHigh, Color.Yellow, $"{rHigh}")], (rLow, rHigh)));
        ImageHelper.SetPictureBoxImage(_pbHistG, HistogramHelper.DrawHistogram(_greenHist, 320, 170, HistogramChannel.Green,
            [new(gLow, Color.White, $"{gLow}"), new(gHigh, Color.Yellow, $"{gHigh}")], (gLow, gHigh)));
        ImageHelper.SetPictureBoxImage(_pbHistB, HistogramHelper.DrawHistogram(_blueHist, 320, 170, HistogramChannel.Blue,
            [new(bLow, Color.White, $"{bLow}"), new(bHigh, Color.Yellow, $"{bHigh}")], (bLow, bHigh)));
    }

    private void SaveActiveResult()
    {
        if (_tabControl.SelectedIndex == 0)
        {
            ImageHelper.SaveImageDialog(_pbGrayResult.Image, "hafta02_odev02_gri_esikleme.png", this);
        }
        else
        {
            ImageHelper.SaveImageDialog(_pbRgbResult.Image, "hafta02_odev02_rgb_esikleme.png", this);
        }
    }

    private void DisposeImages()
    {
        _originalFast = null;
        _grayFast = null;
        ImageHelper.SetPictureBoxImage(_pbGrayResult, null);
        ImageHelper.SetPictureBoxImage(_pbGrayHist, null);
        ImageHelper.SetPictureBoxImage(_pbRgbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbRgbResult, null);
        ImageHelper.SetPictureBoxImage(_pbHistR, null);
        ImageHelper.SetPictureBoxImage(_pbHistG, null);
        ImageHelper.SetPictureBoxImage(_pbHistB, null);
    }
}
