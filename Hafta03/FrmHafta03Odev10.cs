using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev10 : Form
{
    private FastBitmap? _originalFast;
    private double _currentAngleDeg;
    private double _dragStartAngleRad;
    private double _dragBaseAngleDeg;
    private double _livePreviewAngleDeg;
    private bool _isDragging;

    private readonly PictureBox _pbCanvas;
    private readonly Label _lblAngle;
    private readonly Label _lblInfo;

    public FrmHafta03Odev10()
    {
        Text = "Hafta 3 — Ödev 10: Mouse Basılı Tutarak Canlı Çerçeveli Döndürme";
        Size = new Size(1160, 750);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbCanvas = ModernTheme.CreateImageBox();
        _pbCanvas.Cursor = Cursors.Hand;
        _pbCanvas.MouseDown += PbCanvas_MouseDown;
        _pbCanvas.MouseMove += PbCanvas_MouseMove;
        _pbCanvas.MouseUp += PbCanvas_MouseUp;
        _pbCanvas.Paint += PbCanvas_Paint;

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

        var btnSifirla = ModernTheme.CreateButton("Sıfırla (0°)", ModernButtonVariant.Secondary, width: 100);
        btnSifirla.Click += (_, _) => ResetRotation();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 88);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCanvas.Image, $"hafta03_odev10_dondurme_{_currentAngleDeg:0}deg.png", this);

        _lblAngle = new Label
        {
            Text = "Açı: 0.0°",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblAngle);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "CANLI ÇERÇEVELİ DÖNDÜRME — SOL TUŞA BASILI TUTUP ÇEVİRİN, BIRAKINCA DÖNDÜRÜLÜR");
        ModernCard canvasCard = ModernTheme.CreateImageCard("Etkileşimli Döndürme Alanı", _pbCanvas);
        canvasCard.Margin = new Padding(0, 4, 0, 6);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin. Mouse sol tuşuna basılı tutup merkez etrafında çevirin; dönen 4 kenarlı çerçeve canlı önizlenir, bırakınca döndürülür.");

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
        ResetRotation();
    }

    private void ResetRotation()
    {
        _currentAngleDeg = 0;
        _livePreviewAngleDeg = 0;
        _isDragging = false;
        _lblAngle.Text = "Açı: 0.0°";
        if (_originalFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbCanvas, _originalFast.ToBitmap());
        }
        _pbCanvas.Invalidate();
    }

    private void PbCanvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_originalFast is null || _pbCanvas.Image is null || e.Button != MouseButtons.Left) return;

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        float cx = disp.Left + disp.Width / 2f;
        float cy = disp.Top + disp.Height / 2f;

        _isDragging = true;
        _dragStartAngleRad = Math.Atan2(e.Y - cy, e.X - cx);
        _dragBaseAngleDeg = _currentAngleDeg;
        _livePreviewAngleDeg = _currentAngleDeg;
        _pbCanvas.Invalidate();
    }

    private void PbCanvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDragging || _pbCanvas.Image is null) return;

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        float cx = disp.Left + disp.Width / 2f;
        float cy = disp.Top + disp.Height / 2f;

        double nowRad = Math.Atan2(e.Y - cy, e.X - cx);
        double deltaDeg = (nowRad - _dragStartAngleRad) * 180.0 / Math.PI;
        _livePreviewAngleDeg = NormalizeAngle(_dragBaseAngleDeg + deltaDeg);

        _lblAngle.Text = $"Canlı Çerçeve Açısı: {_livePreviewAngleDeg:0.0}°";
        _pbCanvas.Invalidate();
    }

    private void PbCanvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isDragging || _originalFast is null) return;
        _isDragging = false;

        _currentAngleDeg = _livePreviewAngleDeg;
        RenderRotatedCropped(_currentAngleDeg);
        _pbCanvas.Invalidate();
    }

    private void PbCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (!_isDragging || _pbCanvas.Image is null) return;

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        if (disp.IsEmpty) return;

        float cx = disp.Left + disp.Width / 2f;
        float cy = disp.Top + disp.Height / 2f;
        double deltaRad = (_livePreviewAngleDeg - _dragBaseAngleDeg) * Math.PI / 180.0;
        double cosA = Math.Cos(deltaRad);
        double sinA = Math.Sin(deltaRad);

        // 4 köşeyi merkez etrafında döndürerek canlı 4 kenarlı çerçeve çiz
        PointF[] baseCorners =
        [
            new(disp.Left, disp.Top),
            new(disp.Right, disp.Top),
            new(disp.Right, disp.Bottom),
            new(disp.Left, disp.Bottom)
        ];

        var rotatedCorners = new PointF[4];
        for (int i = 0; i < 4; i++)
        {
            double dx = baseCorners[i].X - cx;
            double dy = baseCorners[i].Y - cy;
            rotatedCorners[i] = new PointF(
                (float)(cx + dx * cosA - dy * sinA),
                (float)(cy + dx * sinA + dy * cosA));
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var fill = new SolidBrush(Color.FromArgb(30, 56, 189, 248));
        using var framePen = new Pen(Color.FromArgb(250, 204, 21), 2.2F) { DashStyle = DashStyle.Dash };
        g.FillPolygon(fill, rotatedCorners);
        g.DrawPolygon(framePen, rotatedCorners);

        // Merkez işareti ve açı etiketi
        using var centerBrush = new SolidBrush(Color.FromArgb(239, 68, 68));
        g.FillEllipse(centerBrush, cx - 4, cy - 4, 8, 8);

        string angleText = $"{_livePreviewAngleDeg:0.0}°";
        using var font = new Font("Consolas", 11F, FontStyle.Bold);
        SizeF sz = g.MeasureString(angleText, font);
        var tagRect = new RectangleF(cx - sz.Width / 2f - 6, cy - sz.Height - 12, sz.Width + 12, sz.Height + 6);
        using var tagBg = new SolidBrush(Color.FromArgb(210, 15, 23, 42));
        g.FillRectangle(tagBg, tagRect);
        g.DrawString(angleText, font, Brushes.Yellow, tagRect.X + 6, tagRect.Y + 3);
    }

    private void RenderRotatedCropped(double angleDeg)
    {
        if (_originalFast is null) return;

        int w = _originalFast.Width;
        int h = _originalFast.Height;
        double cx = (w - 1) / 2.0;
        double cy = (h - 1) / 2.0;

        double rad = angleDeg * Math.PI / 180.0;
        double cosA = Math.Cos(rad);
        double sinA = Math.Sin(rad);

        var dst = new FastBitmap(w, h);
        dst.Fill(18, 22, 32);

        // Ters haritalama ile döndürme (dışarı taşan kısımlar kırpılır)
        for (int y = 0; y < h; y++)
        {
            double dy = y - cy;
            for (int x = 0; x < w; x++)
            {
                double dx = x - cx;
                double srcX = dx * cosA + dy * sinA + cx;
                double srcY = -dx * sinA + dy * cosA + cy;

                if (GeometryHelper.SampleBilinear(_originalFast, srcX, srcY, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(x, y, r, g, b);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbCanvas, dst.ToBitmap());
        _lblAngle.Text = $"Açı: {angleDeg:0.0}°";
        _lblInfo.Text = $"Döndürme uygulandı ({angleDeg:0.0}° · Boyut: {w}×{h}, dışarı taşan kısımlar kırpıldı).";
    }

    private static double NormalizeAngle(double deg)
    {
        deg %= 360.0;
        if (deg > 180.0) deg -= 360.0;
        if (deg < -180.0) deg += 360.0;
        return deg;
    }

    private void DisposeImages()
    {
        _originalFast = null;
        ImageHelper.SetPictureBoxImage(_pbCanvas, null);
    }
}
