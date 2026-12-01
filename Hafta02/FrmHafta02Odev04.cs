using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev04 : Form
{
    private FastBitmap? _graySource;
    private int[] _origHist = new int[256];
    private int _x1 = 40;
    private int _x2 = 210;

    private readonly TextBox _txtX1;
    private readonly TextBox _txtX2;
    private readonly TextBox _txtY1;
    private readonly TextBox _txtY2;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly PictureBox _pbOrigHist;
    private readonly PictureBox _pbResultHist;
    private readonly Label _lblInfo;

    public FrmHafta02Odev04()
    {
        Text = "Hafta 2 — Ödev 4: Gri Resimde Histogramdan Mouse ile Sınır Seçerek Kontrast Arttırma";
        Size = new Size(1240, 790);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbResult = ModernTheme.CreateImageBox();
        _pbOrigHist = ModernTheme.CreateImageBox();
        _pbOrigHist.Cursor = Cursors.Cross;
        _pbOrigHist.MouseDown += PbOrigHist_MouseDown;
        _pbResultHist = ModernTheme.CreateImageBox();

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

        var flowControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        _txtX1 = CreateParamBox("40");
        _txtX2 = CreateParamBox("210");
        _txtY1 = CreateParamBox("0");
        _txtY2 = CreateParamBox("255");

        var btnUygula = ModernTheme.CreateButton("Kontrast Uygula", ModernButtonVariant.Primary, width: 135);
        btnUygula.Click += (_, _) => ApplyContrastStretch();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetValues();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 86);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta02_odev04_kontrast.png", this);

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(ModernTheme.CreateFieldLabel("X1 (Sol Tık):"));
        flowControls.Controls.Add(_txtX1);
        flowControls.Controls.Add(ModernTheme.CreateFieldLabel("X2 (Sağ Tık):"));
        flowControls.Controls.Add(_txtX2);
        flowControls.Controls.Add(ModernTheme.CreateFieldLabel("Y1:"));
        flowControls.Controls.Add(_txtY1);
        flowControls.Controls.Add(ModernTheme.CreateFieldLabel("Y2:"));
        flowControls.Controls.Add(_txtY2);
        flowControls.Controls.Add(btnUygula);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "HİSTOGRAM KONTRAST GERME — Y = ((X - X1) · (Y2 - Y1) / (X2 - X1)) + Y1");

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
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 56F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 44F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Gri Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Kontrast Uygulanmış Sonuç", _pbResult), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Histogram — Sol Tık: X1  |  Sağ Tık: X2", _pbOrigHist), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Yeni Görüntü Histogramı", _pbResultHist), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, ardından Orijinal Histogram üzerinde Sol Tık ile X1 ve Sağ Tık ile X2 seçip 'Kontrast Uygula'ya basın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static TextBox CreateParamBox(string initial) => new()
    {
        Text = initial,
        Width = 52,
        Font = ModernTheme.FontMono,
        TextAlign = HorizontalAlignment.Center,
        Margin = new Padding(0, 5, 10, 4)
    };

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        using Bitmap grayBmp = ImageHelper.ToGrayscale(loaded);
        _graySource = FastBitmap.FromBitmap(grayBmp);
        _origHist = HistogramHelper.ComputeHistogram(_graySource, HistogramChannel.Gray);

        var stats = HistogramHelper.ComputeStats(_origHist);
        _x1 = stats.Min;
        _x2 = Math.Max(stats.Min + 1, stats.Max);
        _txtX1.Text = _x1.ToString();
        _txtX2.Text = _x2.ToString();

        ImageHelper.SetPictureBoxImage(_pbOriginal, _graySource.ToBitmap());
        RedrawOriginalHistogram();
        ApplyContrastStretch();
    }

    private void PbOrigHist_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_graySource is null) return;

        int tone = HistogramHelper.PictureBoxXToTone(_pbOrigHist, e.X);
        if (e.Button == MouseButtons.Left)
        {
            _x1 = tone;
            _txtX1.Text = _x1.ToString();
        }
        else if (e.Button == MouseButtons.Right)
        {
            _x2 = tone;
            _txtX2.Text = _x2.ToString();
        }
        else
        {
            return;
        }

        RedrawOriginalHistogram();
        _lblInfo.Text = $"Seçilen Sınırlar: X1 = {_x1} (Sol Tık), X2 = {_x2} (Sağ Tık). 'Kontrast Uygula' ile sonucu görebilirsiniz.";
    }

    private void RedrawOriginalHistogram()
    {
        var markers = new HistogramMarker[]
        {
            new(_x1, Color.FromArgb(239, 68, 68), $"X1:{_x1}"),
            new(_x2, Color.FromArgb(56, 189, 248), $"X2:{_x2}")
        };

        ImageHelper.SetPictureBoxImage(
            _pbOrigHist,
            HistogramHelper.DrawHistogram(_origHist, 460, 220, HistogramChannel.Gray, markers, (_x1, _x2)));
    }

    private void ApplyContrastStretch()
    {
        if (_graySource is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(_txtX1.Text, out int x1) ||
            !int.TryParse(_txtX2.Text, out int x2) ||
            !int.TryParse(_txtY1.Text, out int y1) ||
            !int.TryParse(_txtY2.Text, out int y2))
        {
            MessageBox.Show(this, "X1, X2, Y1 ve Y2 geçerli tamsayı olmalıdır.", "Hatalı Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        x1 = ImageHelper.Clamp(x1);
        x2 = ImageHelper.Clamp(x2);
        y1 = ImageHelper.Clamp(y1);
        y2 = ImageHelper.Clamp(y2);

        if (x2 == x1)
        {
            MessageBox.Show(this, "X1 ve X2 birbirine eşit olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _x1 = x1;
        _x2 = x2;
        RedrawOriginalHistogram();

        byte[] lut = new byte[256];
        double scale = (y2 - y1) / (double)(x2 - x1);
        for (int x = 0; x < 256; x++)
        {
            int y = (int)Math.Round(((x - x1) * scale) + y1);
            lut[x] = (byte)ImageHelper.Clamp(y);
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

        ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());

        int[] newHist = HistogramHelper.ComputeHistogram(dst, HistogramChannel.Gray);
        ImageHelper.SetPictureBoxImage(_pbResultHist, HistogramHelper.DrawHistogram(newHist, 460, 220, HistogramChannel.Gray));
        _lblInfo.Text = $"Kontrast Uygulandı: [{x1}, {x2}] → [{y1}, {y2}]  ·  Boyut: {dst.Width} × {dst.Height}";
    }

    private void ResetValues()
    {
        _x1 = 0;
        _x2 = 255;
        _txtX1.Text = "0";
        _txtX2.Text = "255";
        _txtY1.Text = "0";
        _txtY2.Text = "255";
        if (_graySource is not null)
        {
            RedrawOriginalHistogram();
            ApplyContrastStretch();
        }
    }

    private void DisposeImages()
    {
        _graySource = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
        ImageHelper.SetPictureBoxImage(_pbOrigHist, null);
        ImageHelper.SetPictureBoxImage(_pbResultHist, null);
    }
}
