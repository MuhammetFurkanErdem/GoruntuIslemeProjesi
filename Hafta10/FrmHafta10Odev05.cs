using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta10;

/// <summary>
/// Hafta 10 — Ödev 5 (Son Ödev 4): Bit Shift (Bitsel Kaydırma — Sola &lt;&lt; / Sağa &gt;&gt;, Mantıksal / Dairesel Rotate).
/// Orijinal ve kaydırılmış görüntünün yanında tıklanan pikselin kaydırma öncesi/sonrası 8-bit ikili dönüşümünü canlı gösterir.
/// </summary>
public sealed class FrmHafta10Odev05 : Form
{
    private FastBitmap? _source;
    private FastBitmap? _shiftedOut;
    private Point _inspectedPixel = new(120, 100);

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbShifted = ModernTheme.CreateImageBox();

    private readonly RadioButton _rbLeft;
    private readonly RadioButton _rbRight;
    private readonly RadioButton _rbLogical;
    private readonly RadioButton _rbCircular;
    private readonly TrackBar _tbShift;
    private readonly Label _lblShift;

    private readonly Panel _swatchBefore;
    private readonly Panel _swatchAfter;
    private readonly Label _lblPixelCoord;
    private readonly Label _lblBitR;
    private readonly Label _lblBitG;
    private readonly Label _lblBitB;
    private readonly Label _lblShiftedTitle;
    private readonly Label _lblStatus;

    public FrmHafta10Odev05()
    {
        Text = "Hafta 10 - Ödev 5: Bit Shift (Bitsel Kaydırma & Dairesel Rotate)";
        MinimumSize = new Size(1160, 720);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Kontroller
        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Resim Üret", ModernButtonVariant.Secondary);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _rbLeft = new RadioButton { Text = "Sola Kaydırma (<<)", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2) };
        _rbRight = new RadioButton { Text = "Sağa Kaydırma (>>)", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 12, 2) };

        var dirGroup = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
        dirGroup.Controls.Add(_rbLeft);
        dirGroup.Controls.Add(_rbRight);

