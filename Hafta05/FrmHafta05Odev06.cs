using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev06 : Form
{
    private FastBitmap? _originalFast;
    private FastBitmap? _canvasFast;       // Kalıcı boyama tamponu
    private FastBitmap? _blurredCache;     // Sıfır donma için önceden hesaplanmış tam bulanık tampon
    private Point? _cursorImgPoint;
    private bool _isPainting;

    private readonly TrackBar _trkSize;
    private readonly Label _lblSizeVal;
    private readonly RadioButton _rbCircle;
    private readonly RadioButton _rbSquare;
    private readonly TrackBar _trkEdge;
    private readonly Label _lblEdgeVal;
    private readonly TrackBar _trkIntensity;
    private readonly Label _lblIntensityVal;
    private readonly ComboBox _cmbAlgorithm;
    private readonly CheckBox _chkPaintMode;
    private readonly PictureBox _pbCanvas;
    private readonly Label _lblInfo;

    public FrmHafta05Odev06()
    {
        Text = "Hafta 5 — Ödev 6: Mouse Takip Eden Etkileşimli Blur Fırçası (Properties > Blur Tool)";
        Size = new Size(1240, 790);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbCanvas = ModernTheme.CreateImageBox();
        _pbCanvas.Cursor = Cursors.Cross;
        _pbCanvas.MouseDown += PbCanvas_MouseDown;
        _pbCanvas.MouseMove += PbCanvas_MouseMove;
        _pbCanvas.MouseUp += (_, _) => _isPainting = false;
        _pbCanvas.MouseLeave += PbCanvas_MouseLeave;
        _pbCanvas.Paint += PbCanvas_Paint;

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

        // Properties > Blur Tool Paneli (W5 Slayt 50-52)
        var propStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => ResetCanvas();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Margin = new Padding(0, 2, 14, 2);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCanvas.Image, "hafta05_odev06_blur_firca.png", this);

        _rbCircle = new RadioButton { Text = "● Daire", AutoSize = true, Checked = true, Margin = new Padding(4, 8, 10, 4) };
        _rbSquare = new RadioButton { Text = "■ Kare", AutoSize = true, Margin = new Padding(0, 8, 14, 4) };

        _cmbAlgorithm = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100, Margin = new Padding(0, 5, 14, 4) };
        _cmbAlgorithm.Items.AddRange(new object[] { "Mean", "Median", "Gauss" });
        _cmbAlgorithm.SelectedIndex = 0;
        _cmbAlgorithm.SelectedIndexChanged += (_, _) => RebuildBlurBuffer();

        _chkPaintMode = new CheckBox { Text = "Sol Tuşla Kalıcı Boya (Kapalıyken Canlı Takip)", AutoSize = true, Checked = false, Margin = new Padding(4, 8, 4, 4) };
        _chkPaintMode.CheckedChanged += (_, _) => ResetCanvas();

        row1.Controls.Add(btnYukle);
        row1.Controls.Add(btnSifirla);
        row1.Controls.Add(btnKaydet);
        row1.Controls.Add(ModernTheme.CreateFieldLabel("Shape:"));
        row1.Controls.Add(_rbCircle);
        row1.Controls.Add(_rbSquare);
        row1.Controls.Add(ModernTheme.CreateFieldLabel("Algoritma:"));
        row1.Controls.Add(_cmbAlgorithm);
        row1.Controls.Add(_chkPaintMode);

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(2, 6, 2, 0), BackColor = Color.Transparent };

        _trkSize = new TrackBar { Minimum = 20, Maximum = 150, Value = 66, TickFrequency = 15, Width = 130, AutoSize = false, Height = 28 };
        _lblSizeVal = new Label { Text = "66 px", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 7, 14, 0) };
        _trkSize.ValueChanged += (_, _) => { _lblSizeVal.Text = $"{_trkSize.Value} px"; _pbCanvas.Invalidate(); };

        _trkEdge = new TrackBar { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 25, Width = 120, AutoSize = false, Height = 28 };
        _lblEdgeVal = new Label { Text = "%100", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 7, 14, 0) };
        _trkEdge.ValueChanged += (_, _) => _lblEdgeVal.Text = $"%{_trkEdge.Value}";

        _trkIntensity = new TrackBar { Minimum = 1, Maximum = 100, Value = 100, TickFrequency = 25, Width = 120, AutoSize = false, Height = 28 };
        _lblIntensityVal = new Label { Text = "%100 (9×9)", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 7, 4, 0) };
        _trkIntensity.Scroll += (_, _) => UpdateIntensityLabel();
        _trkIntensity.MouseUp += (_, _) => RebuildBlurBuffer();
        _trkIntensity.KeyUp += (_, _) => RebuildBlurBuffer();

        row2.Controls.Add(ModernTheme.CreateFieldLabel("Size:"));
        row2.Controls.Add(_trkSize);
        row2.Controls.Add(_lblSizeVal);
        row2.Controls.Add(ModernTheme.CreateFieldLabel("Edge (Yumuşaklık):"));
        row2.Controls.Add(_trkEdge);
        row2.Controls.Add(_lblEdgeVal);
        row2.Controls.Add(ModernTheme.CreateFieldLabel("Intensity:"));
        row2.Controls.Add(_trkIntensity);
        row2.Controls.Add(_lblIntensityVal);

        propStack.Controls.Add(row1, 0, 0);
        propStack.Controls.Add(row2, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(propStack, "PROPERTIES > BLUR TOOL (SIZE · SHAPE · EDGE · INTENSITY · ALGORİTMA)");
        ModernCard canvasCard = ModernTheme.CreateImageCard("Etkileşimli Blur Fırça Tuvali", _pbCanvas);
        canvasCard.Margin = new Padding(0, 4, 0, 6);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin ve fareyi resim üzerinde gezdirin; kırmızı kare/daire içindeki alan anlık bulanıklaşacaktır.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(canvasCard, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetKernelFromIntensity()
    {
        int v = _trkIntensity.Value;
        if (v <= 25) return 3;
        if (v <= 50) return 5;
        if (v <= 75) return 7;
        return 9;
    }

    private void UpdateIntensityLabel()
    {
        int k = GetKernelFromIntensity();
        _lblIntensityVal.Text = $"%{_trkIntensity.Value} ({k}×{k})";
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalFast = FastBitmap.FromBitmap(loaded);
        _canvasFast = _originalFast.Clone();
        RebuildBlurBuffer();
        ImageHelper.SetPictureBoxImage(_pbCanvas, _canvasFast.ToBitmap());
    }

    private void ResetCanvas()
    {
        if (_originalFast is null) return;
        _canvasFast = _originalFast.Clone();
        ImageHelper.SetPictureBoxImage(_pbCanvas, _canvasFast.ToBitmap());
    }

    private void RebuildBlurBuffer()
    {
        UpdateIntensityLabel();
        if (_originalFast is null) return;

        int k = GetKernelFromIntensity();
        BlurAlgorithm algo = _cmbAlgorithm.SelectedIndex switch
        {
            1 => BlurAlgorithm.Median,
            2 => BlurAlgorithm.Gaussian,
            _ => BlurAlgorithm.Mean
        };

        Cursor = Cursors.WaitCursor;
        try
        {
            _blurredCache = FilterHelper.ApplyBlur(_originalFast, algo, k, k / 3.0);
            _lblInfo.Text = $"Blur tamponu hazır: {algo} ({k}×{k}) · Size={_trkSize.Value}px · Edge=%{_trkEdge.Value} · Intensity=%{_trkIntensity.Value}";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void PbCanvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_originalFast is null || _blurredCache is null || e.Button != MouseButtons.Left) return;
        _isPainting = true;
        HandleBrushAt(e.Location);
    }

    private void PbCanvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_originalFast is null || _blurredCache is null) return;
        HandleBrushAt(e.Location);
    }

    private void PbCanvas_MouseLeave(object? sender, EventArgs e)
    {
        _cursorImgPoint = null;
        if (!_chkPaintMode.Checked && _originalFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbCanvas, _originalFast.ToBitmap());
        }
        _pbCanvas.Invalidate();
    }

    private void HandleBrushAt(Point mouseLoc)
    {
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, mouseLoc);
        _cursorImgPoint = pt;
        if (pt is null || _originalFast is null || _blurredCache is null || _canvasFast is null)
        {
            _pbCanvas.Invalidate();
            return;
        }

        if (_chkPaintMode.Checked)
        {
            if (_isPainting)
            {
                ApplyBrushStamp(_canvasFast, _originalFast, _blurredCache, pt.Value, cumulativePaint: true);
                ImageHelper.SetPictureBoxImage(_pbCanvas, _canvasFast.ToBitmap());
            }
            _pbCanvas.Invalidate();
        }
        else
        {
            // Canlı mouse takibi: orijinal üzerine anlık harmanlama (sıfır donma)
            FastBitmap frame = _originalFast.Clone();
            ApplyBrushStamp(frame, _originalFast, _blurredCache, pt.Value, cumulativePaint: false);
            ImageHelper.SetPictureBoxImage(_pbCanvas, frame.ToBitmap());
            _pbCanvas.Invalidate();
        }
    }

    private void ApplyBrushStamp(FastBitmap target, FastBitmap orig, FastBitmap blurred, Point center, bool cumulativePaint)
    {
        double radius = _trkSize.Value / 2.0;
        double edgePct = _trkEdge.Value / 100.0;         // 0..1 (1=%100 merkezden kenara azalır, 0.5=yarıdan sonra azalır, 0=sert)
        double intensityFactor = _trkIntensity.Value / 100.0;
        bool isCircle = _rbCircle.Checked;

        int minX = Math.Max(0, (int)Math.Floor(center.X - radius));
        int maxX = Math.Min(target.Width - 1, (int)Math.Ceiling(center.X + radius));
        int minY = Math.Max(0, (int)Math.Floor(center.Y - radius));
        int maxY = Math.Min(target.Height - 1, (int)Math.Ceiling(center.Y + radius));

        double innerSolidRatio = 1.0 - edgePct; // Edge=100% -> inner=0; Edge=50% -> inner=0.5; Edge=0% -> inner=1.0

        for (int y = minY; y <= maxY; y++)
        {
            double dy = y - center.Y;
            for (int x = minX; x <= maxX; x++)
            {
                double dx = x - center.X;
                double normDist = isCircle
                    ? Math.Sqrt(dx * dx + dy * dy) / Math.Max(1.0, radius)
                    : Math.Max(Math.Abs(dx), Math.Abs(dy)) / Math.Max(1.0, radius);

                if (normDist > 1.0) continue;

                double alpha;
                if (edgePct <= 0.001 || normDist <= innerSolidRatio)
                {
                    alpha = 1.0;
                }
                else
                {
                    alpha = 1.0 - ((normDist - innerSolidRatio) / edgePct);
                    alpha = Math.Clamp(alpha, 0.0, 1.0);
                }

                alpha *= intensityFactor;
                if (cumulativePaint) alpha *= 0.45; // Boyarken yumuşak birikim

                if (cumulativePaint)
                {
                    target.GetPixel(x, y, out byte tr, out byte tg, out byte tb);
                    blurred.GetPixel(x, y, out byte br, out byte bg, out byte bb);
                    target.SetPixel(
                        x, y,
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * br + (1.0 - alpha) * tr)),
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * bg + (1.0 - alpha) * tg)),
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * bb + (1.0 - alpha) * tb)));
                }
                else
                {
                    orig.GetPixel(x, y, out byte or, out byte og, out byte ob);
                    blurred.GetPixel(x, y, out byte br, out byte bg, out byte bb);
                    target.SetPixel(
                        x, y,
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * br + (1.0 - alpha) * or)),
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * bg + (1.0 - alpha) * og)),
                        (byte)ImageHelper.Clamp((int)Math.Round(alpha * bb + (1.0 - alpha) * ob)));
                }
            }
        }
    }

    private void PbCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (_cursorImgPoint is null || _pbCanvas.Image is null) return;

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        if (disp.Width <= 0) return;

        float scale = disp.Width / _pbCanvas.Image.Width;
        float radiusPx = (_trkSize.Value / 2f) * scale;
        PointF sc = ImageHelper.ImageToPictureBoxPoint(_pbCanvas, _cursorImgPoint.Value);

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(239, 68, 68), 2F);

        if (_rbCircle.Checked)
        {
            g.DrawEllipse(pen, sc.X - radiusPx, sc.Y - radiusPx, radiusPx * 2f, radiusPx * 2f);
        }
        else
        {
            g.DrawRectangle(pen, sc.X - radiusPx, sc.Y - radiusPx, radiusPx * 2f, radiusPx * 2f);
        }
    }

    private void DisposeImages()
    {
        _originalFast = null;
        _canvasFast = null;
        _blurredCache = null;
        ImageHelper.SetPictureBoxImage(_pbCanvas, null);
    }
}
