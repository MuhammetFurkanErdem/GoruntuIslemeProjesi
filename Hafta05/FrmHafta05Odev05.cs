using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev05 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _polyPoints = new();
    private bool _isClosed;
    private bool _isRectDragging;
    private Point _rectStart;
    private Rectangle _rectSel = Rectangle.Empty;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly RadioButton _rbPolyMode;
    private readonly RadioButton _rbRectMode;
    private readonly RadioButton _rbMean;
    private readonly RadioButton _rbMedian;
    private readonly RadioButton _rbGauss;
    private readonly ComboBox _cmbKernel;
    private readonly Label _lblInfo;

    public FrmHafta05Odev05()
    {
        Text = "Hafta 5 — Ödev 5: Poligon Seçimli Bina/Nesne Dışını Bulanıklaştırma";
        Size = new Size(1280, 780);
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

        var btnUygula = ModernTheme.CreateButton("Dışı Bulanıklaştır", ModernButtonVariant.Primary, width: 145);
        btnUygula.Click += (_, _) => ApplyOutsideBlur();

        var btnTemizle = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary, width: 120);
        btnTemizle.Click += (_, _) => ClearSelection();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta05_odev05_disi_bulanik.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnTemizle);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "BİNA / NESNE DIŞINI BULANIKLAŞTIRMA (İÇ BÖLGE TAMAMEN NET KALIR)");

        // İçerik: Sol+Orta resimler (%78), Sağ algoritma paneli (%22)
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Nesne Kenarlarını Seçin)", _pbOriginal), 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Arka Planı Bulanıklaştırılmış Sonuç", _pbResult), 1, 0);

        // Sağ Panel (W5 Slayt 49 yerleşimi: Seçim Modu + Bulanıklaştırma Algoritmaları + Matris)
        var rightStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var selFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        _rbPolyMode = new RadioButton { Text = "Çoklu Nokta Poligon (Önerilen)", AutoSize = true, Checked = true };
        _rbRectMode = new RadioButton { Text = "Dikdörtgen Çerçeve", AutoSize = true };
        _rbPolyMode.CheckedChanged += (_, _) => ClearSelection();
        selFlow.Controls.Add(_rbPolyMode);
        selFlow.Controls.Add(_rbRectMode);
        ModernCard cardSel = ModernTheme.CreateToolbarCard(selFlow, "SEÇİM ARACI");
        cardSel.Margin = new Padding(6);

        var algoFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        _rbMean = new RadioButton { Text = "Ortalama (Mean) — Varsayılan", AutoSize = true, Checked = true };
        _rbMedian = new RadioButton { Text = "Orta Değer (Median)", AutoSize = true };
        _rbGauss = new RadioButton { Text = "Gauss Yumuşatma", AutoSize = true };
        algoFlow.Controls.Add(_rbMean);
        algoFlow.Controls.Add(_rbMedian);
        algoFlow.Controls.Add(_rbGauss);
        ModernCard cardAlgo = ModernTheme.CreateToolbarCard(algoFlow, "BULANIKLAŞTIRMA ALGORİTMALARI");
        cardAlgo.Margin = new Padding(6, 0, 6, 6);

        var sizeFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, BackColor = Color.Transparent };
        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9" });
        _cmbKernel.SelectedIndex = 2; // 7x7
        sizeFlow.Controls.Add(ModernTheme.CreateFieldLabel("Matris Boyutu:"));
        sizeFlow.Controls.Add(_cmbKernel);
        ModernCard cardSize = ModernTheme.CreateToolbarCard(sizeFlow, "ÇEKİRDEK BOYUTU");
        cardSize.Margin = new Padding(6, 0, 6, 6);

        rightStack.Controls.Add(cardSel, 0, 0);
        rightStack.Controls.Add(cardAlgo, 0, 1);
        rightStack.Controls.Add(cardSize, 0, 2);
        bodyGrid.Controls.Add(rightStack, 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, bina/nesne etrafını sol tıkla poligon olarak çizin; sağ tık veya 'Dışı Bulanıklaştır' ile uygulayın.");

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

        if (_rbPolyMode.Checked)
        {
            if (e.Button == MouseButtons.Right)
            {
                ApplyOutsideBlur();
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (_isClosed) { _polyPoints.Clear(); _isClosed = false; }
            Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
            if (pt is null) return;

            _polyPoints.Add(pt.Value);
            _pbOriginal.Invalidate();
            _lblInfo.Text = $"Poligon noktaları: {_polyPoints.Count}. Sağ tıklayarak kapatıp dışını bulanıklaştırabilirsiniz.";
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
        if (!_isRectDragging || !_rbRectMode.Checked || _sourceFast is null) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location, clampToBounds: true);
        if (pt is null) return;

        int x = Math.Min(_rectStart.X, pt.Value.X);
        int y = Math.Min(_rectStart.Y, pt.Value.Y);
        _rectSel = new Rectangle(x, y, Math.Abs(pt.Value.X - _rectStart.X), Math.Abs(pt.Value.Y - _rectStart.Y));
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_isRectDragging)
        {
            _isRectDragging = false;
            if (_rectSel.Width >= 4 && _rectSel.Height >= 4) ApplyOutsideBlur();
        }
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbOriginal.Image is null) return;
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_rbPolyMode.Checked && _polyPoints.Count > 0)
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
        else if (_rbRectMode.Checked && !_rectSel.IsEmpty)
        {
            PointF tl = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_rectSel.Left, _rectSel.Top));
            PointF br = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_rectSel.Right, _rectSel.Bottom));
            using var pen = new Pen(Color.FromArgb(37, 99, 235), 2F);
            g.DrawRectangle(pen, tl.X, tl.Y, br.X - tl.X, br.Y - tl.Y);
        }
    }

    private void ApplyOutsideBlur()
    {
        if (_sourceFast is null) return;

        bool[,] insideMask;
        if (_rbPolyMode.Checked)
        {
            if (_polyPoints.Count < 3)
            {
                MessageBox.Show(this, "Poligon oluşturmak için en az 3 köşe noktası tıklayın.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show(this, "Önce fare ile sürükleyerek bir dikdörtgen bölge seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            insideMask = new bool[_sourceFast.Height, _sourceFast.Width];
            for (int y = _rectSel.Top; y < Math.Min(_sourceFast.Height, _rectSel.Bottom); y++)
                for (int x = _rectSel.Left; x < Math.Min(_sourceFast.Width, _rectSel.Right); x++)
                    insideMask[y, x] = true;
        }

        int k = (_cmbKernel.SelectedIndex * 2) + 3;
        BlurAlgorithm algo = _rbMean.Checked ? BlurAlgorithm.Mean : _rbMedian.Checked ? BlurAlgorithm.Median : BlurAlgorithm.Gaussian;

        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap blurred = FilterHelper.ApplyBlur(_sourceFast, algo, k, k / 3.0);
            var result = new FastBitmap(_sourceFast.Width, _sourceFast.Height);

            for (int y = 0; y < result.Height; y++)
            {
                for (int x = 0; x < result.Width; x++)
                {
                    // Poligonun içi net (orijinal), dışı bulanık
                    if (insideMask[y, x])
                    {
                        _sourceFast.GetPixel(x, y, out byte r, out byte g, out byte b);
                        result.SetPixel(x, y, r, g, b);
                    }
                    else
                    {
                        blurred.GetPixel(x, y, out byte r, out byte g, out byte b);
                        result.SetPixel(x, y, r, g, b);
                    }
                }
            }

            ImageHelper.SetPictureBoxImage(_pbResult, result.ToBitmap());
            _lblInfo.Text = $"Tamamlandı: İç bölge orijinal netlikte korundu, dış bölge {algo} ({k}×{k}) ile bulanıklaştırıldı.";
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
