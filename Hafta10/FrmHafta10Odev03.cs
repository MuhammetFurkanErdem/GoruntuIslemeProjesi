using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta10;

/// <summary>
/// Hafta 10 — Ödev 3 (Son Ödev 2): 0. Bit (MSB / 128) ve 5. Bit (4) Görüntülerinin Çıkarılması ve Eklenmesi.
/// Varsayılan Bit A = 0 ve Bit B = 5 (herhangi iki bit seçilebilir), ölçekleme çarpanları ve
/// Çıkarma (|BitA - BitB| / Clamp(BitA - BitB)) ile Ekleme (Clamp(BitA + BitB) / BitA | BitB) karşılaştırması.
/// </summary>
public sealed class FrmHafta10Odev03 : Form
{
    private FastBitmap? _source;
    private FastBitmap? _bitAImg;
    private FastBitmap? _bitBImg;
    private FastBitmap? _subImg;
    private FastBitmap? _addImg;

    private readonly PictureBox _pbOrig = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBitA = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBitB = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSub = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAdd = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbOr = ModernTheme.CreateImageBox();

    private readonly ComboBox _cmbBitA;
    private readonly NumericUpDown _nudScaleA;
    private readonly ComboBox _cmbBitB;
    private readonly NumericUpDown _nudScaleB;
    private readonly CheckBox _chkGrayscale;
    private readonly CheckBox _chkAbsSub;
    private readonly CheckBox _chkFullWhite;

    private readonly Label _lblBitATitle;
    private readonly Label _lblBitBTitle;
    private readonly Label _lblSubTitle;
    private readonly Label _lblAddTitle;
    private readonly Label _lblOrTitle;
    private readonly Label _lblStatus;

    public FrmHafta10Odev03()
    {
        Text = "Hafta 10 - Ödev 3: 0. Bit ve 5. Bit Görüntülerinin Çıkarılması ve Eklenmesi";
        MinimumSize = new Size(1180, 740);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Test Resmi", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Bitleri Hesapla", ModernButtonVariant.Accent);
        var btnSaveAdd = ModernTheme.CreateButton("Ekleme Kaydet", ModernButtonVariant.Secondary);
        var btnSaveSub = ModernTheme.CreateButton("Çıkarma Kaydet", ModernButtonVariant.Secondary);

        string[] bitLabels =
        [
            "Bit 0 (MSB · 128)",
            "Bit 1 (64)",
            "Bit 2 (32)",
            "Bit 3 (16)",
            "Bit 4 (8)",
            "Bit 5 (4)",
            "Bit 6 (2)",
            "Bit 7 (LSB · 1)"
        ];

