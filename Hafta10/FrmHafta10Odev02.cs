using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta10;

/// <summary>
/// Hafta 10 — Ödev 2 (Son Ödev 1): Günlük Yaşam Mantıksal Operatör Uygulamaları (AND, NAND, OR, NOR, XOR).
/// 3 Sekme: (1) Endüstriyel Masa Kontrolü (Sabit vs Hareketli Nesne), (2) Grafik/Filigran Bindirme (OR vs XOR),
/// (3) Sabit Sayı (0..255) + 8-bit Binary Gösterim + Ölçekleme (Slayt 16–22, 37–55).
/// </summary>
public sealed class FrmHafta10Odev02 : Form
{
    // --- Sekme 1: Endüstriyel Masa Kontrolü ---
    private FastBitmap? _tab1Img1;
    private FastBitmap? _tab1Img2;
    private readonly PictureBox _pbT1S1 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT1S2 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT1And = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT1Or = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT1Nor = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT1Xor = ModernTheme.CreateImageBox();
    private readonly NumericUpDown _nudT1Thresh;
    private readonly CheckBox _chkT1Invert;
    private readonly Label _lblStatus1;

    // --- Sekme 2: Grafik / Filigran Bindirme (OR vs XOR) ---
    private FastBitmap? _tab2Main;
    private FastBitmap? _tab2Small;
    private readonly PictureBox _pbT2Main = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT2Padded = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT2Or = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT2Xor = ModernTheme.CreateImageBox();
    private readonly CheckBox _chkT2BottomRight;
    private readonly Label _lblStatus2;

    // --- Sekme 3: Sabit Sayı Maskeleme (0..255 + Ölçek) ---
    private FastBitmap? _tab3Src;
    private FastBitmap? _tab3Out;
    private readonly PictureBox _pbT3Orig = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbT3Out = ModernTheme.CreateImageBox();
    private readonly TrackBar _tbT3Const;
    private readonly Label _lblT3ConstBin;
    private readonly ComboBox _cmbT3Op;
    private readonly NumericUpDown _nudT3Scale;
    private readonly CheckBox _chkT3Gray;
    private readonly Label _lblT3OutTitle;
    private readonly Label _lblStatus3;

    public FrmHafta10Odev02()
    {
        Text = "Hafta 10 - Ödev 2: Günlük Yaşam Mantıksal Operatör Uygulamaları";
        MinimumSize = new Size(1200, 750);
        ModernTheme.StyleForm(this);

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.FontBody, Padding = new Point(12, 6) };

        // ==================== SEKME 1: ENDÜSTRİYEL MASA KONTROLÜ ====================
        var tab1 = new TabPage("1. Sabit / Hareketli Nesne Tespiti (AND / OR / NOR / XOR)") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var r1 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        r1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        r1.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        r1.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var f1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnT1Load1 = ModernTheme.CreateButton("1. Masa Görüntüsü", ModernButtonVariant.Primary);
        var btnT1Load2 = ModernTheme.CreateButton("2. Masa Görüntüsü", ModernButtonVariant.Primary);
        var btnT1Sample = ModernTheme.CreateButton("Örnek Alet Masası Üret (Slayt 16)", ModernButtonVariant.Secondary);
        var btnT1Run = ModernTheme.CreateButton("Mantıksal Karşılaştır", ModernButtonVariant.Accent);
        _nudT1Thresh = new NumericUpDown { Minimum = 20, Maximum = 240, Value = 135, Width = 58, Margin = new Padding(0, 6, 8, 2) };
        _chkT1Invert = new CheckBox { Text = "Koyu Nesneleri Beyaz (1) Yap", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(6, 8, 8, 2) };
        f1.Controls.AddRange(new Control[] { btnT1Load1, btnT1Load2, btnT1Sample, ModernTheme.CreateFieldLabel("Eşik:"), _nudT1Thresh, _chkT1Invert, btnT1Run });

