using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta06;

public sealed class FrmHafta06Odev03 : Form
{
    private FastBitmap? _sourceFast;

    private readonly ComboBox _cmbMethod;
    private readonly ComboBox _cmbKernel;
    private readonly RadioButton _rbNormClamp;
    private readonly RadioButton _rbNormSmartEndpoint;
    private readonly RadioButton _rbNormOrigRange;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbClamped;
    private readonly PictureBox _pbNormalized;
    private readonly Label _lblNormCardTitle;

    // W6 Slayt 25 tarzı EnBuyuk / EnKucuk R,G,B ve Orijinal Aralık kutuları
    private readonly TextBox _txtMaxR, _txtMaxG, _txtMaxB;
    private readonly TextBox _txtMinR, _txtMinG, _txtMinB;
    private readonly TextBox _txtOrigRange;
    private readonly TextBox _txtTargetRange;
    private readonly Label _lblInfo;

    public FrmHafta06Odev03()
    {
        Text = "Hafta 6 — Ödev 3: Uç Nokta Korumalı Akıllı Normalizasyon ile Netleştirme";
        Size = new Size(1340, 810);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbClamped = ModernTheme.CreateImageBox();
        _pbNormalized = ModernTheme.CreateImageBox();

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

        var btnCompress30230 = ModernTheme.CreateButton("Girişi [30–230] Test Aralığına Çek", ModernButtonVariant.Secondary, width: 225);
        btnCompress30230.Click += (_, _) => CompressSourceTo30_230();

        _cmbMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205, Margin = new Padding(0, 5, 10, 4) };
        _cmbMethod.Items.AddRange(new object[]
        {
            "Konvolüsyon Matrisi (0,-2,11)/3",
            "Kenar Farkı — Mean",
            "Kenar Farkı — Median",
            "Kenar Farkı — Gauss"
        });
        _cmbMethod.SelectedIndex = 0;
        _cmbMethod.SelectedIndexChanged += (_, _) => RunSharpenComparison();

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 74, Margin = new Padding(0, 5, 10, 4) };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7" });
        _cmbKernel.SelectedIndex = 1;
        _cmbKernel.SelectedIndexChanged += (_, _) => RunSharpenComparison();

        var btnUygula = ModernTheme.CreateButton("Hesapla", ModernButtonVariant.Accent, width: 88);
        btnUygula.Click += (_, _) => RunSharpenComparison();

        var btnKaydet = ModernTheme.CreateButton("Normalize Sonucu Kaydet", ModernButtonVariant.Secondary, width: 175);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbNormalized.Image, "hafta06_odev03_akilli_normalizasyon.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnCompress30230);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Yöntem:"));
        flowTop.Controls.Add(_cmbMethod);
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnKaydet);

        // Normalizasyon modu seçimi
        var rowNorm = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(2, 6, 2, 0), BackColor = Color.Transparent };
        _rbNormClamp = new RadioButton { Text = "1) Kırpma (0–255 Clamping)", AutoSize = true, Margin = new Padding(4, 4, 16, 2) };
        _rbNormSmartEndpoint = new RadioButton { Text = "2) Uç Nokta Korumalı (Aşmayan Ucu Koru — Slayt 8)", AutoSize = true, Margin = new Padding(0, 4, 16, 2) };
        _rbNormOrigRange = new RadioButton { Text = "3) Orijinal Resim Aralığına Normalizasyon ([origMin, origMax] — Ödev 3)", AutoSize = true, Checked = true, Margin = new Padding(0, 4, 4, 2) };

        _rbNormClamp.CheckedChanged += (_, _) => RunSharpenComparison();
        _rbNormSmartEndpoint.CheckedChanged += (_, _) => RunSharpenComparison();
        _rbNormOrigRange.CheckedChanged += (_, _) => RunSharpenComparison();

        rowNorm.Controls.Add(ModernTheme.CreateFieldLabel("Normalizasyon Modu:"));
        rowNorm.Controls.Add(_rbNormClamp);
        rowNorm.Controls.Add(_rbNormSmartEndpoint);
        rowNorm.Controls.Add(_rbNormOrigRange);

        var topStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        topStack.Controls.Add(flowTop, 0, 0);
        topStack.Controls.Add(rowNorm, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(topStack, "AKILLI NORMALİZASYON — P_out = (P_in - a) · (d - c) / (b - a) + c");

        // Ana içerik: 3 Resim (%78) + Sağ İstatistik Paneli (%22)
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Kırpılmış Netleştirme (Clamping)", _pbClamped), 1, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Normalize Netleştirme", _pbNormalized, out _lblNormCardTitle), 2, 0);

        // Sağ İstatistik Paneli (W6 Slayt 25)
        var statCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var statGrid = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 9, BackColor = Color.Transparent };
        statGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var lblStatHead = new Label { Text = "HAM SINIR DEĞERLERİ (SLAYT 25)", Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, AutoSize = true, Margin = new Padding(2, 0, 2, 8) };
        statGrid.SetColumnSpan(lblStatHead, 2);
        statGrid.Controls.Add(lblStatHead, 0, 0);

        _txtMaxR = AddStatRow(statGrid, 1, "EnBuyuk R:");
        _txtMaxG = AddStatRow(statGrid, 2, "EnBuyuk G:");
        _txtMaxB = AddStatRow(statGrid, 3, "EnBuyuk B:");
        _txtMinR = AddStatRow(statGrid, 4, "EnKucuk R:");
        _txtMinG = AddStatRow(statGrid, 5, "EnKucuk G:");
        _txtMinB = AddStatRow(statGrid, 6, "EnKucuk B:");
        _txtOrigRange = AddStatRow(statGrid, 7, "Orijinal [Min,Max]:");
        _txtTargetRange = AddStatRow(statGrid, 8, "Hedef [c, d]:");

        statCard.Controls.Add(statGrid);
        bodyGrid.Controls.Add(statCard, 3, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin (isterseniz '[30–230] Test Aralığına Çek' ile saf siyah/beyaz olmayan resimde Ödev 3 etkisini test edin).");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodyGrid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static TextBox AddStatRow(TableLayoutPanel grid, int row, string caption)
    {
        var lbl = new Label { Text = caption, Font = new Font("Segoe UI", 8.5F), ForeColor = ModernTheme.TextSecondary, AutoSize = true, Margin = new Padding(2, 6, 6, 2) };
        var tb = new TextBox { ReadOnly = true, Text = "-", Font = new Font("Consolas", 9F, FontStyle.Bold), Dock = DockStyle.Fill, BackColor = ModernTheme.Background, TextAlign = HorizontalAlignment.Center, Margin = new Padding(0, 2, 0, 4) };
        grid.Controls.Add(lbl, 0, row);
        grid.Controls.Add(tb, 1, row);
        return tb;
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        RunSharpenComparison();
    }

    private void CompressSourceTo30_230()
    {
        if (_sourceFast is null)
        {
            MessageBox.Show(this, "Önce bir resim yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Orijinal resmi 30..230 aralığına sıkıştırarak Ödev 3 senaryosunu hazırla
        var dst = new FastBitmap(_sourceFast.Width, _sourceFast.Height);
        byte[] srcPx = _sourceFast.Pixels;
        byte[] dstPx = dst.Pixels;
        for (int i = 0; i < srcPx.Length; i += 4)
        {
            dstPx[i] = (byte)Math.Round(30 + srcPx[i] * 200.0 / 255.0);
            dstPx[i + 1] = (byte)Math.Round(30 + srcPx[i + 1] * 200.0 / 255.0);
            dstPx[i + 2] = (byte)Math.Round(30 + srcPx[i + 2] * 200.0 / 255.0);
            dstPx[i + 3] = 255;
        }

        _sourceFast = dst;
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        RunSharpenComparison();
    }

    private NormalizationMode GetSelectedNormMode() =>
        _rbNormClamp.Checked ? NormalizationMode.Clamping :
        _rbNormSmartEndpoint.Checked ? NormalizationMode.SmartEndpointPreserve :
        NormalizationMode.PreserveOriginalRange;

    private void RunSharpenComparison()
    {
        if (_sourceFast is null) return;

        NormalizationMode normMode = GetSelectedNormMode();
        int kSize = (_cmbKernel.SelectedIndex * 2) + 3;

        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap clampedImg;
            FastBitmap normImg;
            SharpenStats stats;

            if (_cmbMethod.SelectedIndex == 0)
            {
                (clampedImg, _) = FilterHelper.ApplySharpenConvolution(_sourceFast, NormalizationMode.Clamping);
                (normImg, stats) = FilterHelper.ApplySharpenConvolution(_sourceFast, normMode);
            }
            else
            {
                BlurAlgorithm blur = _cmbMethod.SelectedIndex switch
                {
                    2 => BlurAlgorithm.Median,
                    3 => BlurAlgorithm.Gaussian,
                    _ => BlurAlgorithm.Mean
                };
                clampedImg = FilterHelper.ApplyUnsharpMask(_sourceFast, blur, kSize, 1.5, kSize / 3.0, NormalizationMode.Clamping).Sharpened;
                UnsharpResult normRes = FilterHelper.ApplyUnsharpMask(_sourceFast, blur, kSize, 1.5, kSize / 3.0, normMode);
                normImg = normRes.Sharpened;
                stats = normRes.Stats;
            }

            ImageHelper.SetPictureBoxImage(_pbClamped, clampedImg.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbNormalized, normImg.ToBitmap());

            _txtMaxR.Text = stats.RawMaxR.ToString();
            _txtMaxG.Text = stats.RawMaxG.ToString();
            _txtMaxB.Text = stats.RawMaxB.ToString();
            _txtMinR.Text = stats.RawMinR.ToString();
            _txtMinG.Text = stats.RawMinG.ToString();
            _txtMinB.Text = stats.RawMinB.ToString();
            _txtOrigRange.Text = $"[{stats.OrigMin}, {stats.OrigMax}]";
            _txtTargetRange.Text = stats.NormalizationApplied ? $"[{stats.TargetC}, {stats.TargetD}]" : "Gerek Yok / Clamp";

            _lblNormCardTitle.Text = normMode switch
            {
                NormalizationMode.Clamping => "Sonuç (Clamping 0–255)",
                NormalizationMode.SmartEndpointPreserve => $"Uç Nokta Korumalı ([{stats.GlobalRawMin},{stats.GlobalRawMax}]→[{stats.TargetC},{stats.TargetD}])",
                _ => $"Orijinal Aralık Korumalı ([{stats.GlobalRawMin},{stats.GlobalRawMax}]→[{stats.TargetC},{stats.TargetD}])"
            };

            _lblInfo.Text = $"Ham [a,b] = [{stats.GlobalRawMin}, {stats.GlobalRawMax}]  ·  Orijinal [{stats.OrigMin}, {stats.OrigMax}]  ·  Normalizasyon: {(stats.NormalizationApplied ? $"Uygulandı → [{stats.TargetC}, {stats.TargetD}]" : "Uygulanmadı")}";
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
        ImageHelper.SetPictureBoxImage(_pbClamped, null);
        ImageHelper.SetPictureBoxImage(_pbNormalized, null);
    }
}
