using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta08;

/// <summary>
/// Hafta 8 — Ödev 3 (a, b): Şablon (9'luk Kare / 5'lik Artı) ile Tuz-Biber Temizleme Karşılaştırması
/// ve Kenar Açıklıklarını Kapatma / RGB Kanal Aralıklı Morfolojik İşlemler (W8 Slayt 38).
/// </summary>
public sealed class FrmHafta08Odev03 : Form
{
    // --- Sekme A (Tuz-Biber Karşılaştırma) ---
    private FastBitmap? _srcA;
    private FastBitmap? _noisyA;
    private FastBitmap? _resSquareA;
    private FastBitmap? _resCrossA;

    private readonly PictureBox _pbNoisyA = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBinaryA = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSquareA = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCrossA = ModernTheme.CreateImageBox();
    private readonly Label _lblSquareTitleA;
    private readonly Label _lblCrossTitleA;
    private readonly NumericUpDown _nudThreshA;
    private readonly NumericUpDown _nudIterA;
    private readonly NumericUpDown _nudNoisePctA;
    private readonly Label _lblStatusA;

    // --- Sekme B (Kenar Açıklığı & RGB Aralıklı Morfoloji) ---
    private FastBitmap? _srcB;
    private FastBitmap? _resB;
    private FastBitmap? _resSquareCompareB;
    private FastBitmap? _resCrossCompareB;

    private readonly PictureBox _pbOrigB = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResultB = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCompareAltB = ModernTheme.CreateImageBox();
    private readonly Label _lblResultTitleB;
    private readonly Label _lblCompareTitleB;

    private readonly ComboBox _cmbShapeB;
    private readonly ComboBox _cmbOpB;
    private readonly NumericUpDown _nudIterB;
    private readonly NumericUpDown _nudThreshB;
    private readonly CheckBox _chkRgbModeB;
    private readonly NumericUpDown _nudMinR;
    private readonly NumericUpDown _nudMaxR;
    private readonly NumericUpDown _nudMinG;
    private readonly NumericUpDown _nudMaxG;
    private readonly NumericUpDown _nudMinB;
    private readonly NumericUpDown _nudMaxB;
    private readonly Label _lblStatusB;

    public FrmHafta08Odev03()
    {
        Text = "Hafta 8 - Ödev 3: 9'luk Kare vs 5'lik Artı & RGB Aralıklı Morfoloji";
        MinimumSize = new Size(1180, 740);
        ModernTheme.StyleForm(this);

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = ModernTheme.FontBody,
            Padding = new Point(14, 6)
        };

        // ==================== SEKME A: TUZ-BİBER TEMİZLEME ====================
        var tabA = new TabPage("a) Tuz-Biber Temizleme: 9'luk Kare vs 5'lik Artı") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var rootA = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        rootA.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootA.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootA.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowA = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadA = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnGenA = ModernTheme.CreateButton("Örnek + Tuz-Biber Üret", ModernButtonVariant.Secondary);
        var btnAddNoiseA = ModernTheme.CreateButton("Tuz-Biber Ekle", ModernButtonVariant.Secondary);
        var btnRunA = ModernTheme.CreateButton("İki Şablonu Karşılaştır", ModernButtonVariant.Accent);

        _nudNoisePctA = new NumericUpDown { Minimum = 1, Maximum = 25, Value = 6, Width = 50, Margin = new Padding(0, 6, 8, 2) };
        _nudThreshA = new NumericUpDown { Minimum = 10, Maximum = 245, Value = 128, Width = 56, Margin = new Padding(0, 6, 8, 2) };
        _nudIterA = new NumericUpDown { Minimum = 1, Maximum = 5, Value = 1, Width = 48, Margin = new Padding(0, 6, 8, 2) };

        flowA.Controls.AddRange(new Control[]
        {
            btnLoadA, btnGenA,
            ModernTheme.CreateFieldLabel("Gürültü %:"), _nudNoisePctA, btnAddNoiseA,
            ModernTheme.CreateFieldLabel("Eşik:"), _nudThreshA,
            ModernTheme.CreateFieldLabel("Tekrar:"), _nudIterA,
            btnRunA
        });

