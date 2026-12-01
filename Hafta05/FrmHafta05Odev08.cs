using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev08 : Form
{
    private FastBitmap? _sourceFast;
    private readonly ComboBox _cmbKernel;
    private readonly DataGridView _dgvPyramid;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbPyramid;
    private readonly PictureBox _pbGaussCompare;
    private readonly Label _lblInfo;

    public FrmHafta05Odev08()
    {
        Text = "Hafta 5 — Ödev 8: Piramit Matrisi ile Bulanıklaştırma";
        Size = new Size(1280, 790);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbPyramid = ModernTheme.CreateImageBox();
        _pbGaussCompare = ModernTheme.CreateImageBox();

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 84, Margin = new Padding(0, 5, 12, 4) };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9" });
        _cmbKernel.SelectedIndex = 2; // 7x7 (halkalar: 1, 3, 5, 7)
        _cmbKernel.SelectedIndexChanged += (_, _) => UpdateMatrixAndApply();

        var btnUygula = ModernTheme.CreateButton("Uygula", ModernButtonVariant.Accent, width: 92);
        btnUygula.Click += (_, _) => UpdateMatrixAndApply();

        var btnKaydet = ModernTheme.CreateButton("Piramit Sonucunu Kaydet", ModernButtonVariant.Secondary, width: 175);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbPyramid.Image, $"hafta05_odev08_piramit_{GetKernelSize()}x{GetKernelSize()}.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Piramit Matris Boyutu:"));
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "PİRAMİT MATRİSİ (DIŞTAN MERKEZE DOĞRUSAL HALKALAR: 1, 3, 5, 7...) VE GAUSS KARŞILAŞTIRMASI");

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
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));

        var matCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var matStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        matStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        matStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblMat = new Label { Text = "Dinamik Piramit Çekirdek Matrisi (Doğrusal Yükselti)", Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, AutoSize = true, Padding = new Padding(2, 0, 0, 6) };
        _dgvPyramid = new DataGridView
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
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Consolas", 9.5F, FontStyle.Bold) }
        };

        matStack.Controls.Add(lblMat, 0, 0);
        matStack.Controls.Add(_dgvPyramid, 0, 1);
        matCard.Controls.Add(matStack);

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Piramit Matrisi ile Bulanıklaştırılmış Sonuç", _pbPyramid), 1, 0);
        grid.Controls.Add(matCard, 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Karşılaştırma: Eş Boyutlu Gauss Filtresi", _pbGaussCompare), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Matris boyutunu seçin; en dış halka 1, iç halkalar 3, 5, 7... şeklinde doğrusal artan piramit matrisi üretilir.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Load += (_, _) => PopulatePyramidTable();
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetKernelSize() => (_cmbKernel.SelectedIndex * 2) + 3;

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        UpdateMatrixAndApply();
    }

    private void PopulatePyramidTable()
    {
        int size = GetKernelSize();
        int[,] mat = FilterHelper.GeneratePyramidKernel(size);
        int sum = 0;

        _dgvPyramid.Rows.Clear();
        _dgvPyramid.Columns.Clear();
        for (int c = 0; c < size; c++) _dgvPyramid.Columns.Add($"c{c}", "");

        for (int r = 0; r < size; r++)
        {
            object[] row = new object[size];
            for (int c = 0; c < size; c++)
            {
                row[c] = mat[r, c];
                sum += mat[r, c];
            }
            _dgvPyramid.Rows.Add(row);
        }

        _lblInfo.Text = $"Piramit Matrisi: {size}×{size} · Merkez Tepe = {mat[size / 2, size / 2]} · Matris Toplamı = {sum}";
    }

    private void UpdateMatrixAndApply()
    {
        PopulatePyramidTable();
        if (_sourceFast is null) return;

        int size = GetKernelSize();
        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap pyr = FilterHelper.ApplyPyramid(_sourceFast, size);
            FastBitmap gau = FilterHelper.ApplyGaussian(_sourceFast, size, size / 3.0);
            ImageHelper.SetPictureBoxImage(_pbPyramid, pyr.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbGaussCompare, gau.ToBitmap());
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
        ImageHelper.SetPictureBoxImage(_pbPyramid, null);
        ImageHelper.SetPictureBoxImage(_pbGaussCompare, null);
    }
}
