using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta06;

public sealed class FrmHafta06Odev02 : Form
{
    private static readonly int[] MatrixSizes = [3, 5, 7, 9, 11];

    private FastBitmap? _inputFast;
    private readonly PictureBox _pbInput;
    private readonly PictureBox[] _resultBoxes = new PictureBox[5];
    private readonly ComboBox _cmbBlurType;
    private readonly TrackBar _trkK;
    private readonly Label _lblK;
    private readonly ComboBox _cmbSaveSize;
    private readonly Label _lblInfo;

    public FrmHafta06Odev02()
    {
        Text = "Hafta 6 — Ödev 2: Bulanık Resimde Matris Boyutunu Aşama Aşama Artırarak Netleştirme (3×3 – 11×11)";
        Size = new Size(1300, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbInput = ModernTheme.CreateImageBox();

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

        var btnPreBlur = ModernTheme.CreateButton("Önce Resmi Bulanıklaştır (Test)", ModernButtonVariant.Secondary, width: 210);
        btnPreBlur.Click += (_, _) => PreBlurInput();

        _cmbBlurType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96, Margin = new Padding(0, 5, 10, 4) };
        _cmbBlurType.Items.AddRange(new object[] { "Mean", "Gauss" });
        _cmbBlurType.SelectedIndex = 0;

        _trkK = new TrackBar { Minimum = 4, Maximum = 25, Value = 12, TickFrequency = 3, Width = 120, AutoSize = false, Height = 28 };
        _lblK = new Label { Text = "k=1.2", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 7, 10, 0) };
        _trkK.ValueChanged += (_, _) => _lblK.Text = $"k={_trkK.Value / 10.0:0.0}";

        var btnCalistir = ModernTheme.CreateButton("Tüm Boyutları Hesapla (3–11)", ModernButtonVariant.Accent, width: 205);
        btnCalistir.Click += (_, _) => RunAllSizes();

        _cmbSaveSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80, Margin = new Padding(0, 5, 6, 4) };
        foreach (int s in MatrixSizes) _cmbSaveSize.Items.Add($"{s}×{s}");
        _cmbSaveSize.SelectedIndex = 3; // 9x9

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 82);
        btnKaydet.Click += (_, _) =>
        {
            int idx = _cmbSaveSize.SelectedIndex;
            ImageHelper.SaveImageDialog(_resultBoxes[idx].Image, $"hafta06_odev02_net_{MatrixSizes[idx]}x{MatrixSizes[idx]}.png", this);
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnPreBlur);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Yöntem:"));
        flowTop.Controls.Add(_cmbBlurType);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("k:"));
        flowTop.Controls.Add(_trkK);
        flowTop.Controls.Add(_lblK);
        flowTop.Controls.Add(btnCalistir);
        flowTop.Controls.Add(_cmbSaveSize);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "AŞAMA AŞAMA MATRİS BÜYÜTME İLE NETLEŞTİRME (3×3 · 5×5 · 7×7 · 9×9 · 11×11)");

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Giriş (Bulanık) Görüntü", _pbInput), 0, 0);

        for (int i = 0; i < MatrixSizes.Length; i++)
        {
            _resultBoxes[i] = ModernTheme.CreateImageBox();
            int pos = i + 1;
            grid.Controls.Add(ModernTheme.CreateImageCard($"Netleştirilmiş ({MatrixSizes[i]}×{MatrixSizes[i]})", _resultBoxes[i]), pos % 3, pos / 3);
        }

        _lblInfo = ModernTheme.CreateStatusLabel("Bulanık bir resim yükleyin (veya 'Önce Resmi Bulanıklaştır'a basın); 3×3'ten 11×11'e matris büyümesinin netliğe etkisini karşılaştırın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _inputFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbInput, _inputFast.ToBitmap());
        RunAllSizes();
    }

    private void PreBlurInput()
    {
        if (_inputFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            _inputFast = FilterHelper.ApplyGaussian(_inputFast, 7, 2.2);
            ImageHelper.SetPictureBoxImage(_pbInput, _inputFast.ToBitmap());
            RunAllSizes();
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void RunAllSizes()
    {
        if (_inputFast is null) return;

        BlurAlgorithm algo = _cmbBlurType.SelectedIndex == 0 ? BlurAlgorithm.Mean : BlurAlgorithm.Gaussian;
        double kFactor = _trkK.Value / 10.0;

        Cursor = Cursors.WaitCursor;
        try
        {
            for (int i = 0; i < MatrixSizes.Length; i++)
            {
                int sz = MatrixSizes[i];
                UnsharpResult res = FilterHelper.ApplyUnsharpMask(_inputFast, algo, sz, kFactor, sz / 3.0, NormalizationMode.SmartEndpointPreserve);
                ImageHelper.SetPictureBoxImage(_resultBoxes[i], res.Sharpened.ToBitmap());
            }
            _lblInfo.Text = $"Tamamlandı: {algo} yöntemi (k={kFactor:0.0}) ile 3×3, 5×5, 7×7, 9×9 ve 11×11 matris boyutları yan yana hesaplandı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DisposeImages()
    {
        _inputFast = null;
        ImageHelper.SetPictureBoxImage(_pbInput, null);
        for (int i = 0; i < _resultBoxes.Length; i++) ImageHelper.SetPictureBoxImage(_resultBoxes[i], null);
    }
}
