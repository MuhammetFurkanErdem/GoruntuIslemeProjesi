using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta06;

public sealed class FrmHafta06Odev04 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _polyPoints = new();
    private bool _isClosed;
    private bool _isRectDragging;
    private Point _rectStart;
    private Rectangle _rectSel = Rectangle.Empty;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly RadioButton _rbPoly;
    private readonly RadioButton _rbRect;
    private readonly RadioButton _rbSharpConv;
    private readonly RadioButton _rbSharpMean;
    private readonly RadioButton _rbSharpGauss;
    private readonly RadioButton _rbBlurMean;
    private readonly RadioButton _rbBlurMedian;
    private readonly RadioButton _rbBlurGauss;
    private readonly Label _lblInfo;

    public FrmHafta06Odev04()
    {
        Text = "Hafta 6 — Ödev 4: Poligon İçi Netleştirme, Dışı Bulanıklaştırma";
        Size = new Size(1280, 790);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.MouseMove += PbOriginal_MouseMove;
        _pbOriginal.MouseUp += PbOriginal_MouseUp;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbResult = ModernTheme.CreateImageBox();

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

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnUygula = ModernTheme.CreateButton("İçi Netleştir / Dışı Bulanıklaştır", ModernButtonVariant.Primary, width: 225);
        btnUygula.Click += (_, _) => ApplyInsideSharpOutsideBlur();

        var btnTemizle = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary, width: 120);
        btnTemizle.Click += (_, _) => ClearSelection();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta06_odev04_ic_net_dis_bulanik.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnTemizle);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "POLİGON İÇİ NETLEŞTİRME & DIŞI BULANIKLAŞTIRMA (W6 SLAYT 30)");

        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Poligon / Dikdörtgen Seçin)", _pbOriginal), 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("İçi Net — Dışı Bulanık Sonuç", _pbResult), 1, 0);

        // Sağ panel: Seçim Modu + Netleştirme Algoritmaları + Bulanıklaştırma Algoritmaları
        var rightStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };

        var selFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        _rbPoly = new RadioButton { Text = "Çoklu Nokta Poligon (Sol: Ekle, Sağ: Kapat)", AutoSize = true, Checked = true };
        _rbRect = new RadioButton { Text = "Dikdörtgen Çerçeve", AutoSize = true };
        _rbPoly.CheckedChanged += (_, _) => ClearSelection();
        selFlow.Controls.Add(_rbPoly);
        selFlow.Controls.Add(_rbRect);
        ModernCard cardSel = ModernTheme.CreateToolbarCard(selFlow, "SEÇİM ARACI");
        cardSel.Margin = new Padding(6);

        var sharpFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        _rbSharpConv = new RadioButton { Text = "Konvolüsyon Matrisi (0, -2, 11) / 3", AutoSize = true, Checked = true };
        _rbSharpMean = new RadioButton { Text = "Kenar Farkı (Mean Unsharp)", AutoSize = true };
        _rbSharpGauss = new RadioButton { Text = "Kenar Farkı (Gauss Unsharp)", AutoSize = true };
        sharpFlow.Controls.Add(_rbSharpConv);
        sharpFlow.Controls.Add(_rbSharpMean);
        sharpFlow.Controls.Add(_rbSharpGauss);
        ModernCard cardSharp = ModernTheme.CreateToolbarCard(sharpFlow, "NETLEŞTİRME ALGORİTMALARI (İÇ BÖLGE)");
        cardSharp.Margin = new Padding(6, 0, 6, 6);

        var blurFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        _rbBlurMean = new RadioButton { Text = "Ortalama (Mean 7×7)", AutoSize = true, Checked = true };
        _rbBlurMedian = new RadioButton { Text = "Orta Değer (Median 7×7)", AutoSize = true };
        _rbBlurGauss = new RadioButton { Text = "Gauss Yumuşatma (7×7)", AutoSize = true };
        blurFlow.Controls.Add(_rbBlurMean);
        blurFlow.Controls.Add(_rbBlurMedian);
        blurFlow.Controls.Add(_rbBlurGauss);
        ModernCard cardBlur = ModernTheme.CreateToolbarCard(blurFlow, "BULANIKLAŞTIRMA ALGORİTMALARI (DIŞ BÖLGE)");
        cardBlur.Margin = new Padding(6, 0, 6, 6);

        rightStack.Controls.Add(cardSel, 0, 0);
        rightStack.Controls.Add(cardSharp, 0, 1);
        rightStack.Controls.Add(cardBlur, 0, 2);
        bodyGrid.Controls.Add(rightStack, 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, poligon köşelerini tıklayıp sağ tıklayın (veya uygula butonuna basın).");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodyGrid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ClearSelection();
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
    }

    private void ClearSelection()
    {
        _polyPoints.Clear();
        _isClosed = false;
        _isRectDragging = false;
        _rectSel = Rectangle.Empty;
        _pbOriginal.Invalidate();
        if (_sourceFast is not null) ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null) return;

        if (_rbPoly.Checked)
        {
            if (e.Button == MouseButtons.Right) { ApplyInsideSharpOutsideBlur(); return; }
            if (e.Button != MouseButtons.Left) return;

            if (_isClosed) { _polyPoints.Clear(); _isClosed = false; }
            Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
            if (pt is null) return;
            _polyPoints.Add(pt.Value);
            _pbOriginal.Invalidate();
        }
        else if (e.Button == MouseButtons.Left)
        {
            Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
            if (pt is null) return;
            _isRectDragging = true;
            _rectStart = pt.Value;
            _rectSel = new Rectangle(pt.Value, Size.Empty);
            _pbOriginal.Invalidate();
        }
    }

    private void PbOriginal_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isRectDragging || !_rbRect.Checked || _sourceFast is null) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location, clampToBounds: true);
        if (pt is null) return;

        _rectSel = new Rectangle(Math.Min(_rectStart.X, pt.Value.X), Math.Min(_rectStart.Y, pt.Value.Y),
            Math.Abs(pt.Value.X - _rectStart.X), Math.Abs(pt.Value.Y - _rectStart.Y));
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_isRectDragging)
        {
            _isRectDragging = false;
            if (_rectSel.Width >= 4 && _rectSel.Height >= 4) ApplyInsideSharpOutsideBlur();
        }
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbOriginal.Image is null) return;
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_rbPoly.Checked && _polyPoints.Count > 0)
        {
            PointF[] pts = _polyPoints.Select(p => ImageHelper.ImageToPictureBoxPoint(_pbOriginal, p)).ToArray();
            if (pts.Length >= 2)
            {
                using var pen = new Pen(Color.FromArgb(239, 68, 68), 2F);
                if (_isClosed && pts.Length >= 3) g.DrawPolygon(pen, pts);
                else g.DrawLines(pen, pts);
            }
            using var brush = new SolidBrush(Color.FromArgb(239, 68, 68));
            foreach (PointF p in pts) g.FillEllipse(brush, p.X - 3.5f, p.Y - 3.5f, 7, 7);
        }
        else if (_rbRect.Checked && !_rectSel.IsEmpty)
        {
            PointF tl = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_rectSel.Left, _rectSel.Top));
            PointF br = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_rectSel.Right, _rectSel.Bottom));
            using var pen = new Pen(Color.FromArgb(37, 99, 235), 2F);
            g.DrawRectangle(pen, tl.X, tl.Y, br.X - tl.X, br.Y - tl.Y);
        }
    }

    private void ApplyInsideSharpOutsideBlur()
    {
        if (_sourceFast is null) return;

        bool[,] insideMask;
        if (_rbPoly.Checked)
        {
            if (_polyPoints.Count < 3)
            {
                MessageBox.Show(this, "Poligon oluşturmak için en az 3 nokta seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _isClosed = true;
            _pbOriginal.Invalidate();
            insideMask = GeometryHelper.BuildPolygonMask(_sourceFast.Width, _sourceFast.Height, _polyPoints);
        }
        else
        {
            if (_rectSel.Width < 4 || _rectSel.Height < 4)
            {
                MessageBox.Show(this, "Lütfen fare ile bir dikdörtgen bölge seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            insideMask = new bool[_sourceFast.Height, _sourceFast.Width];
            for (int y = _rectSel.Top; y < Math.Min(_sourceFast.Height, _rectSel.Bottom); y++)
                for (int x = _rectSel.Left; x < Math.Min(_sourceFast.Width, _rectSel.Right); x++)
                    insideMask[y, x] = true;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap sharpImg = _rbSharpConv.Checked
                ? FilterHelper.ApplySharpenConvolution(_sourceFast, NormalizationMode.SmartEndpointPreserve).Result
                : FilterHelper.ApplyUnsharpMask(
                    _sourceFast,
                    _rbSharpMean.Checked ? BlurAlgorithm.Mean : BlurAlgorithm.Gaussian,
                    5, 1.6, 1.5, NormalizationMode.SmartEndpointPreserve).Sharpened;

            BlurAlgorithm blurAlgo = _rbBlurMean.Checked ? BlurAlgorithm.Mean : _rbBlurMedian.Checked ? BlurAlgorithm.Median : BlurAlgorithm.Gaussian;
            FastBitmap blurImg = FilterHelper.ApplyBlur(_sourceFast, blurAlgo, 7, 2.3);

            var dst = new FastBitmap(_sourceFast.Width, _sourceFast.Height);
            for (int y = 0; y < dst.Height; y++)
            {
                for (int x = 0; x < dst.Width; x++)
                {
                    if (insideMask[y, x])
                    {
                        sharpImg.GetPixel(x, y, out byte r, out byte g, out byte b);
                        dst.SetPixel(x, y, r, g, b);
                    }
                    else
                    {
                        blurImg.GetPixel(x, y, out byte r, out byte g, out byte b);
                        dst.SetPixel(x, y, r, g, b);
                    }
                }
            }

            ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());
            _lblInfo.Text = $"Tamamlandı: Poligon içi netleştirildi, dışı {blurAlgo} (7×7) ile bulanıklaştırıldı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
    }
}
