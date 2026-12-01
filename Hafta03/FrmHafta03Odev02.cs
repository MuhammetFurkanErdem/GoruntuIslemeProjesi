using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev02 : Form
{
    private enum ShearEdge { None, Top, Bottom, Left, Right }

    private FastBitmap? _originalFast;

    // Kümülatif 2x2 kayıpsız dönüşüm matrisi: [m00 m01; m10 m11]
    private double _m00 = 1.0, _m01 = 0.0;
    private double _m10 = 0.0, _m11 = 1.0;

    // Sürükleme başlangıç matrisi
    private double _base00 = 1.0, _base01 = 0.0;
    private double _base10 = 0.0, _base11 = 1.0;
    private ShearEdge _hoverEdge = ShearEdge.None;
    private ShearEdge _dragEdge = ShearEdge.None;
    private Point _dragStartMouse;

    private readonly PictureBox _pbCanvas;
    private readonly Label _lblMatrix;
    private readonly Label _lblInfo;

    public FrmHafta03Odev02()
    {
        Text = "Hafta 3 — Ödev 2: 4 Kenardan Sürükleyerek Tek PictureBox'ta Kayıpsız Kaydırma (Shearing)";
        Size = new Size(1160, 760);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbCanvas = ModernTheme.CreateImageBox();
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

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla (Orijinal)", ModernButtonVariant.Secondary, width: 132);
        btnSifirla.Click += (_, _) => ResetShear();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 88);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCanvas.Image, "hafta03_odev02_shearing.png", this);

        _lblMatrix = new Label
        {
            Text = "M = [1.00, 0.00 ; 0.00, 1.00]",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblMatrix);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "KAYIPSIZ KÜMÜLATİF KAYDIRMA (ÜST / ALT / SOL / SAĞ KENARLARDAN SÜRÜKLEYİN)");
        ModernCard canvasCard = ModernTheme.CreateImageCard("Tek PictureBox Etkileşimli Shearing Alanı", _pbCanvas);
        canvasCard.Margin = new Padding(0, 4, 0, 6);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin. Üst/Alt kenarlardan yatay (±X), Sol/Sağ kenarlardan dikey (±Y) sürükleyerek kayıpsız eğme yapın.");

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
        ResetShear();
    }

    private void ResetShear()
    {
        _m00 = 1.0; _m01 = 0.0;
        _m10 = 0.0; _m11 = 1.0;
        _dragEdge = ShearEdge.None;
        RenderLosslessSheared();
    }

    private ShearEdge HitTestEdge(Point mouse)
    {
        if (_pbCanvas.Image is null) return ShearEdge.None;
        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        if (disp.Width < 20 || disp.Height < 20) return ShearEdge.None;

        const float band = 28f;
        bool inH = mouse.X >= disp.Left - band && mouse.X <= disp.Right + band;
        bool inV = mouse.Y >= disp.Top - band && mouse.Y <= disp.Bottom + band;

        if (inH && Math.Abs(mouse.Y - disp.Top) <= band) return ShearEdge.Top;
        if (inH && Math.Abs(mouse.Y - disp.Bottom) <= band) return ShearEdge.Bottom;
        if (inV && Math.Abs(mouse.X - disp.Left) <= band) return ShearEdge.Left;
        if (inV && Math.Abs(mouse.X - disp.Right) <= band) return ShearEdge.Right;

        // İç alana tıklandıysa en yakın kenarı seç
        if (disp.Contains(mouse))
        {
            float dTop = mouse.Y - disp.Top;
            float dBottom = disp.Bottom - mouse.Y;
            float dLeft = mouse.X - disp.Left;
            float dRight = disp.Right - mouse.X;
            float min = Math.Min(Math.Min(dTop, dBottom), Math.Min(dLeft, dRight));
            if (min <= 55f)
            {
                if (min == dTop) return ShearEdge.Top;
                if (min == dBottom) return ShearEdge.Bottom;
                if (min == dLeft) return ShearEdge.Left;
                return ShearEdge.Right;
            }
        }

        return ShearEdge.None;
    }

    private void PbCanvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_originalFast is null || e.Button != MouseButtons.Left) return;

        ShearEdge edge = HitTestEdge(e.Location);
        if (edge == ShearEdge.None) return;

        _dragEdge = edge;
        _dragStartMouse = e.Location;
        _base00 = _m00; _base01 = _m01;
        _base10 = _m10; _base11 = _m11;
    }

    private void PbCanvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_originalFast is null) return;

        if (_dragEdge == ShearEdge.None)
        {
            ShearEdge edge = HitTestEdge(e.Location);
            if (_hoverEdge != edge)
            {
                _hoverEdge = edge;
                _pbCanvas.Cursor = edge switch
                {
                    ShearEdge.Top or ShearEdge.Bottom => Cursors.SizeWE,
                    ShearEdge.Left or ShearEdge.Right => Cursors.SizeNS,
                    _ => Cursors.Default
                };
                _pbCanvas.Invalidate();
            }
            return;
        }

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        double refH = Math.Max(80.0, disp.Height);
        double refW = Math.Max(80.0, disp.Width);

        double dx = e.X - _dragStartMouse.X;
        double dy = e.Y - _dragStartMouse.Y;

        double s00 = 1.0, s01 = 0.0, s10 = 0.0, s11 = 1.0;

        switch (_dragEdge)
        {
            case ShearEdge.Top:
                // Üst kenarı sağa çekince üst kısım +X yönünde kayar (y küçükken x artar => shX negatif)
                s01 = Math.Clamp(-dx / refH, -1.6, 1.6);
                break;
            case ShearEdge.Bottom:
                s01 = Math.Clamp(dx / refH, -1.6, 1.6);
                break;
            case ShearEdge.Left:
                s10 = Math.Clamp(-dy / refW, -1.6, 1.6);
                break;
            case ShearEdge.Right:
                s10 = Math.Clamp(dy / refW, -1.6, 1.6);
                break;
        }

        // Kümülatif matris çarpımı: M = S * Base (orijinal pikseller hiç kaybolmaz)
        double n00 = s00 * _base00 + s01 * _base10;
        double n01 = s00 * _base01 + s01 * _base11;
        double n10 = s10 * _base00 + s11 * _base10;
        double n11 = s10 * _base01 + s11 * _base11;

        double det = n00 * n11 - n01 * n10;
        if (Math.Abs(det) < 0.08) return; // Aşırı dejenere olmayı engelle

        _m00 = n00; _m01 = n01;
        _m10 = n10; _m11 = n11;

        RenderLosslessSheared();
    }

    private void PbCanvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_dragEdge != ShearEdge.None)
        {
            _dragEdge = ShearEdge.None;
            _pbCanvas.Invalidate();
        }
    }

    private void PbCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbCanvas.Image is null) return;
        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbCanvas);
        if (disp.IsEmpty) return;

        ShearEdge active = _dragEdge != ShearEdge.None ? _dragEdge : _hoverEdge;
        if (active == ShearEdge.None) return;

        using var pen = new Pen(Color.FromArgb(56, 189, 248), 4F) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        switch (active)
        {
            case ShearEdge.Top:
                e.Graphics.DrawLine(pen, disp.Left + 8, disp.Top + 2, disp.Right - 8, disp.Top + 2);
                break;
            case ShearEdge.Bottom:
                e.Graphics.DrawLine(pen, disp.Left + 8, disp.Bottom - 2, disp.Right - 8, disp.Bottom - 2);
                break;
            case ShearEdge.Left:
                e.Graphics.DrawLine(pen, disp.Left + 2, disp.Top + 8, disp.Left + 2, disp.Bottom - 8);
                break;
            case ShearEdge.Right:
                e.Graphics.DrawLine(pen, disp.Right - 2, disp.Top + 8, disp.Right - 2, disp.Bottom - 8);
                break;
        }
    }

    private void RenderLosslessSheared()
    {
        _lblMatrix.Text = $"M = [{_m00:0.00}, {_m01:0.00} ; {_m10:0.00}, {_m11:0.00}]";
        if (_originalFast is null) return;

        int srcW = _originalFast.Width;
        int srcH = _originalFast.Height;
        double cx = srcW / 2.0;
        double cy = srcH / 2.0;

        // 4 köşenin dönüştürülmüş koordinatlarından kayıpsız hedef boyutunu hesapla
        (double x, double y)[] corners =
        [
            (-cx, -cy),
            (srcW - 1 - cx, -cy),
            (-cx, srcH - 1 - cy),
            (srcW - 1 - cx, srcH - 1 - cy)
        ];

        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;

        foreach ((double ox, double oy) in corners)
        {
            double tx = _m00 * ox + _m01 * oy;
            double ty = _m10 * ox + _m11 * oy;
            if (tx < minX) minX = tx;
            if (tx > maxX) maxX = tx;
            if (ty < minY) minY = ty;
            if (ty > maxY) maxY = ty;
        }

        int dstW = Math.Clamp((int)Math.Ceiling(maxX - minX) + 1, 1, 3200);
        int dstH = Math.Clamp((int)Math.Ceiling(maxY - minY) + 1, 1, 3200);

        double det = _m00 * _m11 - _m01 * _m10;
        if (Math.Abs(det) < 1e-8) return;

        // Ters 2x2 matris
        double inv00 = _m11 / det;
        double inv01 = -_m01 / det;
        double inv10 = -_m10 / det;
        double inv11 = _m00 / det;

        var dst = new FastBitmap(dstW, dstH);
        dst.Fill(18, 22, 32);

        for (int dy = 0; dy < dstH; dy++)
        {
            double ty = dy + minY;
            for (int dx = 0; dx < dstW; dx++)
            {
                double tx = dx + minX;
                double sx = inv00 * tx + inv01 * ty + cx;
                double sy = inv10 * tx + inv11 * ty + cy;

                if (GeometryHelper.SampleBilinear(_originalFast, sx, sy, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(dx, dy, r, g, b);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbCanvas, dst.ToBitmap());
        _lblInfo.Text = $"Orijinal: {srcW}×{srcH}  ·  Kayıpsız Yeni Tuval: {dstW}×{dstH}  ·  Tüm orijinal pikseller korunmaktadır.";
    }

    private void DisposeImages()
    {
        _originalFast = null;
        ImageHelper.SetPictureBoxImage(_pbCanvas, null);
    }
}