        var gridA = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridA.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        gridA.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        gridA.Controls.Add(ModernTheme.CreateImageCard("1. Tuz-Biber Gürültülü Görüntü", _pbNoisyA), 0, 0);
        gridA.Controls.Add(ModernTheme.CreateImageCard("2. Eşiklenmiş İkili Görüntü (Temizleme Öncesi)", _pbBinaryA), 1, 0);
        gridA.Controls.Add(ModernTheme.CreateImageCard("3. 9'luk Kare Şablon (3×3) — Açma + Kapama", _pbSquareA, out _lblSquareTitleA), 0, 1);
        gridA.Controls.Add(ModernTheme.CreateImageCard("4. 5'lik Artı Şablon (+) — Açma + Kapama", _pbCrossA, out _lblCrossTitleA), 1, 1);

        _lblStatusA = ModernTheme.CreateStatusLabel("Resim yükleyip tuz-biber ekleyin veya 'Örnek + Tuz-Biber Üret' ile 9'luk Kare ve 5'lik Artı şablonlarını kıyaslayın.");

        rootA.Controls.Add(ModernTheme.CreateToolbarCard(flowA, "Ödev 3a — Tuz-Biber Gürültüsü Temizleme (9'luk Kare vs 5'lik Artı)"), 0, 0);
        rootA.Controls.Add(gridA, 0, 1);
        rootA.Controls.Add(_lblStatusA, 0, 2);
        tabA.Controls.Add(rootA);

