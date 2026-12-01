using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta06;

public sealed class FrmHafta06Odev01 : Form
{
    private FastBitmap? _sourceFast;
    private readonly TabControl _tabControl;
    private readonly RadioButton _rbMean;
    private readonly RadioButton _rbMedian;
    private readonly RadioButton _rbGauss;
    private readonly ComboBox _cmbKernel;
    private readonly TrackBar _trkK;
    private readonly Label _lblKVal;

    // Sekme 1: 4 Aşama
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbBlurred;
    private readonly PictureBox _pbEdge;
    private readonly PictureBox _pbSharp;

    // Sekme 2: 3 Yöntem Kıyaslama
    private readonly PictureBox _pbCmpOrig;
    private readonly PictureBox _pbCmpMean;
    private readonly PictureBox _pbCmpMedian;
    private readonly PictureBox _pbCmpGauss;

    private readonly Label _lblInfo;

    public FrmHafta06Odev01()
    {
        Text = "Hafta 6 — Ödev 1: Mean, Median ve Gauss ile Unsharp Masking Netleştirme";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbBlurred = ModernTheme.CreateImageBox();
        _pbEdge = ModernTheme.CreateImageBox();
        _pbSharp = ModernTheme.CreateImageBox();

        _pbCmpOrig = ModernTheme.CreateImageBox();
        _pbCmpMean = ModernTheme.CreateImageBox();
        _pbCmpMedian = ModernTheme.CreateImageBox();
        _pbCmpGauss = ModernTheme.CreateImageBox();
        _tabControl = new TabControl { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 6) };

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _rbMean = new RadioButton { Text = "Mean", AutoSize = true, Checked = true, Margin = new Padding(4, 8, 8, 4) };
        _rbMedian = new RadioButton { Text = "Median", AutoSize = true, Margin = new Padding(0, 8, 8, 4) };
        _rbGauss = new RadioButton { Text = "Gauss", AutoSize = true, Margin = new Padding(0, 8, 14, 4) };

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 78, Margin = new Padding(0, 5, 12, 4) };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9" });
        _cmbKernel.SelectedIndex = 1; // 5x5

        _trkK = new TrackBar { Minimum = 2, Maximum = 30, Value = 10, TickFrequency = 4, Width = 135, AutoSize = false, Height = 28 };
        _lblKVal = new Label { Text = "k = 1.0", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 7, 10, 0) };
        _trkK.ValueChanged += (_, _) => _lblKVal.Text = $"k = {_trkK.Value / 10.0:0.0}";

        var btnUygula = ModernTheme.CreateButton("Netleştir", ModernButtonVariant.Accent, width: 96);
        btnUygula.Click += (_, _) => RunUnsharp();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbSharp.Image, "hafta06_odev01_unsharp.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Bulanıklaştırma:"));
        flowTop.Controls.Add(_rbMean);
        flowTop.Controls.Add(_rbMedian);
        flowTop.Controls.Add(_rbGauss);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Matris:"));
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Ölçek (k):"));
        flowTop.Controls.Add(_trkK);
        flowTop.Controls.Add(_lblKVal);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "UNSHARP MASKING — Kenar = Orijinal − Bulanık  |  Net = Orijinal + k × Kenar");

        // Sekme 1: 4 Aşama
        var tabStages = new TabPage("1) 4 Aşama Görünümü (Orijinal · Bulanık · Kenar · Net)") { Padding = new Padding(8), BackColor = ModernTheme.Background };
        var gridStages = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        gridStages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridStages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridStages.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        gridStages.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        gridStages.Controls.Add(ModernTheme.CreateImageCard("1) Orijinal Görüntü", _pbOriginal), 0, 0);
        gridStages.Controls.Add(ModernTheme.CreateImageCard("2) Bulanık Görüntü (Low-Pass)", _pbBlurred), 1, 0);
        gridStages.Controls.Add(ModernTheme.CreateImageCard("3) Kenar Görüntüsü (High-Pass: |Orijinal − Bulanık| × 2)", _pbEdge), 0, 1);
        gridStages.Controls.Add(ModernTheme.CreateImageCard("4) Netleştirilmiş Sonuç (Orijinal + k · Kenar)", _pbSharp), 1, 1);
        tabStages.Controls.Add(gridStages);

        // Sekme 2: 3 Yöntem Yan Yana Kıyaslama
        var tabCmp = new TabPage("2) Mean vs Median vs Gauss Netleştirme Kıyaslama") { Padding = new Padding(8), BackColor = ModernTheme.Background };
        var gridCmp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        gridCmp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridCmp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridCmp.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        gridCmp.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        gridCmp.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbCmpOrig), 0, 0);
        gridCmp.Controls.Add(ModernTheme.CreateImageCard("Mean Tabanlı Netleştirme", _pbCmpMean), 1, 0);
        gridCmp.Controls.Add(ModernTheme.CreateImageCard("Median Tabanlı Netleştirme", _pbCmpMedian), 0, 1);
        gridCmp.Controls.Add(ModernTheme.CreateImageCard("Gauss Tabanlı Netleştirme", _pbCmpGauss), 1, 1);
        tabCmp.Controls.Add(gridCmp);

        _tabControl.TabPages.Add(tabStages);
        _tabControl.TabPages.Add(tabCmp);
        _tabControl.SelectedIndexChanged += (_, _) =>
        {
            if (_tabControl.SelectedIndex == 1 && _sourceFast is not null) RunAllThreeCompare();
        };

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, bulanıklaştırma algoritması (Mean/Median/Gauss), matris boyutu ve k katsayısını seçip netleştirin.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetKernelSize() => (_cmbKernel.SelectedIndex * 2) + 3;

    private BlurAlgorithm GetBlurMethod() =>
        _rbMedian.Checked ? BlurAlgorithm.Median :
        _rbGauss.Checked ? BlurAlgorithm.Gaussian : BlurAlgorithm.Mean;

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbCmpOrig, _sourceFast.ToBitmap());
        RunUnsharp();
    }

    private void RunUnsharp()
    {
        if (_sourceFast is null) return;

        int kSize = GetKernelSize();
        double kFactor = _trkK.Value / 10.0;
        BlurAlgorithm algo = GetBlurMethod();

        Cursor = Cursors.WaitCursor;
        try
        {
            UnsharpResult res = FilterHelper.ApplyUnsharpMask(
                _sourceFast, algo, kSize, kFactor, kSize / 3.0, NormalizationMode.SmartEndpointPreserve);

            ImageHelper.SetPictureBoxImage(_pbBlurred, res.Blurred.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbEdge, res.Edge.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbSharp, res.Sharpened.ToBitmap());

            _lblInfo.Text = $"Unsharp Masking ({algo} {kSize}×{kSize}, k={kFactor:0.0})  ·  Ham Aralık: [{res.Stats.GlobalRawMin}, {res.Stats.GlobalRawMax}]";

            if (_tabControl.SelectedIndex == 1) RunAllThreeCompare();
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void RunAllThreeCompare()
    {
        if (_sourceFast is null) return;

        int kSize = GetKernelSize();
        double kFactor = _trkK.Value / 10.0;

        Cursor = Cursors.WaitCursor;
        try
        {
            ImageHelper.SetPictureBoxImage(_pbCmpMean, FilterHelper.ApplyUnsharpMask(_sourceFast, BlurAlgorithm.Mean, kSize, kFactor, kSize / 3.0, NormalizationMode.SmartEndpointPreserve).Sharpened.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbCmpMedian, FilterHelper.ApplyUnsharpMask(_sourceFast, BlurAlgorithm.Median, kSize, kFactor, kSize / 3.0, NormalizationMode.SmartEndpointPreserve).Sharpened.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbCmpGauss, FilterHelper.ApplyUnsharpMask(_sourceFast, BlurAlgorithm.Gaussian, kSize, kFactor, kSize / 3.0, NormalizationMode.SmartEndpointPreserve).Sharpened.ToBitmap());
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbBlurred, null);
        ImageHelper.SetPictureBoxImage(_pbEdge, null);
        ImageHelper.SetPictureBoxImage(_pbSharp, null);
        ImageHelper.SetPictureBoxImage(_pbCmpOrig, null);
        ImageHelper.SetPictureBoxImage(_pbCmpMean, null);
        ImageHelper.SetPictureBoxImage(_pbCmpMedian, null);
        ImageHelper.SetPictureBoxImage(_pbCmpGauss, null);
    }
}
