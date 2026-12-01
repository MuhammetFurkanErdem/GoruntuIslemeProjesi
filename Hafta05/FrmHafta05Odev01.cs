using System.Diagnostics;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev01 : Form
{
    private static readonly string[] CategoryNames =
    [
        "1) İnsan Yüzü / Saç",
        "2) Tekrar Eden Çizgiler / Izgara",
        "3) Manzara",
        "4) Tuz-Biber Gürültülü Resim"
    ];

    private readonly FastBitmap?[] _slotImages = new FastBitmap?[4];
    private int _activeSlot;

    private readonly ComboBox _cmbCategory;
    private readonly ComboBox _cmbKernelSize;
    private readonly ComboBox _cmbSaveTarget;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbMean;
    private readonly PictureBox _pbMedian;
    private readonly PictureBox _pbGaussian;
    private readonly Label _lblMeanTitle;
    private readonly Label _lblMedianTitle;
    private readonly Label _lblGaussTitle;
    private readonly Label _lblInfo;

    public FrmHafta05Odev01()
    {
        Text = "Hafta 5 — Ödev 1: 4 Resimde Mean, Median ve Gauss Karşılaştırması (3×3 – 9×9)";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbMean = ModernTheme.CreateImageBox();
        _pbMedian = ModernTheme.CreateImageBox();
        _pbGaussian = ModernTheme.CreateImageBox();

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 12, 16, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        _cmbCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Margin = new Padding(0, 5, 10, 4) };
        _cmbCategory.Items.AddRange(CategoryNames);
        _cmbCategory.SelectedIndex = 0;
        _cmbCategory.SelectedIndexChanged += (_, _) => OnCategoryChanged();

        var btnYukle = ModernTheme.CreateButton("Slota Resim Yükle", ModernButtonVariant.Primary, width: 138);
        btnYukle.Click += (_, _) => LoadImageToActiveSlot();

        var btnGenGrid = ModernTheme.CreateButton("Örnek Izgara Üret", ModernButtonVariant.Secondary, width: 135);
        btnGenGrid.Click += (_, _) => GeneratePatternGridToSlot();

        var btnSaltPepper = ModernTheme.CreateButton("Tuz-Biber Gürültüsü Ekle", ModernButtonVariant.Secondary, width: 175);
        btnSaltPepper.Click += (_, _) => AddSaltPepperNoiseToActive();

        _cmbKernelSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 78, Margin = new Padding(0, 5, 10, 4) };
        _cmbKernelSize.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9" });
        _cmbKernelSize.SelectedIndex = 1; // 5x5
        _cmbKernelSize.SelectedIndexChanged += (_, _) => RunFilters();

        var btnUygula = ModernTheme.CreateButton("Karşılaştır", ModernButtonVariant.Accent, width: 100);
        btnUygula.Click += (_, _) => RunFilters();

        _cmbSaveTarget = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96, Margin = new Padding(0, 5, 6, 4) };
        _cmbSaveTarget.Items.AddRange(new object[] { "Mean", "Median", "Gauss" });
        _cmbSaveTarget.SelectedIndex = 1;

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 82);
        btnKaydet.Click += (_, _) => SaveSelected();

        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Kategori:"));
        flowTop.Controls.Add(_cmbCategory);
        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnGenGrid);
        flowTop.Controls.Add(btnSaltPepper);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Matris:"));
        flowTop.Controls.Add(_cmbKernelSize);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(_cmbSaveTarget);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "4 KATEGORİLİ MEAN / MEDIAN / GAUSS PERFORMANS VE KALİTE KARŞILAŞTIRMASI");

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
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Ortalama (Mean) Filtresi", _pbMean, out _lblMeanTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Orta Değer (Median) Filtresi", _pbMedian, out _lblMedianTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Gauss Yumuşatma Filtresi", _pbGaussian, out _lblGaussTitle), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Her kategori slotuna resim yükleyin (veya örnek ızgara / tuz-biber gürültüsü üretin) ve 3×3–9×9 matrislerle karşılaştırın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetSelectedKernelSize() => _cmbKernelSize.SelectedIndex switch
    {
        0 => 3,
        1 => 5,
        2 => 7,
        _ => 9
    };

    private void OnCategoryChanged()
    {
        _activeSlot = _cmbCategory.SelectedIndex;
        FastBitmap? active = _slotImages[_activeSlot];
        if (active is null)
        {
            ImageHelper.SetPictureBoxImage(_pbOriginal, null);
            ImageHelper.SetPictureBoxImage(_pbMean, null);
            ImageHelper.SetPictureBoxImage(_pbMedian, null);
            ImageHelper.SetPictureBoxImage(_pbGaussian, null);
            _lblInfo.Text = $"{CategoryNames[_activeSlot]} slotu boş. 'Slota Resim Yükle' ile görsel ekleyin.";
        }
        else
        {
            ImageHelper.SetPictureBoxImage(_pbOriginal, active.ToBitmap());
            RunFilters();
        }
    }

    private void LoadImageToActiveSlot()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _slotImages[_activeSlot] = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _slotImages[_activeSlot]!.ToBitmap());
        RunFilters();
    }

    private void GeneratePatternGridToSlot()
    {
        const int size = 360;
        var fb = new FastBitmap(size, size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool vLine = (x % 12) < 3;
                bool hLine = (y % 12) < 3;
                bool diag = ((x + y) % 24) < 3;
                byte v = (vLine || hLine) ? (byte)25 : diag ? (byte)135 : (byte)242;
                fb.SetPixel(x, y, v, v, v);
            }
        }

        _cmbCategory.SelectedIndex = 1; // Izgara slotu
        _activeSlot = 1;
        _slotImages[1] = fb;
        ImageHelper.SetPictureBoxImage(_pbOriginal, fb.ToBitmap());
        RunFilters();
    }

    private void AddSaltPepperNoiseToActive()
    {
        FastBitmap? src = _slotImages[_activeSlot] ?? _slotImages.FirstOrDefault(s => s is not null);
        if (src is null)
        {
            MessageBox.Show(this, "Önce herhangi bir slota resim yükleyin veya örnek ızgara üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        FastBitmap noisy = src.Clone();
        var rng = new Random(42);
        int w = noisy.Width;
        int h = noisy.Height;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double r = rng.NextDouble();
                if (r < 0.04) noisy.SetPixel(x, y, 255, 255, 255);      // Tuz (Salt)
                else if (r < 0.08) noisy.SetPixel(x, y, 0, 0, 0);       // Biber (Pepper)
            }
        }

        _cmbCategory.SelectedIndex = 3; // Tuz-Biber slotu
        _activeSlot = 3;
        _slotImages[3] = noisy;
        ImageHelper.SetPictureBoxImage(_pbOriginal, noisy.ToBitmap());
        RunFilters();
    }

    private void RunFilters()
    {
        FastBitmap? src = _slotImages[_activeSlot];
        if (src is null) return;

        int k = GetSelectedKernelSize();
        double sigma = k / 3.0;
        Cursor = Cursors.WaitCursor;
        try
        {
            var sw = Stopwatch.StartNew();
            FastBitmap mean = FilterHelper.ApplyMean(src, k);
            long tMean = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap median = FilterHelper.ApplyMedian(src, k);
            long tMedian = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap gauss = FilterHelper.ApplyGaussian(src, k, sigma);
            long tGauss = sw.ElapsedMilliseconds;

            ImageHelper.SetPictureBoxImage(_pbMean, mean.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbMedian, median.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbGaussian, gauss.ToBitmap());

            _lblMeanTitle.Text = $"Ortalama (Mean {k}×{k}) — {tMean} ms";
            _lblMedianTitle.Text = $"Orta Değer (Median {k}×{k}) — {tMedian} ms";
            _lblGaussTitle.Text = $"Gauss ({k}×{k}, σ={sigma:0.##}) — {tGauss} ms";

            _lblInfo.Text = $"{CategoryNames[_activeSlot]} ({src.Width}×{src.Height})  ·  Süreler → Mean: {tMean} ms, Median: {tMedian} ms, Gauss: {tGauss} ms";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void SaveSelected()
    {
        (Image? img, string name) = _cmbSaveTarget.SelectedIndex switch
        {
            0 => (_pbMean.Image, $"hafta05_odev01_mean_{GetSelectedKernelSize()}x{GetSelectedKernelSize()}.png"),
            1 => (_pbMedian.Image, $"hafta05_odev01_median_{GetSelectedKernelSize()}x{GetSelectedKernelSize()}.png"),
            _ => (_pbGaussian.Image, $"hafta05_odev01_gauss_{GetSelectedKernelSize()}x{GetSelectedKernelSize()}.png")
        };
        ImageHelper.SaveImageDialog(img, name, this);
    }

    private void DisposeImages()
    {
        Array.Clear(_slotImages);
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbMean, null);
        ImageHelper.SetPictureBoxImage(_pbMedian, null);
        ImageHelper.SetPictureBoxImage(_pbGaussian, null);
    }
}
