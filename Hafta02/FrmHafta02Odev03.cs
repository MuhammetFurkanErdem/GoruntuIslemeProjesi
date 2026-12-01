using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev03 : Form
{
    private FastBitmap? _graySource;
    private FastBitmap? _compressedFast;
    private int[] _origHist = new int[256];

    private readonly RadioButton _rbSingleMode;
    private readonly RadioButton _rbDualMode;
    private readonly TrackBar _trkLow;
    private readonly TrackBar _trkHigh;
    private readonly Label _lblLowVal;
    private readonly Label _lblHighVal;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbCompressed;
    private readonly PictureBox _pbOrigHist;
    private readonly PictureBox _pbNewHist;

    private readonly TextBox _txtX;
    private readonly TextBox _txtY;
    private readonly TextBox _txtR;
    private readonly TextBox _txtG;
    private readonly TextBox _txtB;
    private readonly Label _lblInfo;

    public FrmHafta02Odev03()
    {
        Text = "Hafta 2 — Ödev 3: Histogram ile Resim Sıkıştırma ve Mouse RGB/Koordinat Okuma";
        Size = new Size(1260, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbCompressed = ModernTheme.CreateImageBox();
        _pbCompressed.Cursor = Cursors.Cross;
        _pbCompressed.MouseMove += PbCompressed_MouseInspect;
        _pbCompressed.MouseDown += PbCompressed_MouseInspect;

        _pbOrigHist = ModernTheme.CreateImageBox();
        _pbNewHist = ModernTheme.CreateImageBox();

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

        // Üst kontrol kartı
        var topStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetControls();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 86);
        btnKaydet.Margin = new Padding(0, 2, 16, 2);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCompressed.Image, "hafta02_odev03_sikistirilmis.png", this);

        _rbSingleMode = new RadioButton
        {
            Text = "Mod A: Tek Sürgü (0 .. U)",
            AutoSize = true,
            Checked = true,
            Margin = new Padding(4, 8, 16, 4)
        };
        _rbDualMode = new RadioButton
        {
            Text = "Mod B: Çift Sürgü (L .. U)",
            AutoSize = true,
            Margin = new Padding(4, 8, 12, 4)
        };
        _rbSingleMode.CheckedChanged += (_, _) => OnModeChanged();
        _rbDualMode.CheckedChanged += (_, _) => OnModeChanged();

        row1.Controls.Add(btnYukle);
        row1.Controls.Add(btnSifirla);
        row1.Controls.Add(btnKaydet);
        row1.Controls.Add(_rbSingleMode);
        row1.Controls.Add(_rbDualMode);

        // Sürgü satırı
        var row2 = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 6,
            RowCount = 1,
            Padding = new Padding(2, 6, 2, 0),
            BackColor = Color.Transparent
        };
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        row2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));

        _trkLow = new TrackBar { Minimum = 0, Maximum = 254, Value = 0, TickFrequency = 32, Dock = DockStyle.Fill, AutoSize = false, Height = 30, Enabled = false };
        _trkHigh = new TrackBar { Minimum = 1, Maximum = 255, Value = 180, TickFrequency = 32, Dock = DockStyle.Fill, AutoSize = false, Height = 30 };
        _lblLowVal = new Label { Text = "0", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _lblHighVal = new Label { Text = "180", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        _trkLow.ValueChanged += (_, _) =>
        {
            if (_trkLow.Value >= _trkHigh.Value) _trkHigh.Value = Math.Min(255, _trkLow.Value + 1);
            ApplyCompression();
        };
        _trkHigh.ValueChanged += (_, _) =>
        {
            if (_rbDualMode.Checked && _trkHigh.Value <= _trkLow.Value) _trkLow.Value = Math.Max(0, _trkHigh.Value - 1);
            ApplyCompression();
        };

        row2.Controls.Add(ModernTheme.CreateFieldLabel("Alt Sınır (L):"), 0, 0);
        row2.Controls.Add(_trkLow, 1, 0);
        row2.Controls.Add(_lblLowVal, 2, 0);
        row2.Controls.Add(ModernTheme.CreateFieldLabel("Üst Sınır (U):"), 3, 0);
        row2.Controls.Add(_trkHigh, 4, 0);
        row2.Controls.Add(_lblHighVal, 5, 0);

        topStack.Controls.Add(row1, 0, 0);
        topStack.Controls.Add(row2, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(topStack, "HİSTOGRAM SIKIŞTIRMA (MOD A / MOD B)");

        // 2x2 içerik: üstte resimler, altta histogramlar
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Gri Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Sıkıştırılmış Yeni Görüntü (Mouse ile X, Y, R, G, B Okuyun)", _pbCompressed), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Histogram", _pbOrigHist), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Yeni (Anlık Güncellenen) Histogram", _pbNewHist), 1, 1);

        // Alt c şıkkı Mouse RGB/Koordinat inceleme barı
        var inspectFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        _txtX = CreateReadOnlyBox(60);
        _txtY = CreateReadOnlyBox(60);
        _txtR = CreateReadOnlyBox(50);
        _txtG = CreateReadOnlyBox(50);
        _txtB = CreateReadOnlyBox(50);

        inspectFlow.Controls.Add(ModernTheme.CreateFieldLabel("Mouse İnceleme (c)  |  X:"));
        inspectFlow.Controls.Add(_txtX);
        inspectFlow.Controls.Add(ModernTheme.CreateFieldLabel("Y:"));
        inspectFlow.Controls.Add(_txtY);
        inspectFlow.Controls.Add(ModernTheme.CreateFieldLabel("R:"));
        inspectFlow.Controls.Add(_txtR);
        inspectFlow.Controls.Add(ModernTheme.CreateFieldLabel("G:"));
        inspectFlow.Controls.Add(_txtG);
        inspectFlow.Controls.Add(ModernTheme.CreateFieldLabel("B:"));
        inspectFlow.Controls.Add(_txtB);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin.");
        _lblInfo.Margin = new Padding(16, 4, 4, 2);
        inspectFlow.Controls.Add(_lblInfo);

        ModernCard footerCard = ModernTheme.CreateToolbarCard(inspectFlow);
        footerCard.Margin = new Padding(0);

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(footerCard, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static TextBox CreateReadOnlyBox(int width) => new()
    {
        ReadOnly = true,
        Width = width,
        Font = ModernTheme.FontMono,
        BackColor = ModernTheme.Background,
        TextAlign = HorizontalAlignment.Center,
        Margin = new Padding(0, 5, 8, 2),
        Text = "-"
    };

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        using Bitmap grayBmp = ImageHelper.ToGrayscale(loaded);
        _graySource = FastBitmap.FromBitmap(grayBmp);
        _origHist = HistogramHelper.ComputeHistogram(_graySource, HistogramChannel.Gray);

        ImageHelper.SetPictureBoxImage(_pbOriginal, _graySource.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbOrigHist, HistogramHelper.DrawHistogram(_origHist, 420, 200, HistogramChannel.Gray));

        ApplyCompression();
    }

    private void OnModeChanged()
    {
        _trkLow.Enabled = _rbDualMode.Checked;
        if (_rbSingleMode.Checked)
        {
            _trkLow.Value = 0;
        }
        ApplyCompression();
    }

    private void ResetControls()
    {
        _rbSingleMode.Checked = true;
        _trkLow.Value = 0;
        _trkHigh.Value = 255;
        ApplyCompression();
    }

    private void ApplyCompression()
    {
        int low = _rbDualMode.Checked ? _trkLow.Value : 0;
        int high = _trkHigh.Value;
        if (high <= low) high = Math.Min(255, low + 1);

        _lblLowVal.Text = low.ToString();
        _lblHighVal.Text = high.ToString();

        if (_graySource is null) return;

        // LUT ile hızlı ve tam formül uygulaması
        byte[] lut = new byte[256];
        for (int x = 0; x < 256; x++)
        {
            int mapped = _rbSingleMode.Checked
                ? (int)Math.Round(x * high / 255.0)
                : (int)Math.Round(low + x * (high - low) / 255.0);
            lut[x] = (byte)ImageHelper.Clamp(mapped);
        }

        var dst = new FastBitmap(_graySource.Width, _graySource.Height);
        byte[] srcPx = _graySource.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            byte v = lut[srcPx[i]];
            dstPx[i] = v;
            dstPx[i + 1] = v;
            dstPx[i + 2] = v;
            dstPx[i + 3] = 255;
        }

        _compressedFast = dst;
        ImageHelper.SetPictureBoxImage(_pbCompressed, dst.ToBitmap());

        int[] newHist = HistogramHelper.ComputeHistogram(dst, HistogramChannel.Gray);
        var markers = _rbSingleMode.Checked
            ? new HistogramMarker[] { new(high, Color.FromArgb(56, 189, 248), $"U:{high}") }
            : new HistogramMarker[] { new(low, Color.FromArgb(56, 189, 248), $"L:{low}"), new(high, Color.FromArgb(244, 63, 94), $"U:{high}") };

        ImageHelper.SetPictureBoxImage(_pbNewHist, HistogramHelper.DrawHistogram(newHist, 420, 200, HistogramChannel.Gray, markers, (low, high)));
        _lblInfo.Text = $"Sıkıştırma Aralığı: [{low}, {high}]  ·  Boyut: {dst.Width}×{dst.Height}";
    }

    private void PbCompressed_MouseInspect(object? sender, MouseEventArgs e)
    {
        if (_compressedFast is null || _pbCompressed.Image is null) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCompressed, e.Location);
        if (pt is null) return;

        int x = pt.Value.X;
        int y = pt.Value.Y;
        _compressedFast.GetPixel(x, y, out byte r, out byte g, out byte b);

        _txtX.Text = x.ToString();
        _txtY.Text = y.ToString();
        _txtR.Text = r.ToString();
        _txtG.Text = g.ToString();
        _txtB.Text = b.ToString();
    }

    private void DisposeImages()
    {
        _graySource = null;
        _compressedFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbCompressed, null);
        ImageHelper.SetPictureBoxImage(_pbOrigHist, null);
        ImageHelper.SetPictureBoxImage(_pbNewHist, null);
    }
}
