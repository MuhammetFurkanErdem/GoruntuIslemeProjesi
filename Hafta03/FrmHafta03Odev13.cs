using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev13 : Form
{
    private FastBitmap? _sourceFast;
    private bool _isDragging;
    private Point _dragStartImg;
    private Rectangle _cropRect = Rectangle.Empty;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbCropped;
    private readonly Label _lblSelection;
    private readonly Label _lblInfo;

    public FrmHafta03Odev13()
    {
        Text = "Hafta 3 — Ödev 13: Mouse Takip Eden Kesikli Çizgiyle Kırpma";
        Size = new Size(1220, 740);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.MouseMove += PbOriginal_MouseMove;
        _pbOriginal.MouseUp += PbOriginal_MouseUp;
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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnKirp = ModernTheme.CreateButton("Kırp", ModernButtonVariant.Primary, width: 86);
        btnKirp.Click += (_, _) => ExecuteCrop();

        var btnSifirla = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary, width: 122);
        btnSifirla.Click += (_, _) => ClearSelection();

        var btnKaydet = ModernTheme.CreateButton("Kırpılanı Kaydet", ModernButtonVariant.Secondary, width: 132);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCropped.Image, "hafta03_odev13_kirpma.png", this);

        _lblSelection = new Label
        {
            Text = "Seçili Alan: -",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(14, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnKirp);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblSelection);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "CANLI KESİKLİ ÇİZGİ + 8 TUTAMAÇLI KIRPMA ÇERÇEVESİ");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Basılı Tutup Sürükleyerek Seçin)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Kırpılmış Görüntü", _pbCropped));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, mouse sol tuşunu basılı tutup sürükleyerek kırpma alanını seçin; bırakınca otomatik kırpılır.");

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
        ClearSelection();
    }

    private void ClearSelection()
    {
        _isDragging = false;
        _cropRect = Rectangle.Empty;
        _lblSelection.Text = "Seçili Alan: -";
        ImageHelper.SetPictureBoxImage(_pbCropped, null);
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        _isDragging = true;
        _dragStartImg = pt.Value;
        _cropRect = new Rectangle(pt.Value, new Size(1, 1));
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDragging || _sourceFast is null) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location, clampToBounds: true);
        if (pt is null) return;

        int x = Math.Min(_dragStartImg.X, pt.Value.X);
        int y = Math.Min(_dragStartImg.Y, pt.Value.Y);
        int w = Math.Abs(pt.Value.X - _dragStartImg.X) + 1;
        int h = Math.Abs(pt.Value.Y - _dragStartImg.Y) + 1;

        _cropRect = new Rectangle(x, y, w, h);
        _lblSelection.Text = $"Seçili Alan: ({x},{y}) · {w} × {h} px";
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        _pbOriginal.Invalidate();

        if (_cropRect.Width >= 2 && _cropRect.Height >= 2)
        {
            ExecuteCrop();
        }
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_cropRect.IsEmpty || _pbOriginal.Image is null) return;

        RectangleF disp = ImageHelper.GetImageDisplayRectangle(_pbOriginal);
        PointF tl = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_cropRect.Left, _cropRect.Top));
        PointF br = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_cropRect.Right, _cropRect.Bottom));
        var sel = RectangleF.FromLTRB(tl.X, tl.Y, br.X, br.Y);

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Seçili alan dışını hafifçe karart
        using (var dimBrush = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
        {
            g.FillRectangle(dimBrush, disp.Left, disp.Top, disp.Width, Math.Max(0, sel.Top - disp.Top));
            g.FillRectangle(dimBrush, disp.Left, sel.Bottom, disp.Width, Math.Max(0, disp.Bottom - sel.Bottom));
            g.FillRectangle(dimBrush, disp.Left, sel.Top, Math.Max(0, sel.Left - disp.Left), sel.Height);
            g.FillRectangle(dimBrush, sel.Right, sel.Top, Math.Max(0, disp.Right - sel.Right), sel.Height);
        }

        // Kesikli çizgili çerçeve
        using var dashPen = new Pen(Color.White, 1.8F) { DashStyle = DashStyle.Dash };
        using var underPen = new Pen(Color.FromArgb(180, 15, 23, 42), 2.6F);
        g.DrawRectangle(underPen, sel.X, sel.Y, sel.Width, sel.Height);
        g.DrawRectangle(dashPen, sel.X, sel.Y, sel.Width, sel.Height);

        // 8 tutamaç noktası (4 köşe + 4 kenar ortası)
        float midX = sel.Left + sel.Width / 2f;
        float midY = sel.Top + sel.Height / 2f;
        PointF[] handles =
        [
            new(sel.Left, sel.Top), new(midX, sel.Top), new(sel.Right, sel.Top),
            new(sel.Left, midY), new(sel.Right, midY),
            new(sel.Left, sel.Bottom), new(midX, sel.Bottom), new(sel.Right, sel.Bottom)
        ];

        using var hFill = new SolidBrush(Color.FromArgb(56, 189, 248));
        using var hBorder = new Pen(Color.White, 1.4F);
        foreach (PointF h in handles)
        {
            g.FillRectangle(hFill, h.X - 4, h.Y - 4, 8, 8);
            g.DrawRectangle(hBorder, h.X - 4, h.Y - 4, 8, 8);
        }
    }

    private void ExecuteCrop()
    {
        if (_sourceFast is null || _cropRect.IsEmpty) return;

        int x0 = Math.Clamp(_cropRect.Left, 0, _sourceFast.Width - 1);
        int y0 = Math.Clamp(_cropRect.Top, 0, _sourceFast.Height - 1);
        int cw = Math.Clamp(_cropRect.Width, 1, _sourceFast.Width - x0);
        int ch = Math.Clamp(_cropRect.Height, 1, _sourceFast.Height - y0);

        var dst = new FastBitmap(cw, ch);
        for (int y = 0; y < ch; y++)
        {
            for (int x = 0; x < cw; x++)
            {
                _sourceFast.GetPixel(x0 + x, y0 + y, out byte r, out byte g, out byte b, out byte a);
                dst.SetPixel(x, y, r, g, b, a);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbCropped, dst.ToBitmap());
        _lblInfo.Text = $"Kırpma tamamlandı: ({x0},{y0}) başlangıçlı {cw} × {ch} piksel aktarıldı.";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbCropped, null);
    }
}