        // ==================== SEKME B: KENAR AÇIKLIĞI & RGB ARALIKLI MORFOLOJİ ====================
        var tabB = new TabPage("b) Kenar Açıklıklarını Kapatma & RGB Aralıklı Morfoloji") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var rootB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = ModernTheme.Background };
        rootB.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootB.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootB.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootB.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowB1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadB = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnGenGapB = ModernTheme.CreateButton("Örnek Açıklı Şekil Üret", ModernButtonVariant.Secondary);
        var btnRunB = ModernTheme.CreateButton("Uygula & Kıyasla", ModernButtonVariant.Accent);
        var btnSaveB = ModernTheme.CreateButton("Sonucu Kaydet", ModernButtonVariant.Secondary);

        _cmbShapeB = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135, Margin = new Padding(0, 6, 8, 2) };
        _cmbShapeB.Items.AddRange(["9'luk Kare (3×3)", "5'lik Artı (+)"]);
        _cmbShapeB.SelectedIndex = 0;

        _cmbOpB = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 148, Margin = new Padding(0, 6, 8, 2) };
        _cmbOpB.Items.AddRange(["Genişletme (Dilation)", "Daraltma (Erosion)", "Açma (Opening)", "Kapama (Closing)"]);
        _cmbOpB.SelectedIndex = 3; // Kapama

        _nudIterB = new NumericUpDown { Minimum = 1, Maximum = 8, Value = 2, Width = 48, Margin = new Padding(0, 6, 8, 2) };
        _nudThreshB = new NumericUpDown { Minimum = 10, Maximum = 245, Value = 128, Width = 54, Margin = new Padding(0, 6, 8, 2) };

        flowB1.Controls.AddRange(new Control[]
        {
            btnLoadB, btnGenGapB,
            ModernTheme.CreateFieldLabel("Şablon:"), _cmbShapeB,
            ModernTheme.CreateFieldLabel("İşlem:"), _cmbOpB,
            ModernTheme.CreateFieldLabel("Tekrar:"), _nudIterB,
            ModernTheme.CreateFieldLabel("İkili Eşik:"), _nudThreshB,
            btnRunB, btnSaveB
        });

        // RGB Kanal Aralıkları Satırı (W8 Slayt 38: 50<R<120, 0<G<200, 150<B<180)
        var flowB2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        _chkRgbModeB = new CheckBox
        {
            Text = "RGB Aralık Modunu Aktifleştir", Checked = true, AutoSize = true,
            Font = ModernTheme.FontCaption, ForeColor = ModernTheme.Accent, Margin = new Padding(4, 8, 12, 2)
        };
        _nudMinR = CreateByteNud(50);
        _nudMaxR = CreateByteNud(120);
        _nudMinG = CreateByteNud(0);
        _nudMaxG = CreateByteNud(200);
        _nudMinB = CreateByteNud(150);
        _nudMaxB = CreateByteNud(180);

        flowB2.Controls.AddRange(new Control[]
        {
            _chkRgbModeB,
            ModernTheme.CreateFieldLabel("R:"), _nudMinR, ModernTheme.CreateFieldLabel("< R <"), _nudMaxR,
            ModernTheme.CreateFieldLabel("G:"), _nudMinG, ModernTheme.CreateFieldLabel("< G <"), _nudMaxG,
            ModernTheme.CreateFieldLabel("B:"), _nudMinB, ModernTheme.CreateFieldLabel("< B <"), _nudMaxB,
            ModernTheme.CreateFieldLabel("(İpucu: Resme tıklayarak RGB aralığını otomatik seçebilirsiniz)")
        });

        var gridB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) gridB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        gridB.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _pbOrigB.Cursor = Cursors.Cross;
        gridB.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Görüntü (Renk Örneklemek İçin Tıklayın)", _pbOrigB), 0, 0);
        gridB.Controls.Add(ModernTheme.CreateImageCard("2. Seçili Şablon Sonucu", _pbResultB, out _lblResultTitleB), 1, 0);
        gridB.Controls.Add(ModernTheme.CreateImageCard("3. Diğer Şablon (Karşılaştırma)", _pbCompareAltB, out _lblCompareTitleB), 2, 0);

        _lblStatusB = ModernTheme.CreateStatusLabel("Slayt 38 RGB aralığı (50<R<120, 0<G<200, 150<B<180) varsayılan olarak hazırdır. 'Örnek Açıklı Şekil Üret' ile anında test edebilirsiniz.");

        rootB.Controls.Add(ModernTheme.CreateToolbarCard(flowB1, "Ödev 3b — Şablon & Morfolojik İşlem Seçimi"), 0, 0);
        rootB.Controls.Add(ModernTheme.CreateToolbarCard(flowB2, "RGB Kanal Aralıkları (Benzer Renkleri Komşu Kabul Etme)"), 0, 1);
        rootB.Controls.Add(gridB, 0, 2);
        rootB.Controls.Add(_lblStatusB, 0, 3);
        tabB.Controls.Add(rootB);

        tabs.TabPages.Add(tabA);
        tabs.TabPages.Add(tabB);
        Controls.Add(tabs);

        // Olay bağlantıları — Sekme A
        btnLoadA.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _srcA = FastBitmap.FromBitmap(bmp);
            _noisyA = _srcA.Clone();
            ImageHelper.SetPictureBoxImage(_pbNoisyA, _noisyA.ToBitmap());
            RunTabA();
        };
        btnGenA.Click += (_, _) => GenerateSaltPepperSampleA();
        btnAddNoiseA.Click += (_, _) => AddSaltPepperToA();
        btnRunA.Click += (_, _) => RunTabA();

        // Olay bağlantıları — Sekme B
        btnLoadB.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _srcB = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbOrigB, _srcB.ToBitmap());
            RunTabB();
        };
        btnGenGapB.Click += (_, _) => GenerateGapSampleB();
        btnRunB.Click += (_, _) => RunTabB();
        btnSaveB.Click += (_, _) =>
        {
            if (_resB is null) return;
            using Bitmap bmp = _resB.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta8_odev3_morfoloji.png", this);
        };
        _pbOrigB.MouseDown += PbOrigB_MouseDown;

        FormClosed += (_, _) =>
        {
            _pbNoisyA.Image?.Dispose();
            _pbBinaryA.Image?.Dispose();
            _pbSquareA.Image?.Dispose();
            _pbCrossA.Image?.Dispose();
            _pbOrigB.Image?.Dispose();
            _pbResultB.Image?.Dispose();
            _pbCompareAltB.Image?.Dispose();
        };
    }

    private static NumericUpDown CreateByteNud(int val) => new()
    {
        Minimum = 0, Maximum = 255, Value = val, Width = 54, Margin = new Padding(0, 6, 4, 2)
    };

    private void GenerateSaltPepperSampleA()
    {
        const int w = 420, h = 280;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            g.FillRectangle(Brushes.White, 45, 45, 130, 185);
            g.FillEllipse(Brushes.White, 220, 50, 150, 150);
            g.FillRectangle(Brushes.Black, 85, 95, 50, 85);
        }
        _srcA = FastBitmap.FromBitmap(bmp);
        AddSaltPepperToA();
    }

    private void AddSaltPepperToA()
    {
        if (_srcA is null)
        {
            GenerateSaltPepperSampleA();
            return;
        }

        _noisyA = _srcA.Clone();
        var rng = new Random(42);
        double ratio = (double)_nudNoisePctA.Value / 100.0;
        int w = _noisyA.Width, h = _noisyA.Height;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double r = rng.NextDouble();
                if (r < ratio * 0.5) _noisyA.SetPixel(x, y, 255, 255, 255);
                else if (r < ratio) _noisyA.SetPixel(x, y, 0, 0, 0);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbNoisyA, _noisyA.ToBitmap());
        RunTabA();
    }

    private void RunTabA()
    {
        if (_noisyA is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya örnek tuz-biber görüntüsü üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int thresh = (int)_nudThreshA.Value;
            int iter = (int)_nudIterA.Value;
            FastBitmap bin = MorphologyHelper.Binarize(_noisyA, thresh);
            ImageHelper.SetPictureBoxImage(_pbBinaryA, bin.ToBitmap());

            // 9'luk Kare Şablon: Açma + Kapama
            _resSquareA = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Opening, StructuringElement.Square3x3, 128, iter);
            _resSquareA = MorphologyHelper.ApplyMorphology(_resSquareA, MorphOperation.Closing, StructuringElement.Square3x3, 128, iter);

            // 5'lik Artı Şablon: Açma + Kapama
            _resCrossA = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Opening, StructuringElement.Cross5, 128, iter);
            _resCrossA = MorphologyHelper.ApplyMorphology(_resCrossA, MorphOperation.Closing, StructuringElement.Cross5, 128, iter);

            ImageHelper.SetPictureBoxImage(_pbSquareA, _resSquareA.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbCrossA, _resCrossA.ToBitmap());

            int beforeSmall = MorphologyHelper.ConnectedComponentsLabeling(bin).Components.Count(c => c.PixelCount <= 6);
            int sqSmall = MorphologyHelper.ConnectedComponentsLabeling(_resSquareA).Components.Count(c => c.PixelCount <= 6);
            int crSmall = MorphologyHelper.ConnectedComponentsLabeling(_resCrossA).Components.Count(c => c.PixelCount <= 6);

            _lblSquareTitleA.Text = $"3. 9'luk Kare (3×3) · Kalan Küçük Nokta: {sqSmall}";
            _lblCrossTitleA.Text = $"4. 5'lik Artı (+) · Kalan Küçük Nokta: {crSmall}";
            _lblStatusA.Text = $"Başlangıç küçük gürültü parçacığı: {beforeSmall} → 9'luk Kare: {sqSmall} (köşeleri daha sert temizler) | 5'lik Artı: {crSmall} (ince kenarları daha iyi korur).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void GenerateGapSampleB()
    {
        const int w = 400, h = 290;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(20, 24, 34));
            // Slayt 38 aralığı içindeki renk: R=85 (50..120), G=120 (0..200), B=168 (150..180)
            Color targetColor = Color.FromArgb(85, 120, 168);
            Color targetAlt = Color.FromArgb(95, 145, 172);
            using var pen1 = new Pen(targetColor, 5);
            using var pen2 = new Pen(targetAlt, 5);

            g.DrawRectangle(pen1, 55, 45, 130, 190);
            g.DrawEllipse(pen2, 215, 65, 135, 135);

            // Kenarlarda küçük 2-3 piksellik kopukluklar (açıklıklar) aç
            using var gapBrush = new SolidBrush(Color.FromArgb(20, 24, 34));
            g.FillRectangle(gapBrush, 112, 40, 5, 14);
            g.FillRectangle(gapBrush, 50, 132, 14, 5);
            g.FillRectangle(gapBrush, 180, 155, 14, 5);
            g.FillRectangle(gapBrush, 278, 58, 5, 16);
            g.FillRectangle(gapBrush, 210, 128, 15, 5);
            g.FillRectangle(gapBrush, 342, 132, 15, 5);
        }

        _srcB = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOrigB, _srcB.ToBitmap());
        RunTabB();
    }

    private void PbOrigB_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_srcB is null || e.Button != MouseButtons.Left) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOrigB, e.Location);
        if (pt is null) return;

        _srcB.GetPixel(pt.Value.X, pt.Value.Y, out byte r, out byte g, out byte b);
        _nudMinR.Value = Math.Max(0, r - 25);
        _nudMaxR.Value = Math.Min(255, r + 25);
        _nudMinG.Value = Math.Max(0, g - 25);
        _nudMaxG.Value = Math.Min(255, g + 25);
        _nudMinB.Value = Math.Max(0, b - 25);
        _nudMaxB.Value = Math.Min(255, b + 25);
        _chkRgbModeB.Checked = true;
        RunTabB();
    }

    private void RunTabB()
    {
        if (_srcB is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya 'Örnek Açıklı Şekil Üret' butonuna tıklayın.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            StructuringElement primaryShape = _cmbShapeB.SelectedIndex == 1 ? StructuringElement.Cross5 : StructuringElement.Square3x3;
            StructuringElement otherShape = primaryShape == StructuringElement.Square3x3 ? StructuringElement.Cross5 : StructuringElement.Square3x3;

            MorphOperation op = _cmbOpB.SelectedIndex switch
            {
                0 => MorphOperation.Dilation,
                1 => MorphOperation.Erosion,
                2 => MorphOperation.Opening,
                _ => MorphOperation.Closing
            };

            int iter = (int)_nudIterB.Value;
            int thresh = (int)_nudThreshB.Value;
            bool rgbMode = _chkRgbModeB.Checked;
            var range = new RgbRange(
                (byte)Math.Min(_nudMinR.Value, _nudMaxR.Value), (byte)Math.Max(_nudMinR.Value, _nudMaxR.Value),
                (byte)Math.Min(_nudMinG.Value, _nudMaxG.Value), (byte)Math.Max(_nudMinG.Value, _nudMaxG.Value),
                (byte)Math.Min(_nudMinB.Value, _nudMaxB.Value), (byte)Math.Max(_nudMinB.Value, _nudMaxB.Value));

            _resSquareCompareB = MorphologyHelper.ApplyMorphology(_srcB, op, primaryShape, thresh, iter, rgbMode, range);
            _resCrossCompareB = MorphologyHelper.ApplyMorphology(_srcB, op, otherShape, thresh, iter, rgbMode, range);
            _resB = _resSquareCompareB;

            ImageHelper.SetPictureBoxImage(_pbResultB, _resSquareCompareB.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbCompareAltB, _resCrossCompareB.ToBitmap());

            string pName = primaryShape == StructuringElement.Square3x3 ? "9'luk Kare (3×3)" : "5'lik Artı (+)";
            string oName = otherShape == StructuringElement.Square3x3 ? "9'luk Kare (3×3)" : "5'lik Artı (+)";
            _lblResultTitleB.Text = $"2. Seçili: {pName} · {op} (×{iter})";
            _lblCompareTitleB.Text = $"3. Kıyaslama: {oName} · {op} (×{iter})";
            _lblStatusB.Text = rgbMode
                ? $"RGB Aralık Modu ({range.MinR}≤R≤{range.MaxR}, {range.MinG}≤G≤{range.MaxG}, {range.MinB}≤B≤{range.MaxB}) ile {op} uygulandı. 9'luk Kare çapraz açıklıkları da kapatırken 5'lik Artı yalnızca yatay/dikey komşuları birleştirir."
                : $"İkili Mod (Eşik={thresh}) ile {op} (×{iter}) uygulandı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
