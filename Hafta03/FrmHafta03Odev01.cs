using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev01 : Form
{
    private FastBitmap? _sourceFast;
    private int _offsetX;
    private int _offsetY;

    // Mod A: İki noktaya tıklayarak taşıma
    private Point? _clickP1;
    private Point? _clickP2;

    // Mod B: Basılı tutarak canlı taşıma
    private bool _isDragging;
    private Point _dragStartImg;
    private int _dragBaseOffsetX;
    private int _dragBaseOffsetY;

    private readonly RadioButton _rbTwoClick;
    private readonly RadioButton _rbDragLive;
    private readonly PictureBox _pbCanvas;
    private readonly Label _lblOffset;
    private readonly Label _lblInfo;

    public FrmHafta03Odev01()
    {
        Text = "Hafta 3 — Ödev 1: Mouse ile Resmi Taşıma (İki Tık & Canlı Sürükleme)";
        Size = new Size(1160, 740);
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

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetTranslation();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 86);
        btnKaydet.Margin = new Padding(0, 2, 16, 2);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbCanvas.Image, "hafta03_odev01_tasima.png", this);

        _rbTwoClick = new RadioButton { Text = "a) İki Noktaya Tıklayarak Taşı (Tx = x2 - x1, Ty = y2 - y1)", AutoSize = true, Checked = true, Margin = new Padding(4, 8, 16, 4) };
        _rbDragLive = new RadioButton { Text = "b) Mouse Basılı Tutarak Canlı Taşı", AutoSize = true, Margin = new Padding(4, 8, 12, 4) };
        _rbTwoClick.CheckedChanged += (_, _) => OnModeChanged();
        _rbDragLive.CheckedChanged += (_, _) => OnModeChanged();

        _lblOffset = new Label
        {
            Text = "Tx = 0, Ty = 0",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(10, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_rbTwoClick);
        flowTop.Controls.Add(_rbDragLive);
        flowTop.Controls.Add(_lblOffset);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "ÖTELEME / TAŞIMA MODLARI");
        ModernCard canvasCard = ModernTheme.CreateImageCard("Etkileşimli Taşıma Tuvali", _pbCanvas);
        canvasCard.Margin = new Padding(0, 4, 0, 6);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin. Mod (a)'da 1. ve 2. noktaya tıklayın; Mod (b)'de mouse ile basılı tutup sürükleyin.");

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

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ResetTranslation();
    }

    private void OnModeChanged()
    {
        _clickP1 = null;
        _clickP2 = null;
        _isDragging = false;
        _pbCanvas.Cursor = _rbDragLive.Checked ? Cursors.SizeAll : Cursors.Cross;
        _pbCanvas.Invalidate();
    }

    private void ResetTranslation()
    {
        _offsetX = 0;
        _offsetY = 0;
        _clickP1 = null;
        _clickP2 = null;
        _isDragging = false;
        RenderTranslated();
    }

    private void PbCanvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, e.Location);
        if (pt is null) return;

        if (_rbTwoClick.Checked)
        {
            if (_clickP1 is null || _clickP2 is not null)
            {
                _clickP1 = pt.Value;
                _clickP2 = null;
                _pbCanvas.Invalidate();
                _lblInfo.Text = $"1. Nokta seçildi: ({pt.Value.X}, {pt.Value.Y}). Hedef 2. noktaya tıklayın.";
            }
            else
            {
                _clickP2 = pt.Value;
                int tx = _clickP2.Value.X - _clickP1.Value.X;
                int ty = _clickP2.Value.Y - _clickP1.Value.Y;
                _offsetX += tx;
                _offsetY += ty;
                RenderTranslated();
                _lblInfo.Text = $"Taşıma uygulandı: ΔTx={tx}, ΔTy={ty}  ·  Toplam Konum: ({_offsetX}, {_offsetY})";
            }
        }
        else
        {
            _isDragging = true;
            _dragStartImg = pt.Value;
            _dragBaseOffsetX = _offsetX;
            _dragBaseOffsetY = _offsetY;
        }
    }

    private void PbCanvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDragging || !_rbDragLive.Checked || _sourceFast is null) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, e.Location, clampToBounds: true);
        if (pt is null) return;

        _offsetX = _dragBaseOffsetX + (pt.Value.X - _dragStartImg.X);
        _offsetY = _dragBaseOffsetY + (pt.Value.Y - _dragStartImg.Y);
        RenderTranslated();
    }

    private void PbCanvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            _lblInfo.Text = $"Canlı taşıma tamamlandı: Toplam Tx = {_offsetX}, Ty = {_offsetY}";
        }
    }

    private void PbCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbCanvas.Image is null || !_rbTwoClick.Checked) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_clickP1.HasValue)
        {
            PointF s1 = ImageHelper.ImageToPictureBoxPoint(_pbCanvas, _clickP1.Value);
            DrawSmallSquare(g, s1, Color.FromArgb(239, 68, 68));

            if (_clickP2.HasValue)
            {
                PointF s2 = ImageHelper.ImageToPictureBoxPoint(_pbCanvas, _clickP2.Value);
                using var pen = new Pen(Color.FromArgb(56, 189, 248), 2F) { DashStyle = DashStyle.Dash };
                g.DrawLine(pen, s1, s2);
                DrawSmallSquare(g, s2, Color.FromArgb(34, 197, 94));
            }
        }
    }

    private static void DrawSmallSquare(Graphics g, PointF center, Color color)
    {
        var rect = new RectangleF(center.X - 5, center.Y - 5, 10, 10);
        using var fill = new SolidBrush(color);
        using var border = new Pen(Color.White, 1.5F);
        g.FillRectangle(fill, rect);
        g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
    }

    private void RenderTranslated()
    {
        _lblOffset.Text = $"Tx = {_offsetX}, Ty = {_offsetY}";
        if (_sourceFast is null) return;

        int w = _sourceFast.Width;
        int h = _sourceFast.Height;
        var dst = new FastBitmap(w, h);
        dst.Fill(20, 24, 34);

        // Manuel piksel döngüsü ile öteleme (x' = x + Tx, y' = y + Ty)
        for (int y = 0; y < h; y++)
        {
            int dstY = y + _offsetY;
            if (dstY < 0 || dstY >= h) continue;

            for (int x = 0; x < w; x++)
            {
                int dstX = x + _offsetX;
                if (dstX < 0 || dstX >= w) continue;

                _sourceFast.GetPixel(x, y, out byte r, out byte g, out byte b, out byte a);
                dst.SetPixel(dstX, dstY, r, g, b, a);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbCanvas, dst.ToBitmap());
        _pbCanvas.Invalidate();
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbCanvas, null);
    }
}
