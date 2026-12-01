using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev01 : Form
{
    private FastBitmap? _sourceFast;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly TrackBar _trkBrightness;
    private readonly Label _lblBrightnessVal;
    private readonly Label _lblInfo;

    public FrmHafta02Odev01()
    {
        Text = "Hafta 2 — Ödev 1: Dinamik Parlaklık Ayarı";
        Size = new Size(1160, 720);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbResult = ModernTheme.CreateImageBox();
        _trkBrightness = new TrackBar
        {
            Minimum = -255,
            Maximum = 255,
            Value = 0,
            TickFrequency = 51,
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = 36
        };

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18, 16, 18, 14),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var toolbarStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };

        var rowButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 88);
        btnSifirla.Click += (_, _) => ResetBrightness();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 92);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, $"hafta02_odev01_parlaklik_{_trkBrightness.Value}.png", this);

        rowButtons.Controls.Add(btnYukle);
        rowButtons.Controls.Add(btnSifirla);
        rowButtons.Controls.Add(btnKaydet);

        var rowSlider = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(2, 6, 2, 0),
            BackColor = Color.Transparent
        };
        rowSlider.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        rowSlider.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        rowSlider.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblSlider = ModernTheme.CreateFieldLabel("Parlaklık (b: -255 … +255):");

        _trkBrightness.ValueChanged += (_, _) => ApplyBrightness();

        _lblBrightnessVal = new Label
        {
            Text = "0",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = false,
            Width = 56,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(4, 8, 4, 0)
        };

        rowSlider.Controls.Add(lblSlider, 0, 0);
        rowSlider.Controls.Add(_trkBrightness, 1, 0);
        rowSlider.Controls.Add(_lblBrightnessVal, 2, 0);

        toolbarStack.Controls.Add(rowButtons, 0, 0);
        toolbarStack.Controls.Add(rowSlider, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(toolbarStack, "DİNAMİK PARLAKLIK AYARI");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = ModernTheme.Background
        };

        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Parlaklık Uygulanmış Sonuç", _pbResult));

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin ve parlaklık sürgüsünü (-255 ile +255 arası) sürükleyerek anlık sonucu gözlemleyin.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(split, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Shown += (_, _) =>
        {
            if (split.Width > 100) split.SplitterDistance = split.Width / 2;
        };
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ApplyBrightness();
    }

    private void ResetBrightness()
    {
        _trkBrightness.Value = 0;
        ApplyBrightness();
    }

    private void ApplyBrightness()
    {
        int bVal = _trkBrightness.Value;
        _lblBrightnessVal.Text = bVal > 0 ? $"+{bVal}" : bVal.ToString();

        if (_sourceFast is null) return;

        int w = _sourceFast.Width;
        int h = _sourceFast.Height;
        var dst = new FastBitmap(w, h);
        byte[] srcPx = _sourceFast.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            dstPx[i] = (byte)ImageHelper.Clamp(srcPx[i] + bVal);         // B
            dstPx[i + 1] = (byte)ImageHelper.Clamp(srcPx[i + 1] + bVal); // G
            dstPx[i + 2] = (byte)ImageHelper.Clamp(srcPx[i + 2] + bVal); // R
            dstPx[i + 3] = srcPx[i + 3];                                 // A
        }

        ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());
        _lblInfo.Text = $"Boyut: {w} × {h} px  ·  Parlaklık Değişimi: {_lblBrightnessVal.Text}  ·  Formül: Clamp(R+b, G+b, B+b)";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
    }
}