        var g1 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) g1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        for (int row = 0; row < 2; row++) g1.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        g1.Controls.Add(ModernTheme.CreateImageCard("1. Sahne (t1)", _pbT1S1), 0, 0);
        g1.Controls.Add(ModernTheme.CreateImageCard("2. Sahne (t2 — Cıvata Hareket Etti)", _pbT1S2), 1, 0);
        g1.Controls.Add(ModernTheme.CreateImageCard("AND (Yalnızca Sabit Duran Nesne)", _pbT1And), 2, 0);
        g1.Controls.Add(ModernTheme.CreateImageCard("OR (Tüm Nesne Konumları Birleşimi)", _pbT1Or), 0, 1);
        g1.Controls.Add(ModernTheme.CreateImageCard("NOR (Boş Masa / Arka Plan)", _pbT1Nor), 1, 1);
        g1.Controls.Add(ModernTheme.CreateImageCard("XOR (Yalnızca Yeri Değişen Nesne)", _pbT1Xor), 2, 1);

        _lblStatus1 = ModernTheme.CreateStatusLabel("İki endüstriyel masa görüntüsü yükleyin veya Slayt 16 örneğini üreterek AND (sabit) ve XOR (hareketli) tespitini görün.");
        r1.Controls.Add(ModernTheme.CreateToolbarCard(f1, "Uygulama 1 — Endüstriyel Masa Kontrolü (Slayt 16–22 & 47–50)"), 0, 0);
        r1.Controls.Add(g1, 0, 1);
        r1.Controls.Add(_lblStatus1, 0, 2);
        tab1.Controls.Add(r1);

        // ==================== SEKME 2: GRAFİK / FİLİGRAN BİNDİRME (OR vs XOR) ====================
        var tab2 = new TabPage("2. Grafik / Filigran Bindirme (OR vs XOR — Otomatik Boyut Eşitleme)") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var r2 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        r2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        r2.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        r2.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var f2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnT2LoadMain = ModernTheme.CreateButton("1. Ana Resim", ModernButtonVariant.Primary);
        var btnT2LoadSmall = ModernTheme.CreateButton("2. Küçük Grafik / Logo", ModernButtonVariant.Primary);
        var btnT2Sample = ModernTheme.CreateButton("Örnek Fotoğraf + Histogram Üret (Slayt 51)", ModernButtonVariant.Secondary);
        var btnT2Run = ModernTheme.CreateButton("OR & XOR Bindir", ModernButtonVariant.Accent);
        _chkT2BottomRight = new CheckBox { Text = "Sağ-Alt Hizala (Siyah Dolgu)", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2) };
        f2.Controls.AddRange(new Control[] { btnT2LoadMain, btnT2LoadSmall, btnT2Sample, _chkT2BottomRight, btnT2Run });

        var g2 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        g2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        g2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        g2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        g2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        g2.Controls.Add(ModernTheme.CreateImageCard("1. Ana Resim", _pbT2Main), 0, 0);
        g2.Controls.Add(ModernTheme.CreateImageCard("2. Siyah Dolgu ile Eşitlenmiş Grafik (Slayt 52)", _pbT2Padded), 1, 0);
        g2.Controls.Add(ModernTheme.CreateImageCard("3. Bitsel OR Bindirme (Açık Zeminde Soluklaşabilir)", _pbT2Or), 0, 1);
        g2.Controls.Add(ModernTheme.CreateImageCard("4. Bitsel XOR Bindirme (Yüksek Kontrastlı Tersleme)", _pbT2Xor), 1, 1);

        _lblStatus2 = ModernTheme.CreateStatusLabel("Farklı boyuttaki iki resmi siyah dolguyla otomatik aynı boyuta getirip OR ve XOR bindirme farkını karşılaştırın.");
        r2.Controls.Add(ModernTheme.CreateToolbarCard(f2, "Uygulama 2 — Grafik / Filigran Bindirme (Slayt 51–55)"), 0, 0);
        r2.Controls.Add(g2, 0, 1);
        r2.Controls.Add(_lblStatus2, 0, 2);
        tab2.Controls.Add(r2);

        // ==================== SEKME 3: SABİT SAYI İLE MASKELEME ====================
        var tab3 = new TabPage("3. Sabit Sayı (0..255) ile Maskeleme & Ölçekleme") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var r3 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        r3.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        r3.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        r3.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var f3 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnT3Load = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnT3Sample = ModernTheme.CreateButton("Örnek Küre Üret (Slayt 37)", ModernButtonVariant.Secondary);
        var btnT3Save = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _cmbT3Op = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 86, Margin = new Padding(0, 6, 8, 2) };
        _cmbT3Op.Items.AddRange(["AND", "NAND", "OR", "NOR", "XOR"]);
        _cmbT3Op.SelectedIndex = 0;

        _tbT3Const = new TrackBar { Minimum = 0, Maximum = 255, Value = 230, TickFrequency = 32, Width = 150, Margin = new Padding(0, 2, 4, 0) };
        _lblT3ConstBin = new Label { Text = "230 = 11100110₂", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        _nudT3Scale = new NumericUpDown { Minimum = 1, Maximum = 255, Value = 1, Width = 58, Margin = new Padding(0, 6, 8, 2) };
        _chkT3Gray = new CheckBox { Text = "Gri Ton", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2) };

        var btnPre1 = ModernTheme.CreateButton("1 (255×)", ModernButtonVariant.Secondary, height: 28);
        var btnPre15 = ModernTheme.CreateButton("15 (10×)", ModernButtonVariant.Secondary, height: 28);
        var btnPre100 = ModernTheme.CreateButton("100 (1×)", ModernButtonVariant.Secondary, height: 28);
        var btnPre230 = ModernTheme.CreateButton("230 (1×)", ModernButtonVariant.Secondary, height: 28);

        f3.Controls.AddRange(new Control[]
        {
            btnT3Load, btnT3Sample,
            ModernTheme.CreateFieldLabel("Operatör:"), _cmbT3Op,
            ModernTheme.CreateFieldLabel("Sabit:"), _tbT3Const, _lblT3ConstBin,
            ModernTheme.CreateFieldLabel("Ölçek (×):"), _nudT3Scale, _chkT3Gray,
            btnPre1, btnPre15, btnPre100, btnPre230, btnT3Save
        });

        var g3 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        g3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        g3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        g3.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        g3.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbT3Orig), 0, 0);
        g3.Controls.Add(ModernTheme.CreateImageCard("Sabit Sayı Maskeleme Sonucu", _pbT3Out, out _lblT3OutTitle), 1, 0);

        _lblStatus3 = ModernTheme.CreateStatusLabel("Slayt 37–45'teki gibi 0..255 arası bir sabit sayı ve ölçek seçerek 8-bit ikili maskelemenin görüntüyü nasıl katmanladığını inceleyin.");
        r3.Controls.Add(ModernTheme.CreateToolbarCard(f3, "Uygulama 3 — Sabit Sayı (0..255) ile Bitsel Maskeleme ve Ölçekleme"), 0, 0);
        r3.Controls.Add(g3, 0, 1);
        r3.Controls.Add(_lblStatus3, 0, 2);
        tab3.Controls.Add(r3);

        tabs.TabPages.Add(tab1);
        tabs.TabPages.Add(tab2);
        tabs.TabPages.Add(tab3);
        Controls.Add(tabs);

        // --- Eventler: Sekme 1 ---
        btnT1Load1.Click += (_, _) => { using var b = ImageHelper.OpenImageDialog(this); if (b is null) return; _tab1Img1 = FastBitmap.FromBitmap(b); ImageHelper.SetPictureBoxImage(_pbT1S1, _tab1Img1.ToBitmap()); if (_tab1Img2 is not null) RunTab1(); };
        btnT1Load2.Click += (_, _) => { using var b = ImageHelper.OpenImageDialog(this); if (b is null) return; _tab1Img2 = FastBitmap.FromBitmap(b); ImageHelper.SetPictureBoxImage(_pbT1S2, _tab1Img2.ToBitmap()); if (_tab1Img1 is not null) RunTab1(); };
        btnT1Sample.Click += (_, _) => GenerateTab1Sample();
        btnT1Run.Click += (_, _) => RunTab1();
        _chkT1Invert.CheckedChanged += (_, _) => { if (_tab1Img1 is not null && _tab1Img2 is not null) RunTab1(); };

        // --- Eventler: Sekme 2 ---
        btnT2LoadMain.Click += (_, _) => { using var b = ImageHelper.OpenImageDialog(this); if (b is null) return; _tab2Main = FastBitmap.FromBitmap(b); ImageHelper.SetPictureBoxImage(_pbT2Main, _tab2Main.ToBitmap()); if (_tab2Small is not null) RunTab2(); };
        btnT2LoadSmall.Click += (_, _) => { using var b = ImageHelper.OpenImageDialog(this); if (b is null) return; _tab2Small = FastBitmap.FromBitmap(b); if (_tab2Main is not null) RunTab2(); };
        btnT2Sample.Click += (_, _) => GenerateTab2Sample();
        btnT2Run.Click += (_, _) => RunTab2();
        _chkT2BottomRight.CheckedChanged += (_, _) => { if (_tab2Main is not null && _tab2Small is not null) RunTab2(); };

        // --- Eventler: Sekme 3 ---
        btnT3Load.Click += (_, _) => { using var b = ImageHelper.OpenImageDialog(this); if (b is null) return; _tab3Src = FastBitmap.FromBitmap(b); ImageHelper.SetPictureBoxImage(_pbT3Orig, _tab3Src.ToBitmap()); RunTab3(); };
        btnT3Sample.Click += (_, _) => GenerateTab3Sample();
        btnT3Save.Click += (_, _) => { if (_tab3Out is null) return; using var bmp = _tab3Out.ToBitmap(); ImageHelper.SaveImageDialog(bmp, "hafta10_odev2_sabit_maske.png", this); };
        _cmbT3Op.SelectedIndexChanged += (_, _) => { if (_tab3Src is not null) RunTab3(); };
        _chkT3Gray.CheckedChanged += (_, _) => { if (_tab3Src is not null) RunTab3(); };
        _nudT3Scale.ValueChanged += (_, _) => { if (_tab3Src is not null) RunTab3(); };
        _tbT3Const.Scroll += (_, _) =>
        {
            byte val = (byte)_tbT3Const.Value;
            _lblT3ConstBin.Text = $"{val} = {BitwiseHelper.ToBinary8(val)}₂";
            if (_tab3Src is not null) RunTab3();
        };

        void ApplyPreset(int c, int s)
        {
            _tbT3Const.Value = c;
            _lblT3ConstBin.Text = $"{c} = {BitwiseHelper.ToBinary8((byte)c)}₂";
            _nudT3Scale.Value = s;
            _cmbT3Op.SelectedIndex = 0;
            if (_tab3Src is null) GenerateTab3Sample(); else RunTab3();
        }
        btnPre1.Click += (_, _) => ApplyPreset(1, 255);
        btnPre15.Click += (_, _) => ApplyPreset(15, 10);
        btnPre100.Click += (_, _) => ApplyPreset(100, 1);
        btnPre230.Click += (_, _) => ApplyPreset(230, 1);

        // Başlangıçta 3 sekmede de hazır örnekler yüklensin
        GenerateTab1Sample();
        GenerateTab2Sample();
        GenerateTab3Sample();

        FormClosed += (_, _) =>
        {
            _pbT1S1.Image?.Dispose(); _pbT1S2.Image?.Dispose(); _pbT1And.Image?.Dispose();
            _pbT1Or.Image?.Dispose(); _pbT1Nor.Image?.Dispose(); _pbT1Xor.Image?.Dispose();
            _pbT2Main.Image?.Dispose(); _pbT2Padded.Image?.Dispose(); _pbT2Or.Image?.Dispose(); _pbT2Xor.Image?.Dispose();
            _pbT3Orig.Image?.Dispose(); _pbT3Out.Image?.Dispose();
        };
    }

    private void GenerateTab1Sample()
    {
        const int w = 360, h = 280;
        void DrawFixedBar(Graphics g)
        {
            g.TranslateTransform(125, 155);
            g.RotateTransform(-24F);
            g.FillRectangle(new SolidBrush(Color.FromArgb(42, 46, 54)), -16, -95, 32, 190);
            g.ResetTransform();
        }

        using (var b1 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b1))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(215, 218, 222));
            DrawFixedBar(g);
            // Sağda dikey duran cıvata (t1)
            g.FillRectangle(new SolidBrush(Color.FromArgb(52, 56, 64)), 275, 58, 16, 150);
            g.FillRectangle(new SolidBrush(Color.FromArgb(46, 50, 58)), 268, 196, 30, 14);
            _tab1Img1 = FastBitmap.FromBitmap(b1);
        }

        using (var b2 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b2))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(215, 218, 222));
            DrawFixedBar(g);
            // Cıvata t2 anında sola eğik kaydı!
            g.TranslateTransform(196, 130);
            g.RotateTransform(-24F);
            g.FillRectangle(new SolidBrush(Color.FromArgb(52, 56, 64)), -8, -75, 16, 150);
            g.FillRectangle(new SolidBrush(Color.FromArgb(46, 50, 58)), -15, -80, 30, 14);
            g.ResetTransform();
            _tab1Img2 = FastBitmap.FromBitmap(b2);
        }

        ImageHelper.SetPictureBoxImage(_pbT1S1, _tab1Img1.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT1S2, _tab1Img2.ToBitmap());
        RunTab1();
    }

    private void RunTab1()
    {
        if (_tab1Img1 is null || _tab1Img2 is null) return;
        int thresh = (int)_nudT1Thresh.Value;
        bool inv = _chkT1Invert.Checked;

        FastBitmap bin1 = MorphologyHelper.Binarize(_tab1Img1, thresh, invert: inv);
        FastBitmap bin2 = MorphologyHelper.Binarize(MorphologyHelper.ResizeBilinear(_tab1Img2, _tab1Img1.Width, _tab1Img1.Height), thresh, invert: inv);

        ImageHelper.SetPictureBoxImage(_pbT1And, BitwiseHelper.ApplyBitwise(bin1, bin2, BitwiseOp.And).ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT1Or, BitwiseHelper.ApplyBitwise(bin1, bin2, BitwiseOp.Or).ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT1Nor, BitwiseHelper.ApplyBitwise(bin1, bin2, BitwiseOp.Nor).ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT1Xor, BitwiseHelper.ApplyBitwise(bin1, bin2, BitwiseOp.Xor).ToBitmap());
        _lblStatus1.Text = "AND iki karede de sabit kalan çubuğu, XOR ise yalnızca yeri değişen cıvatanın eski ve yeni konumlarını ayrıştırdı.";
    }

    private void GenerateTab2Sample()
    {
        const int w = 440, h = 300;
        using (var mainBmp = new Bitmap(w, h))
        using (var g = Graphics.FromImage(mainBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var grad = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(228, 232, 238), Color.FromArgb(142, 148, 158), 45F);
            g.FillRectangle(grad, 0, 0, w, h);
            g.FillRectangle(new SolidBrush(Color.FromArgb(92, 96, 104)), 110, 55, 160, 175);
            g.FillEllipse(new SolidBrush(Color.FromArgb(196, 200, 208)), 162, 118, 52, 52);
            _tab2Main = FastBitmap.FromBitmap(mainBmp);
        }

        // Daha küçük boyutlu (220×120) siyah zeminli beyaz histogram grafiği (Slayt 51–54 gibi)
        using (var smallBmp = new Bitmap(220, 120))
        using (var g = Graphics.FromImage(smallBmp))
        {
            g.Clear(Color.Black);
            g.DrawString("Pixel value histogram", new Font("Consolas", 8.5F, FontStyle.Bold), Brushes.White, 34, 6);
            g.DrawLine(Pens.White, 22, 102, 208, 102);
            // İki belirgin histogram tepesi
            for (int x = 0; x < 180; x++)
            {
                double p1 = 42 * Math.Exp(-Math.Pow((x - 52) / 10.0, 2));
                double p2 = 76 * Math.Exp(-Math.Pow((x - 118) / 14.0, 2));
                int barH = (int)(p1 + p2);
                if (barH > 0) g.DrawLine(Pens.White, 24 + x, 101, 24 + x, 101 - barH);
            }
            g.DrawString("0        100       200", new Font("Consolas", 7.5F), Brushes.White, 24, 104);
            _tab2Small = FastBitmap.FromBitmap(smallBmp);
        }

        ImageHelper.SetPictureBoxImage(_pbT2Main, _tab2Main.ToBitmap());
        RunTab2();
    }

    private void RunTab2()
    {
        if (_tab2Main is null || _tab2Small is null) return;
        int w = Math.Max(_tab2Main.Width, _tab2Small.Width);
        int h = Math.Max(_tab2Main.Height, _tab2Small.Height);
        bool br = _chkT2BottomRight.Checked;

        FastBitmap mPad = BitwiseHelper.PadToSize(_tab2Main, w, h, false);
        FastBitmap sPad = BitwiseHelper.PadToSize(_tab2Small, w, h, br);

        ImageHelper.SetPictureBoxImage(_pbT2Padded, sPad.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT2Or, BitwiseHelper.ApplyBitwise(mPad, sPad, BitwiseOp.Or).ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbT2Xor, BitwiseHelper.ApplyBitwise(mPad, sPad, BitwiseOp.Xor).ToBitmap());
        _lblStatus2.Text = $"Küçük grafik ({_tab2Small.Width}×{_tab2Small.Height}) siyah dolguyla {w}×{h} boyutuna getirildi; OR ve XOR bindirme sonuçları üretildi.";
    }

    private void GenerateTab3Sample()
    {
        const int w = 420, h = 290;
        var fb = new FastBitmap(w, h);
        // Slayt 37'deki gibi yumuşak gölgeli 3B aydınlatılmış küre (tüm gri seviyelerini barındırır!)
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double bg = 105 + 22 * (x / (double)w) - 18 * (y / (double)h);
                // Masa gölgesi
                double sx = (x - 165.0) / 86.0, sy = (y - 196.0) / 42.0;
                double shadowDist = sx * sx + sy * sy;
                if (shadowDist < 1.0) bg *= 0.55 + 0.45 * shadowDist;

                // Küre (merkez 225, 145, yarıçap 78)
                double dx = (x - 225.0) / 78.0;
                double dy = (y - 145.0) / 78.0;
                double r2 = dx * dx + dy * dy;
                double val = bg;
                if (r2 <= 1.0)
                {
                    double dz = Math.Sqrt(1.0 - r2);
                    // Işık vektörü sağ-üst önden
                    double ndotl = Math.Max(0, dx * 0.48 - dy * 0.52 + dz * 0.70);
                    double spec = Math.Pow(Math.Max(0, dx * 0.25 - dy * 0.35 + dz * 0.90), 28);
                    val = 36 + 190 * ndotl + 65 * spec;
                }

                byte g = (byte)ImageHelper.Clamp((int)Math.Round(val));
                fb.SetPixel(x, y, g, g, g);
            }
        }
        _tab3Src = fb;
        ImageHelper.SetPictureBoxImage(_pbT3Orig, _tab3Src.ToBitmap());
        RunTab3();
    }

    private void RunTab3()
    {
        if (_tab3Src is null) return;
        byte constant = (byte)_tbT3Const.Value;
        int scale = (int)_nudT3Scale.Value;
        bool gray = _chkT3Gray.Checked;
        BitwiseOp op = _cmbT3Op.SelectedIndex switch
        {
            1 => BitwiseOp.Nand,
            2 => BitwiseOp.Or,
            3 => BitwiseOp.Nor,
            4 => BitwiseOp.Xor,
            _ => BitwiseOp.And
        };

        _tab3Out = BitwiseHelper.ApplyBitwiseConstant(_tab3Src, constant, op, scale, gray);
        ImageHelper.SetPictureBoxImage(_pbT3Out, _tab3Out.ToBitmap());
        _lblT3OutTitle.Text = $"{op} (Sabit={constant} [{BitwiseHelper.ToBinary8(constant)}₂]) · Ölçek={scale}×";
        _lblStatus3.Text = $"Her piksel {constant} ({BitwiseHelper.ToBinary8(constant)}₂) ile {op} işlemine sokulup {scale}× ile ölçeklendi.";
    }
}
