using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta06;

public sealed class FrmHafta06Odev06 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _polyPoints = new();
    private bool _isClosed;
    private bool _isRectDragging;
    private Point _rectStart;
    private Rectangle _rectSel = Rectangle.Empty;
    private bool _isSwapped; // false: İç=Net / Dış=Bulanık, true: İç=Bulanık / Dış=Net

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly RadioButton _rbPoly;
    private readonly RadioButton _rbRect;
    private readonly ComboBox _cmbSharpAlgo;
    private readonly ComboBox _cmbBlurAlgo;
    private readonly CheckBox _chkShowBoundary;
    private readonly Label _lblSwapStatus;
    private readonly Label _lblInfo;

    public FrmHafta06Odev06()
    {
        Text = "Hafta 6 — Ödev 6: İç/Dış Değiştirilebilir (Swap) Otomatik Bölge Netleştirme & Bulanıklaştırma";
        Size = new Size(1280, 790);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.MouseMove += PbOriginal_MouseMove;
        _pbOriginal.MouseUp += PbOriginal_MouseUp;
        _pbOriginal.Paint += PbOverlay_Paint;

        _pbResult = ModernTheme.CreateImageBox();
        _pbResult.Paint += PbOverlay_Paint;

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

        var btnSwap = ModernTheme.CreateButton("⇄ İç/Dış İşlemleri Değiştir (Swap)", ModernButtonVariant.Accent, width: 235);
        btnSwap.Click += (_, _) => ToggleSwap();

        var btnUygula = ModernTheme.CreateButton("Uygula", ModernButtonVariant.Primary, width: 88);
        btnUygula.Click += (_, _) => ApplyRegionEffects();

        var btnTemizle = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary, width: 118);
        btnTemizle.Click += (_, _) => ClearSelection();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 82);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta06_odev06_swap_bolge.png", this);

        _chkShowBoundary = new CheckBox { Text = "Bölge Kenar Çizgisini Göster", AutoSize = true, Checked = true, Margin = new Padding(8, 8, 4, 4) };
        _chkShowBoundary.CheckedChanged += (_, _) => { _pbOriginal.Invalidate(); _pbResult.Invalidate(); };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnSwap);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnTemizle);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_chkShowBoundary);

        var rowOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(2, 6, 2, 0), BackColor = Color.Transparent };

        _rbPoly = new RadioButton { Text = "Çoklu Nokta (Poligon)", AutoSize = true, Checked = true, Margin = new Padding(4, 6, 12, 2) };
        _rbRect = new RadioButton { Text = "Dikdörtgen", AutoSize = true, Margin = new Padding(0, 6, 14, 2) };
        _rbPoly.CheckedChanged += (_, _) => ClearSelection();

        _cmbSharpAlgo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 175, Margin = new Padding(0, 4, 12, 2) };
        _cmbSharpAlgo.Items.AddRange(new object[] { "Konvolüsyon (0,-2,11)/3", "Unsharp (Mean)", "Unsharp (Gauss)" });
        _cmbSharpAlgo.SelectedIndex = 0;

        _cmbBlurAlgo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115, Margin = new Padding(0, 4, 14, 2) };
        _cmbBlurAlgo.Items.AddRange(new object[] { "Mean (7×7)", "Median (7×7)", "Gauss (7×7)" });
        _cmbBlurAlgo.SelectedIndex = 0;

        _lblSwapStatus = new Label
        {
            Text = "Mod: İÇ = NET  |  DIŞ = BULANIK",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(6, 7, 4, 0)
        };

        rowOptions.Controls.Add(ModernTheme.CreateFieldLabel("Seçim:"));
        rowOptions.Controls.Add(_rbPoly);
        rowOptions.Controls.Add(_rbRect);
        rowOptions.Controls.Add(ModernTheme.CreateFieldLabel("Netleştirme:"));
        rowOptions.Controls.Add(_cmbSharpAlgo);
        rowOptions.Controls.Add(ModernTheme.CreateFieldLabel("Bulanıklaştırma:"));
        rowOptions.Controls.Add(_cmbBlurAlgo);
        rowOptions.Controls.Add(_lblSwapStatus);

        var topStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        topStack.Controls.Add(flowTop, 0, 0);
        topStack.Controls.Add(rowOptions, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(topStack, "OTOMATİK BÖLGE NETLEŞTİRME & BULANIKLAŞTIRMA (TEK TIKLA İÇ/DIŞ SWAP)");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Poligon: Sol Tık Ekle, Sağ Tık Kapat / Dikdörtgen: Sürükle)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("İşlenmiş Sonuç", _pbResult));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, poligon veya dikdörtgen seçin; 'İç/Dış İşlemleri Değiştir (Swap)' ile tek tıkla tersine çevirebilirsiniz.");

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
        _pbResult.Invalidate();
        if (_sourceFast is not null) ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
    }

    private void ToggleSwap()
    {
        _isSwapped = !_isSwapped;
        _lblSwapStatus.Text = _isSwapped
            ? "Mod: İÇ = BULANIK  |  DIŞ = NET (Swap)"
            : "Mod: İÇ = NET  |  DIŞ = BULANIK";

        if ((_rbPoly.Checked && _isClosed && _polyPoints.Count >= 3) || (_rbRect.Checked && _rectSel.Width >= 4 && _rectSel.Height >= 4))
        {
            ApplyRegionEffects();
        }
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null) return;

        if (_rbPoly.Checked)
        {
            if (e.Button == MouseButtons.Right) { ApplyRegionEffects(); return; }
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
            if (_rectSel.Width >= 4 && _rectSel.Height >= 4) ApplyRegionEffects();
        }
    }

    private void PbOverlay_Paint(object? sender, PaintEventArgs e)
    {
        var pb = (PictureBox)sender!;
        if (pb.Image is null) return;
        if (ReferenceEquals(pb, _pbResult) && !_chkShowBoundary.Checked) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_rbPoly.Checked && _polyPoints.Count > 0)
        {
            PointF[] pts = _polyPoints.Select(p => ImageHelper.ImageToPictureBoxPoint(pb, p)).ToArray();
            if (pts.Length >= 2)
            {
                using var pen = new Pen(Color.FromArgb(239, 68, 68), 2F);
                if (_isClosed && pts.Length >= 3) g.DrawPolygon(pen, pts);
                else g.DrawLines(pen, pts);
            }
            if (ReferenceEquals(pb, _pbOriginal))
            {
                using var brush = new SolidBrush(Color.FromArgb(239, 68, 68));
                foreach (PointF p in pts) g.FillEllipse(brush, p.X - 3.5f, p.Y - 3.5f, 7, 7);
            }
        }
        else if (_rbRect.Checked && !_rectSel.IsEmpty)
        {
            PointF tl = ImageHelper.ImageToPictureBoxPoint(pb, new PointF(_rectSel.Left, _rectSel.Top));
            PointF br = ImageHelper.ImageToPictureBoxPoint(pb, new PointF(_rectSel.Right, _rectSel.Bottom));
            using var pen = new Pen(Color.FromArgb(37, 99, 235), 2F);
            g.DrawRectangle(pen, tl.X, tl.Y, br.X - tl.X, br.Y - tl.Y);
        }
    }

    private void ApplyRegionEffects()
    {
        if (_sourceFast is null) return;

        bool[,] insideMask;
        if (_rbPoly.Checked)
        {
            if (_polyPoints.Count < 3)
            {
                MessageBox.Show(this, "Lütfen en az 3 poligon köşesi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _isClosed = true;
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
            FastBitmap sharpImg = _cmbSharpAlgo.SelectedIndex switch
            {
                1 => FilterHelper.ApplyUnsharpMask(_sourceFast, BlurAlgorithm.Mean, 5, 1.6, 1.5, NormalizationMode.SmartEndpointPreserve).Sharpened,
                2 => FilterHelper.ApplyUnsharpMask(_sourceFast, BlurAlgorithm.Gaussian, 5, 1.6, 1.5, NormalizationMode.SmartEndpointPreserve).Sharpened,
                _ => FilterHelper.ApplySharpenConvolution(_sourceFast, NormalizationMode.SmartEndpointPreserve).Result
            };

            BlurAlgorithm blurAlgo = _cmbBlurAlgo.SelectedIndex switch
            {
                1 => BlurAlgorithm.Median,
                2 => BlurAlgorithm.Gaussian,
                _ => BlurAlgorithm.Mean
            };
            FastBitmap blurImg = FilterHelper.ApplyBlur(_sourceFast, blurAlgo, 7, 2.3);

            var dst = new FastBitmap(_sourceFast.Width, _sourceFast.Height);
            for (int y = 0; y < dst.Height; y++)
            {
                for (int x = 0; x < dst.Width; x++)
                {
                    bool useSharp = _isSwapped ? !insideMask[y, x] : insideMask[y, x];
                    FastBitmap pick = useSharp ? sharpImg : blurImg;
                    pick.GetPixel(x, y, out byte r, out byte g, out byte b);
                    dst.SetPixel(x, y, r, g, b);
                }
            }

            ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());
            _pbOriginal.Invalidate();
            _pbResult.Invalidate();
            _lblInfo.Text = $"{_lblSwapStatus.Text}  ·  Net: {_cmbSharpAlgo.SelectedItem}  ·  Bulanık: {_cmbBlurAlgo.SelectedItem}";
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
