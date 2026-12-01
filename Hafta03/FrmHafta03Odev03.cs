using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev03 : Form
{
    private FastBitmap? _sourceFast;
    private Point? _pointA;
    private Point? _pointB;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbMirrored;
    private readonly Label _lblAxis;
    private readonly Label _lblInfo;

    public FrmHafta03Odev03()
    {
        Text = "Hafta 3 — Ödev 3: Tıklanan İki Nokta Ekseninde Aynalama";
        Size = new Size(1200, 740);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbMirrored = ModernTheme.CreateImageBox();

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

        var btnSifirla = ModernTheme.CreateButton("Ekseni Temizle", ModernButtonVariant.Secondary, width: 122);
        btnSifirla.Click += (_, _) => ResetAxis();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 88);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbMirrored.Image, "hafta03_odev03_aynalama.png", this);

        _lblAxis = new Label
        {
            Text = "A: (-)  →  B: (-)   |   θ = -",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblAxis);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "İKİ NOKTA EKSENİNDE AYNALAMA (SOL RESİMDE A VE B NOKTALARINA TIKLAYIN)");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü ve Aynalama Ekseni (A–B)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Aynalanmış Sonuç", _pbMirrored));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin ve soldaki resim üzerinde mouse ile 2 nokta (A ve B) tıklayarak aynalama eksenini çizin.");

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
        ResetAxis();
    }

    private void ResetAxis()
    {
        _pointA = null;
        _pointB = null;
        _lblAxis.Text = "A: (-)  →  B: (-)   |   θ = -";
        _pbOriginal.Invalidate();
        if (_sourceFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbMirrored, _sourceFast.ToBitmap());
        }
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        if (_pointA is null || _pointB is not null)
        {
            _pointA = pt.Value;
            _pointB = null;
            _lblAxis.Text = $"A: ({pt.Value.X}, {pt.Value.Y})  →  B: (2. noktayı tıklayın)";
            _pbOriginal.Invalidate();
        }
        else
        {
            if (pt.Value == _pointA.Value) return;
            _pointB = pt.Value;
            _pbOriginal.Invalidate();
            ApplyMirrorAcrossLine(_pointA.Value, _pointB.Value);
        }
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbOriginal.Image is null || _pointA is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        PointF sa = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _pointA.Value);

        if (_pointB.HasValue)
        {
            PointF sb = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _pointB.Value);

            // Eksen doğrusunu görüntü sınırlarına uzat
            float dx = sb.X - sa.X;
            float dy = sb.Y - sa.Y;
            using (var extPen = new Pen(Color.FromArgb(140, 239, 68, 68), 1.5F) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(extPen, sa.X - dx * 5, sa.Y - dy * 5, sb.X + dx * 5, sb.Y + dy * 5);
            }

            using var linePen = new Pen(Color.FromArgb(239, 68, 68), 2.5F);
            g.DrawLine(linePen, sa, sb);
            DrawNode(g, sb, "B");
        }

        DrawNode(g, sa, "A");
    }

    private static void DrawNode(Graphics g, PointF p, string label)
    {
        using var fill = new SolidBrush(Color.FromArgb(239, 68, 68));
        using var border = new Pen(Color.White, 1.5F);
        using var font = new Font("Consolas", 8.5F, FontStyle.Bold);
        g.FillEllipse(fill, p.X - 5, p.Y - 5, 10, 10);
        g.DrawEllipse(border, p.X - 5, p.Y - 5, 10, 10);
        g.DrawString(label, font, Brushes.Yellow, p.X + 7, p.Y - 8);
    }

    private void ApplyMirrorAcrossLine(Point a, Point b)
    {
        if (_sourceFast is null) return;

        double theta = Math.Atan2(b.Y - a.Y, b.X - a.X);
        double sinT = Math.Sin(theta);
        double cosT = Math.Cos(theta);
        double deg = theta * 180.0 / Math.PI;

        _lblAxis.Text = $"A: ({a.X},{a.Y})  →  B: ({b.X},{b.Y})   |   θ = {deg:0.0}°";

        int w = _sourceFast.Width;
        int h = _sourceFast.Height;
        var dst = new FastBitmap(w, h);
        dst.Fill(18, 22, 32);

        // Yansıma dönüşümü kendisinin tersidir:
        // Δ = (x - x1) sinθ - (y - y1) cosθ
        // x' = x + 2Δ(-sinθ), y' = y + 2Δ(cosθ)
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double delta = (x - a.X) * sinT - (y - a.Y) * cosT;
                double srcX = x + 2.0 * delta * (-sinT);
                double srcY = y + 2.0 * delta * cosT;

                if (GeometryHelper.SampleBilinear(_sourceFast, srcX, srcY, out byte r, out byte g, out byte bv))
                {
                    dst.SetPixel(x, y, r, g, bv);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbMirrored, dst.ToBitmap());
        _lblInfo.Text = $"A({a.X},{a.Y})–B({b.X},{b.Y}) ekseni (θ = {deg:0.0}°) etrafında aynalama tamamlandı.";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbMirrored, null);
    }
}