        _rbLogical = new RadioButton { Text = "Mantıksal (0 Doldur)", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2) };
        _rbCircular = new RadioButton { Text = "Dairesel (Rotate)", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 12, 2) };

        var modeGroup = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, BackColor = Color.Transparent };
        modeGroup.Controls.Add(_rbLogical);
        modeGroup.Controls.Add(_rbCircular);

        _tbShift = new TrackBar { Minimum = 1, Maximum = 7, Value = 1, TickFrequency = 1, Width = 145, Margin = new Padding(0, 2, 4, 0) };
        _lblShift = new Label { Text = "1 Bit", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample, dirGroup, modeGroup,
            ModernTheme.CreateFieldLabel("Kaydırma Miktarı (1–7):"), _tbShift, _lblShift,
            btnSave
        });

        // 2. Yan Yana Orijinal & Kaydırılmış
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _pbOriginal.Cursor = Cursors.Cross;
        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Görüntü (Bit İncelemek İçin Piksele Tıklayın)", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Bitsel Kaydırılmış Sonuç", _pbShifted, out _lblShiftedTitle), 1, 0);

        // 3. Canlı 8-Bit İkili Dönüşüm Kartı
        var bitPanel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 2, BackColor = Color.Transparent };
        bitPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bitPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        bitPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        bitPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));

        var swatchFlow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent };
        _swatchBefore = new Panel { Size = new Size(28, 28), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(2, 4, 4, 2) };
        _swatchAfter = new Panel { Size = new Size(28, 28), BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(4, 4, 10, 2) };
        _lblPixelCoord = new Label { Text = "Piksel (120, 100)", AutoSize = true, Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 10, 10, 2) };
        swatchFlow.Controls.Add(_lblPixelCoord);
        swatchFlow.Controls.Add(_swatchBefore);
        swatchFlow.Controls.Add(new Label { Text = "→", AutoSize = true, Font = ModernTheme.FontCardTitle, Margin = new Padding(0, 6, 0, 0) });
        swatchFlow.Controls.Add(_swatchAfter);

        _lblBitR = CreateBitLabel(Color.FromArgb(185, 28, 28));
        _lblBitG = CreateBitLabel(Color.FromArgb(21, 128, 61));
        _lblBitB = CreateBitLabel(Color.FromArgb(29, 78, 216));

        bitPanel.Controls.Add(swatchFlow, 0, 0);
        bitPanel.Controls.Add(_lblBitR, 1, 0);
        bitPanel.Controls.Add(_lblBitG, 2, 0);
        bitPanel.Controls.Add(_lblBitB, 3, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Sola (<<) kaydırma 2^n ile çarpma (taşan MSB düşer), Sağa (>>) kaydırma 2^n ile bölme (parlaklık düşüşü) etkisi yapar. Resimde herhangi bir piksele tıklayarak 8-bit dönüşümünü inceleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 10 · Ödev 5 — Bit Shift (Bitsel Kaydırma & Circular Rotate)"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(ModernTheme.CreateToolbarCard(bitPanel, "Seçili Pikselin Canlı 8-Bit İkili (Binary) Kaydırma Dönüşümü"), 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoad.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _source = FastBitmap.FromBitmap(bmp);
            _inspectedPixel = new Point(_source.Width / 2, _source.Height / 2);
            ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
            ApplyShift();
        };
        btnSample.Click += (_, _) => GenerateSample();
        btnSave.Click += (_, _) =>
        {
            if (_shiftedOut is null) return;
            using Bitmap bmp = _shiftedOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta10_odev5_bit_shift.png", this);
        };

        _rbLeft.CheckedChanged += (_, _) => ApplyShift();
        _rbLogical.CheckedChanged += (_, _) => ApplyShift();
        _tbShift.Scroll += (_, _) =>
        {
            _lblShift.Text = $"{_tbShift.Value} Bit";
            ApplyShift();
        };

        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

        GenerateSample();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbShifted.Image?.Dispose();
        };
    }

    private static Label CreateBitLabel(Color color) => new()
    {
        Text = "-", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Consolas", 9.5F, FontStyle.Bold), ForeColor = color, Margin = new Padding(8, 6, 8, 4)
    };

    private void GenerateSample()
    {
        const int w = 440, h = 300;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(40, 82, 138), Color.FromArgb(196, 212, 232), 45F);
            g.FillRectangle(bg, 0, 0, w, h);
            g.FillEllipse(new SolidBrush(Color.FromArgb(90, 178, 122)), 58, 65, 135, 135);
            g.FillRectangle(new SolidBrush(Color.FromArgb(182, 86, 62)), 228, 72, 155, 118);
            g.FillPolygon(new SolidBrush(Color.FromArgb(228, 198, 92)), new[] { new Point(120, 265), new Point(220, 165), new Point(320, 265) });
        }

        _source = FastBitmap.FromBitmap(bmp);
        _inspectedPixel = new Point(125, 130);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyShift();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_source is null || e.Button != MouseButtons.Left) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;
        _inspectedPixel = pt.Value;
        _pbOriginal.Invalidate();
        UpdatePixelInspector();
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_source is null) return;
        PointF? pt = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _inspectedPixel);
        if (pt is null) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.Yellow, 2F);
        e.Graphics.DrawEllipse(pen, pt.Value.X - 6, pt.Value.Y - 6, 12, 12);
        e.Graphics.DrawLine(pen, pt.Value.X - 10, pt.Value.Y, pt.Value.X + 10, pt.Value.Y);
        e.Graphics.DrawLine(pen, pt.Value.X, pt.Value.Y - 10, pt.Value.X, pt.Value.Y + 10);
    }

    private void ApplyShift()
    {
        if (_source is null) return;
        int n = _tbShift.Value;
        bool left = _rbLeft.Checked;
        bool circular = _rbCircular.Checked;

        _shiftedOut = BitwiseHelper.ApplyBitShift(_source, n, left, circular);
        ImageHelper.SetPictureBoxImage(_pbShifted, _shiftedOut.ToBitmap());

        string arrow = left ? "<<" : ">>";
        string modeName = circular ? "Dairesel Rotate" : "Mantıksal (0 Doldur)";
        _lblShiftedTitle.Text = $"2. Bit Shift ({arrow} {n} Bit · {modeName})";
        _lblStatus.Text = $"Tüm pikseller {n} bit {(left ? "sola (<<)" : "sağa (>>)")} [{modeName}] kaydırıldı.";
        UpdatePixelInspector();
    }

    private void UpdatePixelInspector()
    {
        if (_source is null || _shiftedOut is null) return;
        int x = Math.Clamp(_inspectedPixel.X, 0, _source.Width - 1);
        int y = Math.Clamp(_inspectedPixel.Y, 0, _source.Height - 1);

        _source.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
        _shiftedOut.GetPixel(x, y, out byte r2, out byte g2, out byte b2);

        string op = _rbLeft.Checked ? $"«{_tbShift.Value}" : $"»{_tbShift.Value}";
        _lblPixelCoord.Text = $"Piksel ({x}, {y})";
        _swatchBefore.BackColor = Color.FromArgb(r1, g1, b1);
        _swatchAfter.BackColor = Color.FromArgb(r2, g2, b2);

        _lblBitR.Text = $"R: {r1,3} ({BitwiseHelper.ToBinary8(r1)}) {op} {r2,3} ({BitwiseHelper.ToBinary8(r2)})";
        _lblBitG.Text = $"G: {g1,3} ({BitwiseHelper.ToBinary8(g1)}) {op} {g2,3} ({BitwiseHelper.ToBinary8(g2)})";
        _lblBitB.Text = $"B: {b1,3} ({BitwiseHelper.ToBinary8(b1)}) {op} {b2,3} ({BitwiseHelper.ToBinary8(b2)})";
    }
}