        _cmbBitA = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135, Margin = new Padding(0, 6, 4, 2) };
        _cmbBitA.Items.AddRange(bitLabels);
        _cmbBitA.SelectedIndex = 0; // Varsayılan 0. Bit (MSB / 128)
        _nudScaleA = new NumericUpDown { Minimum = 1, Maximum = 255, Value = 1, Width = 54, Margin = new Padding(0, 6, 10, 2) };

        _cmbBitB = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135, Margin = new Padding(0, 6, 4, 2) };
        _cmbBitB.Items.AddRange(bitLabels);
        _cmbBitB.SelectedIndex = 5; // Varsayılan 5. Bit (4)
        _nudScaleB = new NumericUpDown { Minimum = 1, Maximum = 255, Value = 50, Width = 54, Margin = new Padding(0, 6, 10, 2) };

        _chkGrayscale = new CheckBox { Text = "Gri Ton", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2) };
        _chkAbsSub = new CheckBox { Text = "Mutlak Fark |A - B|", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };
        _chkFullWhite = new CheckBox { Text = "0/255 Tam Kontrast", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample,
            ModernTheme.CreateFieldLabel("Bit A:"), _cmbBitA, ModernTheme.CreateFieldLabel("×"), _nudScaleA,
            ModernTheme.CreateFieldLabel("Bit B:"), _cmbBitB, ModernTheme.CreateFieldLabel("×"), _nudScaleB,
            _chkGrayscale, _chkAbsSub, _chkFullWhite,
            btnApply, btnSaveSub, btnSaveAdd
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Görüntü", _pbOrig), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Bit A Düzlemi (0. Bit — MSB/128)", _pbBitA, out _lblBitATitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Bit B Düzlemi (5. Bit — 4)", _pbBitB, out _lblBitBTitle), 2, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. Çıkarma: |Bit0 - Bit5|", _pbSub, out _lblSubTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("5. Ekleme: Clamp(Bit0 + Bit5)", _pbAdd, out _lblAddTitle), 1, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("6. Bitsel Birleşim: Bit0 | Bit5", _pbOr, out _lblOrTitle), 2, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("0. Bit (MSB / 128) ve 5. Bit (4) düzlemleri çıkarılıp aralarındaki çıkarma ve ekleme sonuçları yan yana gösterilir.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 10 · Ödev 3 — 0. Bit ve 5. Bit Görüntülerinin Çıkarılması ve Eklenmesi"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoad.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _source = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbOrig, _source.ToBitmap());
            ComputePlanes();
        };
        btnSample.Click += (_, _) => GenerateSample();
        btnApply.Click += (_, _) => ComputePlanes();
        btnSaveSub.Click += (_, _) => { if (_subImg is null) return; using var b = _subImg.ToBitmap(); ImageHelper.SaveImageDialog(b, "hafta10_odev3_bit_cikarma.png", this); };
        btnSaveAdd.Click += (_, _) => { if (_addImg is null) return; using var b = _addImg.ToBitmap(); ImageHelper.SaveImageDialog(b, "hafta10_odev3_bit_ekleme.png", this); };

        _cmbBitA.SelectedIndexChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _cmbBitB.SelectedIndexChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _nudScaleA.ValueChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _nudScaleB.ValueChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _chkGrayscale.CheckedChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _chkAbsSub.CheckedChanged += (_, _) => { if (_source is not null) ComputePlanes(); };
        _chkFullWhite.CheckedChanged += (_, _) => { if (_source is not null) ComputePlanes(); };

        GenerateSample();

        FormClosed += (_, _) =>
        {
            _pbOrig.Image?.Dispose();
            _pbBitA.Image?.Dispose();
            _pbBitB.Image?.Dispose();
            _pbSub.Image?.Dispose();
            _pbAdd.Image?.Dispose();
            _pbOr.Image?.Dispose();
        };
    }

    private void GenerateSample()
    {
        const int w = 440, h = 290;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(85, 148, 224), Color.FromArgb(204, 224, 245), 90F);
            g.FillRectangle(sky, 0, 0, w, h);
            g.FillPie(new SolidBrush(Color.FromArgb(182, 166, 148)), 135, 86, 210, 155, 180, 180);
            g.FillRectangle(new SolidBrush(Color.FromArgb(192, 142, 118)), 125, 160, 230, 130);
            g.FillRectangle(new SolidBrush(Color.FromArgb(215, 210, 200)), 62, 34, 24, 256);
            g.FillPolygon(new SolidBrush(Color.FromArgb(92, 102, 118)), new[] { new Point(60, 36), new Point(74, 8), new Point(88, 36) });
            g.FillEllipse(new SolidBrush(Color.FromArgb(62, 122, 74)), 10, 195, 125, 100);
            g.FillEllipse(new SolidBrush(Color.FromArgb(48, 102, 62)), 335, 200, 110, 95);
        }
        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOrig, _source.ToBitmap());
        ComputePlanes();
    }

    private void ComputePlanes()
    {
        if (_source is null) return;
        int bitA = _cmbBitA.SelectedIndex;
        int bitB = _cmbBitB.SelectedIndex;
        int scaleA = (int)_nudScaleA.Value;
        int scaleB = (int)_nudScaleB.Value;
        bool gray = _chkGrayscale.Checked;
        bool fullWhite = _chkFullWhite.Checked;
        bool absSub = _chkAbsSub.Checked;

        _bitAImg = BitwiseHelper.ExtractBitPlane(_source, bitA, scaleA, gray, fullWhite);
        _bitBImg = BitwiseHelper.ExtractBitPlane(_source, bitB, scaleB, gray, fullWhite);

        int w = _source.Width, h = _source.Height;
        var sub = new FastBitmap(w, h);
        var add = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _bitAImg.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                _bitBImg.GetPixel(x, y, out byte r2, out byte g2, out byte b2);

                int sr = absSub ? Math.Abs(r1 - r2) : Math.Max(0, r1 - r2);
                int sg = absSub ? Math.Abs(g1 - g2) : Math.Max(0, g1 - g2);
                int sb = absSub ? Math.Abs(b1 - b2) : Math.Max(0, b1 - b2);
                sub.SetPixel(x, y, (byte)ImageHelper.Clamp(sr), (byte)ImageHelper.Clamp(sg), (byte)ImageHelper.Clamp(sb));

                add.SetPixel(
                    x, y,
                    (byte)ImageHelper.Clamp(r1 + r2),
                    (byte)ImageHelper.Clamp(g1 + g2),
                    (byte)ImageHelper.Clamp(b1 + b2));
            }
        }

        // Bitsel birleşim (ham iki bit düzlemi OR ile birleştirildiğinde)
        byte combinedMask = (byte)((1 << (7 - bitA)) | (1 << (7 - bitB)));
        FastBitmap orCombined = BitwiseHelper.ApplyBitMask(_source, combinedMask, 1, gray);

        _subImg = sub;
        _addImg = add;

        ImageHelper.SetPictureBoxImage(_pbBitA, _bitAImg.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbBitB, _bitBImg.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbSub, sub.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAdd, add.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbOr, orCombined.ToBitmap());

        int wA = 1 << (7 - bitA);
        int wB = 1 << (7 - bitB);
        _lblBitATitle.Text = $"2. Bit {bitA} (Ağırlık={wA}) · Ölçek={scaleA}×";
        _lblBitBTitle.Text = $"3. Bit {bitB} (Ağırlık={wB}) · Ölçek={scaleB}×";
        _lblSubTitle.Text = absSub ? $"4. Çıkarma: |Bit {bitA} - Bit {bitB}|" : $"4. Çıkarma: Clamp(Bit {bitA} - Bit {bitB})";
        _lblAddTitle.Text = $"5. Ekleme: Clamp(Bit {bitA} + Bit {bitB})";
        _lblOrTitle.Text = $"6. Bitsel Birleşim: Maske {BitwiseHelper.ToBinary8(combinedMask)}₂ ({combinedMask})";
        _lblStatus.Text = $"Bit {bitA} (1<<{7 - bitA}={wA}) ve Bit {bitB} (1<<{7 - bitB}={wB}) düzlemleri çıkarıldı; çıkarma, ekleme ve bitsel birleşim sonuçları oluşturuldu.";
    }
}
