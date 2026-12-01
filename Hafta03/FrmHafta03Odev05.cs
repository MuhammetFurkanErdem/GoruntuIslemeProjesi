using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev05 : Form
{
    private FastBitmap? _sourceFast;
    private Point? _corner1;
    private Point? _corner2;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbCropped;
    private readonly Label _lblRectInfo;
    private readonly Label _lblInfo;

    public FrmHafta03Odev05()
    {
        Text = "Hafta 3 — Ödev 5: Mouse ile İki Noktaya Tıklayarak Dikdörtgen Kırpma";
        Size = new Size(1200, 740);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbCropped = ModernTheme.CreateImageBox();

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

        var btnSifirla = ModernTheme.CreateButton("Seçimi Sıfırla", ModernButtonVariant.Secondary, width: 118);
        btnSifirla.Click += (_, _) => ResetSelection();

        var btnKaydet = ModernTheme.CreateButton("Kırpılanı Kaydet", ModernButtonVariant.Secondary, width: 130);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCropped.Image, "hafta03_odev05_kirpma.png", this);

        _lblRectInfo = new Label
        {
            Text = "Köşe 1: (-)  |  Köşe 2: (-)",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblRectInfo);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "İKİ KÖŞE TIKLAMASI İLE DİKDÖRTGEN KIRPMA");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (2 Köşeye Tıklayın)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Kırpılmış Görüntü", _pbCropped));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin ve sol tarafta iki köşe noktasına tıklayarak kırmızı dikdörtgen içini kırpın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(split, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        Shown += (_, _) => { if (split.Width > 100) split.SplitterDistance = split.Width / 2; };
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ResetSelection();
    }

    private void ResetSelection()
    {
        _corner1 = null;
        _corner2 = null;
        _lblRectInfo.Text = "Köşe 1: (-)  |  Köşe 2: (-)";
        ImageHelper.SetPictureBoxImage(_pbCropped, null);
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        if (_corner1 is null || _corner2 is not null)
        {
            _corner1 = pt.Value;
            _corner2 = null;
            _lblRectInfo.Text = $"Köşe 1: ({pt.Value.X}, {pt.Value.Y})  |  Köşe 2: (tıklayın)";
            _pbOriginal.Invalidate();
        }
        else
        {
            _corner2 = pt.Value;
            _pbOriginal.Invalidate();
            CropBetween(_corner1.Value, _corner2.Value);
        }
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbOriginal.Image is null || _corner1 is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        PointF s1 = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _corner1.Value);

        if (_corner2.HasValue)
        {
            PointF s2 = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _corner2.Value);
            float left = Math.Min(s1.X, s2.X);
            float top = Math.Min(s1.Y, s2.Y);
            float w = Math.Abs(s2.X - s1.X);
            float h = Math.Abs(s2.Y - s1.Y);

            using var fill = new SolidBrush(Color.FromArgb(35, 239, 68, 68));
            using var pen = new Pen(Color.FromArgb(239, 68, 68), 2F);
            g.FillRectangle(fill, left, top, w, h);
            g.DrawRectangle(pen, left, top, w, h);

            DrawCornerDot(g, s2);
        }

        DrawCornerDot(g, s1);
    }

    private static void DrawCornerDot(Graphics g, PointF p)
    {
        using var fill = new SolidBrush(Color.FromArgb(239, 68, 68));
        using var border = new Pen(Color.White, 1.5F);
        g.FillEllipse(fill, p.X - 4, p.Y - 4, 8, 8);
        g.DrawEllipse(border, p.X - 4, p.Y - 4, 8, 8);
    }

    private void CropBetween(Point p1, Point p2)
    {
        if (_sourceFast is null) return;

        int x1 = Math.Min(p1.X, p2.X);
        int y1 = Math.Min(p1.Y, p2.Y);
        int x2 = Math.Max(p1.X, p2.X);
        int y2 = Math.Max(p1.Y, p2.Y);

        int cropW = Math.Max(1, x2 - x1 + 1);
        int cropH = Math.Max(1, y2 - y1 + 1);

        var dst = new FastBitmap(cropW, cropH);

        // Manuel piksel döngüsü ile kırpma
        for (int y = 0; y < cropH; y++)
        {
            for (int x = 0; x < cropW; x++)
            {
                _sourceFast.GetPixel(x1 + x, y1 + y, out byte r, out byte g, out byte b, out byte a);
                dst.SetPixel(x, y, r, g, b, a);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbCropped, dst.ToBitmap());
        _lblRectInfo.Text = $"Köşe 1: ({x1},{y1})  |  Köşe 2: ({x2},{y2})  |  Boyut: {cropW}×{cropH}";
        _lblInfo.Text = $"Kırpma tamamlandı: ({x1},{y1})–({x2},{y2}) arası {cropW} × {cropH} piksel aktarıldı.";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbCropped, null);
    }
}
