using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev08 : Form
{
    private enum HandleType
    {
        None,
        TopLeft, Top, TopRight,
        Left, Right,
        BottomLeft, Bottom, BottomRight
    }

    private FastBitmap? _originalFast;
    private Bitmap? _scaledBitmap;
    private int _currentW;
    private int _currentH;

    // Tuval üzerinde resmin gösterildiği dikdörtgen (ekran koordinatları)
    private RectangleF _displayRect;
    private RectangleF _previewRect;
    private HandleType _activeHandle = HandleType.None;
    private HandleType _hoverHandle = HandleType.None;
    private Point _dragStartMouse;
    private RectangleF _dragStartRect;

    private readonly Panel _canvasPanel;
    private readonly Label _lblSizeInfo;
    private readonly Label _lblInfo;

    public FrmHafta03Odev08()
    {
        Text = "Hafta 3 — Ödev 8: Köşe ve Kenar Tutamaçlarıyla Etkileşimli Ölçekleme";
        Size = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18, 14, 18, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Orijinal Boyut", ModernButtonVariant.Secondary, width: 118);
        btnSifirla.Click += (_, _) => ResetScale();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 88);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_scaledBitmap, $"hafta03_odev08_olcekleme_{_currentW}x{_currentH}.png", this);

        _lblSizeInfo = new Label
        {
            Text = "Boyut: -",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblSizeInfo);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "8 TUTAMAÇLI ÖLÇEKLEME — KÖŞELER: ORANTILI · KENAR ORTALARI: ORANTISIZ");

        var canvasCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(0, 4, 0, 6),
            BorderRadius = 10
        };

        _canvasPanel = new DoubleBufferedCanvas
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.CanvasDark
        };
        _canvasPanel.Paint += CanvasPanel_Paint;
        _canvasPanel.MouseDown += CanvasPanel_MouseDown;
        _canvasPanel.MouseMove += CanvasPanel_MouseMove;
        _canvasPanel.MouseUp += CanvasPanel_MouseUp;
        _canvasPanel.Resize += (_, _) => RecenterDisplayRect();

        canvasCard.Controls.Add(_canvasPanel);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin. Köşe tutamaçlarından sürükleyince en-boy oranı korunur; kenar ortalarından sürükleyince yatay/dikey orantısız ölçeklenir.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(canvasCard, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalFast = FastBitmap.FromBitmap(loaded);
        ResetScale();
    }

    private void ResetScale()
    {
        if (_originalFast is null) return;
        ApplyManualScale(_originalFast.Width, _originalFast.Height);
    }

    private void ApplyManualScale(int targetW, int targetH)
    {
        if (_originalFast is null) return;

        targetW = Math.Clamp(targetW, 16, 2400);
        targetH = Math.Clamp(targetH, 16, 2400);

        int srcW = _originalFast.Width;
        int srcH = _originalFast.Height;
        var dst = new FastBitmap(targetW, targetH);

        double invX = (srcW - 1.0) / Math.Max(1.0, targetW - 1.0);
        double invY = (srcH - 1.0) / Math.Max(1.0, targetH - 1.0);

        for (int dy = 0; dy < targetH; dy++)
        {
            double sy = dy * invY;
            for (int dx = 0; dx < targetW; dx++)
            {
                double sx = dx * invX;
                if (GeometryHelper.SampleBilinear(_originalFast, sx, sy, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(dx, dy, r, g, b);
                }
            }
        }

        _scaledBitmap?.Dispose();
        _scaledBitmap = dst.ToBitmap();
        _currentW = targetW;
        _currentH = targetH;

        RecenterDisplayRect();
        _lblSizeInfo.Text = $"Orijinal: {srcW}×{srcH}  →  Güncel: {_currentW} × {_currentH} px";
        _canvasPanel.Invalidate();
    }

    private void RecenterDisplayRect()
    {
        if (_scaledBitmap is null || _canvasPanel.ClientSize.Width <= 40 || _canvasPanel.ClientSize.Height <= 40)
        {
            _displayRect = RectangleF.Empty;
            return;
        }

        // Tuvalde rahat çalışma için resmi makul ölçekle ortala
        float maxW = _canvasPanel.ClientSize.Width - 80;
        float maxH = _canvasPanel.ClientSize.Height - 80;
        float fit = Math.Min(1.0f, Math.Min(maxW / _currentW, maxH / _currentH));
        float w = Math.Max(24f, _currentW * fit);
        float h = Math.Max(24f, _currentH * fit);
        float x = (_canvasPanel.ClientSize.Width - w) / 2f;
        float y = (_canvasPanel.ClientSize.Height - h) / 2f;

        _displayRect = new RectangleF(x, y, w, h);
        if (_activeHandle == HandleType.None) _previewRect = _displayRect;
    }

    private Dictionary<HandleType, RectangleF> GetHandleRects(RectangleF r)
    {
        const float hs = 10f;
        float half = hs / 2f;
        float midX = r.Left + r.Width / 2f;
        float midY = r.Top + r.Height / 2f;

        return new Dictionary<HandleType, RectangleF>
        {
            [HandleType.TopLeft] = new(r.Left - half, r.Top - half, hs, hs),
            [HandleType.Top] = new(midX - half, r.Top - half, hs, hs),
            [HandleType.TopRight] = new(r.Right - half, r.Top - half, hs, hs),
            [HandleType.Left] = new(r.Left - half, midY - half, hs, hs),
            [HandleType.Right] = new(r.Right - half, midY - half, hs, hs),
            [HandleType.BottomLeft] = new(r.Left - half, r.Bottom - half, hs, hs),
            [HandleType.Bottom] = new(midX - half, r.Bottom - half, hs, hs),
            [HandleType.BottomRight] = new(r.Right - half, r.Bottom - half, hs, hs)
        };
    }

    private HandleType HitTestHandle(Point pt)
    {
        if (_displayRect.IsEmpty) return HandleType.None;
        foreach ((HandleType type, RectangleF rect) in GetHandleRects(_displayRect))
        {
            RectangleF hit = RectangleF.Inflate(rect, 4f, 4f);
            if (hit.Contains(pt)) return type;
        }
        return HandleType.None;
    }

    private void CanvasPanel_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_scaledBitmap is null || e.Button != MouseButtons.Left) return;

        HandleType h = HitTestHandle(e.Location);
        if (h == HandleType.None) return;

        _activeHandle = h;
        _dragStartMouse = e.Location;
        _dragStartRect = _displayRect;
        _previewRect = _displayRect;
    }

    private void CanvasPanel_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_scaledBitmap is null) return;

        if (_activeHandle == HandleType.None)
        {
            HandleType h = HitTestHandle(e.Location);
            if (_hoverHandle != h)
            {
                _hoverHandle = h;
                _canvasPanel.Cursor = h switch
                {
                    HandleType.TopLeft or HandleType.BottomRight => Cursors.SizeNWSE,
                    HandleType.TopRight or HandleType.BottomLeft => Cursors.SizeNESW,
                    HandleType.Top or HandleType.Bottom => Cursors.SizeNS,
                    HandleType.Left or HandleType.Right => Cursors.SizeWE,
                    _ => Cursors.Default
                };
                _canvasPanel.Invalidate();
            }
            return;
        }

        float dx = e.X - _dragStartMouse.X;
        float dy = e.Y - _dragStartMouse.Y;
        float left = _dragStartRect.Left;
        float top = _dragStartRect.Top;
        float right = _dragStartRect.Right;
        float bottom = _dragStartRect.Bottom;
        float aspect = _dragStartRect.Width / Math.Max(1f, _dragStartRect.Height);

        const float minPx = 24f;

        switch (_activeHandle)
        {
            // Kenar ortaları: orantısız (sadece tek eksen)
            case HandleType.Right:
                right = Math.Max(left + minPx, right + dx);
                break;
            case HandleType.Left:
                left = Math.Min(right - minPx, left + dx);
                break;
            case HandleType.Bottom:
                bottom = Math.Max(top + minPx, bottom + dy);
                break;
            case HandleType.Top:
                top = Math.Min(bottom - minPx, top + dy);
                break;

            // Köşeler: en-boy oranı korunur
            case HandleType.BottomRight:
            {
                float newW = Math.Max(minPx, _dragStartRect.Width + dx);
                float newH = newW / aspect;
                right = left + newW;
                bottom = top + newH;
                break;
            }
            case HandleType.TopRight:
            {
                float newW = Math.Max(minPx, _dragStartRect.Width + dx);
                float newH = newW / aspect;
                right = left + newW;
                top = bottom - newH;
                break;
            }
            case HandleType.BottomLeft:
            {
                float newW = Math.Max(minPx, _dragStartRect.Width - dx);
                float newH = newW / aspect;
                left = right - newW;
                bottom = top + newH;
                break;
            }
            case HandleType.TopLeft:
            {
                float newW = Math.Max(minPx, _dragStartRect.Width - dx);
                float newH = newW / aspect;
                left = right - newW;
                top = bottom - newH;
                break;
            }
        }

        _previewRect = RectangleF.FromLTRB(left, top, right, bottom);

        int estW = Math.Max(16, (int)Math.Round(_currentW * (_previewRect.Width / Math.Max(1f, _dragStartRect.Width))));
        int estH = Math.Max(16, (int)Math.Round(_currentH * (_previewRect.Height / Math.Max(1f, _dragStartRect.Height))));
        bool isProportional = _activeHandle is HandleType.TopLeft or HandleType.TopRight or HandleType.BottomLeft or HandleType.BottomRight;
        _lblInfo.Text = $"Önizleme ({(isProportional ? "Orantılı" : "Orantısız")}): Hedef Boyut ≈ {estW} × {estH} px (Bırakınca uygulanır)";

        _canvasPanel.Invalidate();
    }

    private void CanvasPanel_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_activeHandle == HandleType.None || _originalFast is null) return;

        float ratioX = _previewRect.Width / Math.Max(1f, _dragStartRect.Width);
        float ratioY = _previewRect.Height / Math.Max(1f, _dragStartRect.Height);

        int newW = Math.Max(16, (int)Math.Round(_currentW * ratioX));
        int newH = Math.Max(16, (int)Math.Round(_currentH * ratioY));

        _activeHandle = HandleType.None;
        ApplyManualScale(newW, newH);
        _lblInfo.Text = $"Ölçekleme uygulandı: Yeni Boyut = {newW} × {newH} piksel.";
    }

    private void CanvasPanel_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_scaledBitmap is null || _displayRect.IsEmpty) return;

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(_scaledBitmap, _displayRect);

        // Resim çerçevesi ve 8 tutamaç
        RectangleF box = _activeHandle != HandleType.None ? _previewRect : _displayRect;

        using (var framePen = new Pen(Color.FromArgb(56, 189, 248), 1.6F))
        {
            if (_activeHandle != HandleType.None) framePen.DashStyle = DashStyle.Dash;
            g.DrawRectangle(framePen, box.X, box.Y, box.Width, box.Height);
        }

        foreach ((HandleType type, RectangleF rect) in GetHandleRects(box))
        {
            bool isCorner = type is HandleType.TopLeft or HandleType.TopRight or HandleType.BottomLeft or HandleType.BottomRight;
            bool isHot = type == _hoverHandle || type == _activeHandle;

            Color fillColor = isHot
                ? Color.FromArgb(250, 204, 21)
                : isCorner
                    ? Color.FromArgb(56, 189, 248)
                    : Color.White;

            using var fill = new SolidBrush(fillColor);
            using var border = new Pen(Color.FromArgb(15, 23, 42), 1.4F);
            g.FillRectangle(fill, rect);
            g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
        }
    }

    private void DisposeImages()
    {
        _originalFast = null;
        _scaledBitmap?.Dispose();
        _scaledBitmap = null;
    }

    private sealed class DoubleBufferedCanvas : Panel
    {
        public DoubleBufferedCanvas()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }
    }
}
