using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev04 : Form
{
    private FastBitmap? _sourceFast;
    private readonly TabControl _tabControl;
    private readonly ComboBox _cmbKernel;
    private readonly NumericUpDown _nudSigma;
    private readonly TrackBar _trkSigma;
    private readonly CheckBox _chkShowIntScale;
    private readonly DataGridView _dgvKernel;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly PictureBox[] _compareBoxes = new PictureBox[4];
    private readonly Label _lblInfo;
    private bool _syncing;

    private static readonly double[] CompareSigmas = [0.5, 1.0, 2.0, 4.0];

    public FrmHafta05Odev04()
    {
        Text = "Hafta 5 — Ödev 4: Gauss Standart Sapma (σ) Etkisi Analizi";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbResult = ModernTheme.CreateImageBox();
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

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 84, Margin = new Padding(0, 5, 12, 4) };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9", "11×11" });
        _cmbKernel.SelectedIndex = 1; // 5x5
        _cmbKernel.SelectedIndexChanged += (_, _) => UpdateKernelAndApply();

        _trkSigma = new TrackBar { Minimum = 5, Maximum = 50, Value = 10, TickFrequency = 5, Width = 140, AutoSize = false, Height = 30, Margin = new Padding(0, 4, 6, 0) };
        _nudSigma = new NumericUpDown { DecimalPlaces = 1, Increment = 0.1m, Minimum = 0.5m, Maximum = 5.0m, Value = 1.0m, Width = 66, Font = ModernTheme.FontMono, Margin = new Padding(0, 5, 10, 4) };

        _trkSigma.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            _nudSigma.Value = _trkSigma.Value / 10.0m;
            _syncing = false;
            UpdateKernelAndApply();
        };
        _nudSigma.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            _trkSigma.Value = (int)Math.Round(_nudSigma.Value * 10m);
            _syncing = false;
            UpdateKernelAndApply();
        };

        _chkShowIntScale = new CheckBox { Text = "Tamsayı Ölçekli Matris (Slayt 37)", AutoSize = true, Checked = true, Margin = new Padding(4, 8, 10, 4) };
        _chkShowIntScale.CheckedChanged += (_, _) => PopulateKernelGrid();

        var btnCompare = ModernTheme.CreateButton("4 σ Karşılaştır", ModernButtonVariant.Accent, width: 126);
        btnCompare.Click += (_, _) => { _tabControl.SelectedIndex = 1; Run4SigmaCompare(); };

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, $"hafta05_odev04_gauss_sigma{_nudSigma.Value:0.0}.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Çekirdek:"));
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("σ (0.5–5.0):"));
        flowTop.Controls.Add(_trkSigma);
        flowTop.Controls.Add(_nudSigma);
        flowTop.Controls.Add(_chkShowIntScale);
        flowTop.Controls.Add(btnCompare);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "DİNAMİK GAUSS ÇEKİRDEĞİ — G(x,y) = 1/(2πσ²) · exp(-(x²+y²)/(2σ²))");

        // Sekme 1: Tekli İnceleme + Dinamik Gauss Ağırlık Matrisi Tablosu
        var tabSingle = new TabPage("1) Dinamik σ Ayarı ve Gauss Ağırlık Matrisi") { Padding = new Padding(8), BackColor = ModernTheme.Background };
        var singleGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        singleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
        singleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
        singleGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));

        var matCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var matStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        matStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        matStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblMatTitle = new Label { Text = "Hesaplanan Dinamik Gauss Çekirdek Matrisi", Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, AutoSize = true, Padding = new Padding(2, 0, 0, 8) };
        _dgvKernel = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ColumnHeadersVisible = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Consolas", 8.5F) }
        };

        matStack.Controls.Add(lblMatTitle, 0, 0);
        matStack.Controls.Add(_dgvKernel, 0, 1);
        matCard.Controls.Add(matStack);

        singleGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        singleGrid.Controls.Add(ModernTheme.CreateImageCard("Gauss Sonucu", _pbResult), 1, 0);
        singleGrid.Controls.Add(matCard, 2, 0);
        tabSingle.Controls.Add(singleGrid);

        // Sekme 2: 4 σ (0.5, 1.0, 2.0, 4.0) Yan Yana Karşılaştırma
        var tabCompare = new TabPage("2) 4 Farklı σ Karşılaştırması (0.5 · 1.0 · 2.0 · 4.0)") { Padding = new Padding(8), BackColor = ModernTheme.Background };
        var cmpGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        cmpGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        cmpGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        cmpGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        cmpGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        for (int i = 0; i < 4; i++)
        {
            _compareBoxes[i] = ModernTheme.CreateImageBox();
            cmpGrid.Controls.Add(ModernTheme.CreateImageCard($"Gauss σ = {CompareSigmas[i]:0.0}", _compareBoxes[i]), i % 2, i / 2);
        }
        tabCompare.Controls.Add(cmpGrid);

        _tabControl.TabPages.Add(tabSingle);
        _tabControl.TabPages.Add(tabCompare);
        _tabControl.SelectedIndexChanged += (_, _) =>
        {
            if (_tabControl.SelectedIndex == 1 && _sourceFast is not null) Run4SigmaCompare();
        };

        _lblInfo = ModernTheme.CreateStatusLabel("σ (standart sapma) büyüdükçe Gauss çan eğrisi yayvanlaşır ve bulanıklaştırma artar.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Load += (_, _) => PopulateKernelGrid();
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetKernelSize() => (_cmbKernel.SelectedIndex * 2) + 3; // 3, 5, 7, 9, 11

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        UpdateKernelAndApply();
    }

    private void PopulateKernelGrid()
    {
        int size = GetKernelSize();
        double sigma = (double)_nudSigma.Value;

        _dgvKernel.Rows.Clear();
        _dgvKernel.Columns.Clear();
        for (int c = 0; c < size; c++) _dgvKernel.Columns.Add($"c{c}", "");

        if (_chkShowIntScale.Checked)
        {
            int[,] intMat = FilterHelper.GenerateIntegerGaussianKernel(size, sigma);
            int sum = 0;
            for (int r = 0; r < size; r++)
            {
                object[] vals = new object[size];
                for (int c = 0; c < size; c++)
                {
                    vals[c] = intMat[r, c];
                    sum += intMat[r, c];
                }
                _dgvKernel.Rows.Add(vals);
            }
            _lblInfo.Text = $"Çekirdek: {size}×{size} · σ = {sigma:0.0} · Tamsayı Matris Toplamı = {sum}";
        }
        else
        {
            double[,] normMat = FilterHelper.GenerateGaussianKernel(size, sigma);
            for (int r = 0; r < size; r++)
            {
                object[] vals = new object[size];
                for (int c = 0; c < size; c++) vals[c] = normMat[r, c].ToString("0.000");
                _dgvKernel.Rows.Add(vals);
            }
            _lblInfo.Text = $"Çekirdek: {size}×{size} · σ = {sigma:0.0} · Normalize Toplam = 1.000";
        }
    }

    private void UpdateKernelAndApply()
    {
        PopulateKernelGrid();
        if (_sourceFast is null) return;

        int size = GetKernelSize();
        double sigma = (double)_nudSigma.Value;
        FastBitmap res = FilterHelper.ApplyGaussian(_sourceFast, size, sigma);
        ImageHelper.SetPictureBoxImage(_pbResult, res.ToBitmap());

        if (_tabControl.SelectedIndex == 1) Run4SigmaCompare();
    }

    private void Run4SigmaCompare()
    {
        if (_sourceFast is null) return;
        int size = GetKernelSize();
        Cursor = Cursors.WaitCursor;
        try
        {
            for (int i = 0; i < 4; i++)
            {
                FastBitmap res = FilterHelper.ApplyGaussian(_sourceFast, size, CompareSigmas[i]);
                ImageHelper.SetPictureBoxImage(_compareBoxes[i], res.ToBitmap());
            }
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
        ImageHelper.SetPictureBoxImage(_pbResult, null);
        for (int i = 0; i < 4; i++) ImageHelper.SetPictureBoxImage(_compareBoxes[i], null);
    }
}
