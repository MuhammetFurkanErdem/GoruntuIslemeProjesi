using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev07 : Form
{
    private FastBitmap? _sourceFast;
    private int[] _rHist = new int[256];
    private int[] _gHist = new int[256];
    private int[] _bHist = new int[256];

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbCombined;
    private readonly PictureBox _pbHistR;
    private readonly PictureBox _pbHistG;
    private readonly PictureBox _pbHistB;

    private readonly Label _lblStatR;
    private readonly Label _lblStatG;
    private readonly Label _lblStatB;
    private readonly ComboBox _cmbChannelList;
    private readonly ListBox _lstValues;
    private readonly Label _lblInfo;

    public FrmHafta02Odev07()
    {
        Text = "Hafta 2 — Ödev 7: Renkli Resimlerde R, G, B Kanal Histogramları";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbCombined = ModernTheme.CreateImageBox();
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

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnKaydet = ModernTheme.CreateButton("Birleşik Histogramı Kaydet", ModernButtonVariant.Secondary, width: 195);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCombined.Image, "hafta02_odev07_rgb_histogram.png", this);

        var btnSifirla = ModernTheme.CreateButton("Temizle", ModernButtonVariant.Secondary, width: 88);
        btnSifirla.Click += (_, _) => ClearAll();

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(btnSifirla);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "RGB KANAL HİSTOGRAMLARI VE İSTATİSTİKLER");

        // Ana içerik: Sol (%78) grafikler + resim, Sağ (%22) 0-255 döküm ListBox
        var bodySplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 78F));
        bodySplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));

        var leftGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        leftGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        leftGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        var topRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        topRow.Controls.Add(ModernTheme.CreateImageCard("Orijinal Renkli Görüntü", _pbOriginal), 0, 0);
        topRow.Controls.Add(ModernTheme.CreateImageCard("Birleşik RGB Histogramı", _pbCombined), 1, 0);

        var bottomRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        bottomRow.Controls.Add(BuildStatHistCard("Kırmızı (R) Histogram", _pbHistR, Color.FromArgb(220, 38, 38), out _lblStatR), 0, 0);
        bottomRow.Controls.Add(BuildStatHistCard("Yeşil (G) Histogram", _pbHistG, Color.FromArgb(22, 163, 74), out _lblStatG), 1, 0);
        bottomRow.Controls.Add(BuildStatHistCard("Mavi (B) Histogram", _pbHistB, Color.FromArgb(37, 99, 235), out _lblStatB), 2, 0);

        leftGrid.Controls.Add(topRow, 0, 0);
        leftGrid.Controls.Add(bottomRow, 0, 1);

        // Sağ Döküm Kartı
        var rightCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(6),
            BorderRadius = 10
        };
        var rightStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblDump = new Label
        {
            Text = "Kanal 0–255 Dökümü",
            Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            Padding = new Padding(2, 0, 0, 6)
        };

        _cmbChannelList = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 8)
        };
        _cmbChannelList.Items.AddRange(new object[] { "Kırmızı (R)", "Yeşil (G)", "Mavi (B)" });
        _cmbChannelList.SelectedIndex = 0;
        _cmbChannelList.SelectedIndexChanged += (_, _) => PopulateListBox();

        _lstValues = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9F),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false
        };

        rightStack.Controls.Add(lblDump, 0, 0);
        rightStack.Controls.Add(_cmbChannelList, 0, 1);
        rightStack.Controls.Add(_lstValues, 0, 2);
        rightCard.Controls.Add(rightStack);

        bodySplit.Controls.Add(leftGrid, 0, 0);
        bodySplit.Controls.Add(rightCard, 1, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Renkli bir görüntü yükleyin; R, G, B ayrı histogramları, birleşik RGB histogramı ve kanal istatistikleri hesaplanacaktır.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodySplit, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => ClearAll();
    }

    private static Panel BuildStatHistCard(string title, PictureBox pb, Color accent, out Label statLabel)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        statLabel = new Label
        {
            Text = "Min:- Max:- Ort:- Maks.Piks:-",
            Font = new Font("Consolas", 8.25F, FontStyle.Bold),
            ForeColor = accent,
            AutoSize = true,
            Padding = new Padding(8, 2, 4, 2)
        };

        panel.Controls.Add(ModernTheme.CreateImageCard(title, pb), 0, 0);
        panel.Controls.Add(statLabel, 0, 1);
        return panel;
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        _rHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Red);
        _gHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Green);
        _bHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Blue);

        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbCombined, HistogramHelper.DrawCombinedRgbHistogram(_rHist, _gHist, _bHist, 480, 220));
        ImageHelper.SetPictureBoxImage(_pbHistR, HistogramHelper.DrawHistogram(_rHist, 340, 180, HistogramChannel.Red));
        ImageHelper.SetPictureBoxImage(_pbHistG, HistogramHelper.DrawHistogram(_gHist, 340, 180, HistogramChannel.Green));
        ImageHelper.SetPictureBoxImage(_pbHistB, HistogramHelper.DrawHistogram(_bHist, 340, 180, HistogramChannel.Blue));

        var rS = HistogramHelper.ComputeStats(_rHist);
        var gS = HistogramHelper.ComputeStats(_gHist);
        var bS = HistogramHelper.ComputeStats(_bHist);

        _lblStatR.Text = $"Min:{rS.Min} Max:{rS.Max} Ort:{rS.Mean:0.0} Maks:{rS.MaxCount}";
        _lblStatG.Text = $"Min:{gS.Min} Max:{gS.Max} Ort:{gS.Mean:0.0} Maks:{gS.MaxCount}";
        _lblStatB.Text = $"Min:{bS.Min} Max:{bS.Max} Ort:{bS.Mean:0.0} Maks:{bS.MaxCount}";

        PopulateListBox();
        _lblInfo.Text = $"Boyut: {_sourceFast.Width} × {_sourceFast.Height} px  ·  Toplam Piksel: {rS.TotalPixels:N0}";
    }

    private void PopulateListBox()
    {
        int[] hist = _cmbChannelList.SelectedIndex switch
        {
            0 => _rHist,
            1 => _gHist,
            _ => _bHist
        };

        string prefix = _cmbChannelList.SelectedIndex switch { 0 => "R", 1 => "G", _ => "B" };

        _lstValues.BeginUpdate();
        try
        {
            _lstValues.Items.Clear();
            for (int i = 0; i < 256; i++)
            {
                _lstValues.Items.Add($"{prefix}[{i,3}] = {hist[i]}");
            }
        }
        finally
        {
            _lstValues.EndUpdate();
        }
    }

    private void ClearAll()
    {
        _sourceFast = null;
        _rHist = new int[256];
        _gHist = new int[256];
        _bHist = new int[256];
        _lstValues.Items.Clear();
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbCombined, null);
        ImageHelper.SetPictureBoxImage(_pbHistR, null);
        ImageHelper.SetPictureBoxImage(_pbHistG, null);
        ImageHelper.SetPictureBoxImage(_pbHistB, null);
        _lblStatR.Text = "Min:- Max:- Ort:- Maks:-";
        _lblStatG.Text = "Min:- Max:- Ort:- Maks:-";
        _lblStatB.Text = "Min:- Max:- Ort:- Maks:-";
    }
}
