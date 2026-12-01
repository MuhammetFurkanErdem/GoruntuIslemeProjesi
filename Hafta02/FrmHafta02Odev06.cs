using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev06 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _polygonPoints = new();
    private bool _isPolygonClosed;
    private bool[,]? _polygonMask;
    private int[] _regionHist = new int[256];
    private int _x1 = 30;
    private int _x2 = 225;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly PictureBox _pbRegionHist;
    private readonly RadioButton _rbModeBrightness;
    private readonly RadioButton _rbModeContrastHist;
    private readonly RadioButton _rbModeContrastFormula;
    private readonly RadioButton _rbModeColorShift;

    private readonly TrackBar _trkBrightness;
    private readonly Label _lblBrightnessVal;
    private readonly TrackBar _trkContrastC;
    private readonly Label _lblContrastCVal;
    private readonly TrackBar _trkShiftR;
    private readonly TrackBar _trkShiftG;
    private readonly TrackBar _trkShiftB;
    private readonly Label _lblShiftRgb;
    private readonly Label _lblHistBounds;
    private readonly Label _lblInfo;

    public FrmHafta02Odev06()
    {
        Text = "Hafta 2 — Ödev 6: Kapalı Poligon Bölgesi İçi Parlaklık / Kontrast / Renk Değişimi";
        Size = new Size(1300, 820);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbResult = ModernTheme.CreateImageBox();

        _pbRegionHist = ModernTheme.CreateImageBox();
        _pbRegionHist.Cursor = Cursors.Cross;
        _pbRegionHist.MouseDown += PbRegionHist_MouseDown;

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

        // Üst kontrol barı
        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnClosePoly = ModernTheme.CreateButton("Bölgeyi Kapat", ModernButtonVariant.Accent, width: 124);
        btnClosePoly.Click += (_, _) => ClosePolygon();

        var btnClearPoly = ModernTheme.CreateButton("Poligonu Temizle", ModernButtonVariant.Secondary, width: 132);
        btnClearPoly.Click += (_, _) => ClearPolygon();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => ResetEffects();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta02_odev06_poligon_sonuc.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnClosePoly);
        flowTop.Controls.Add(btnClearPoly);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "POLİGON SEÇİMİ (SOL TIK: KÖŞE EKLE · SAĞ TIK: KAPAT) — RAY-CASTING ALGORİTMASI");

        // Orta alan: Sol+Orta resimler, Sağda işlem kontrolleri ve bölge histogramı
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Resim (Kesikli Poligon Seçimi)", _pbOriginal), 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Bölge İçi İşlenmiş Sonuç", _pbResult), 1, 0);

        // Sağ kontrol paneli
        var rightScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent
        };

        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };

        // Mod Seçimi Kartı
        var modeFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _rbModeBrightness = new RadioButton { Text = "1) Bölge İçi Parlaklık", AutoSize = true, Checked = true };
        _rbModeContrastHist = new RadioButton { Text = "2a) Bölge Histogram Kontrastı (X1/X2)", AutoSize = true };
        _rbModeContrastFormula = new RadioButton { Text = "2b) Bölge Hazır Kontrast Formülü (C)", AutoSize = true };
        _rbModeColorShift = new RadioButton { Text = "3) Bölge İçi Renk Değişimi (R, G, B)", AutoSize = true };

        _rbModeBrightness.CheckedChanged += (_, _) => ApplyRegionEffect();
        _rbModeContrastHist.CheckedChanged += (_, _) => ApplyRegionEffect();
        _rbModeContrastFormula.CheckedChanged += (_, _) => ApplyRegionEffect();
        _rbModeColorShift.CheckedChanged += (_, _) => ApplyRegionEffect();

        modeFlow.Controls.Add(_rbModeBrightness);
        modeFlow.Controls.Add(_rbModeContrastHist);
        modeFlow.Controls.Add(_rbModeContrastFormula);
        modeFlow.Controls.Add(_rbModeColorShift);

        ModernCard cardMode = ModernTheme.CreateToolbarCard(modeFlow, "İŞLEM MODU (YALNIZCA POLİGON İÇİ)");
        cardMode.Margin = new Padding(6, 6, 6, 6);

        // Parlaklık Kartı
        var brightStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        _lblBrightnessVal = new Label { Text = "Parlaklık: +40", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true };
        _trkBrightness = new TrackBar { Minimum = -255, Maximum = 255, Value = 40, TickFrequency = 51, Dock = DockStyle.Fill, AutoSize = false, Height = 30 };
        _trkBrightness.ValueChanged += (_, _) =>
        {
            _lblBrightnessVal.Text = $"Parlaklık: {(_trkBrightness.Value > 0 ? "+" : "")}{_trkBrightness.Value}";
            if (_rbModeBrightness.Checked) ApplyRegionEffect();
        };
        brightStack.Controls.Add(_lblBrightnessVal, 0, 0);
        brightStack.Controls.Add(_trkBrightness, 0, 1);
        ModernCard cardBright = ModernTheme.CreateToolbarCard(brightStack, "1) PARLAKLIK");
        cardBright.Margin = new Padding(6, 0, 6, 6);

        // Kontrast Kartı (Bölge Histogramı + C sürgüsü)
        var contrastStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        var histHost = new Panel { Height = 145, Dock = DockStyle.Fill, BackColor = ModernTheme.CanvasDark, Padding = new Padding(2) };
        histHost.Controls.Add(_pbRegionHist);
        _lblHistBounds = new Label { Text = "Histogram Sol:X1=30  Sağ:X2=225", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true, Padding = new Padding(0, 4, 0, 4) };
        _lblContrastCVal = new Label { Text = "Hazır Formül C: +60", Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, AutoSize = true };
        _trkContrastC = new TrackBar { Minimum = -255, Maximum = 255, Value = 60, TickFrequency = 51, Dock = DockStyle.Fill, AutoSize = false, Height = 30 };
        _trkContrastC.ValueChanged += (_, _) =>
        {
            _lblContrastCVal.Text = $"Hazır Formül C: {(_trkContrastC.Value > 0 ? "+" : "")}{_trkContrastC.Value}";
            if (_rbModeContrastFormula.Checked) ApplyRegionEffect();
        };
        contrastStack.Controls.Add(histHost, 0, 0);
        contrastStack.Controls.Add(_lblHistBounds, 0, 1);
        contrastStack.Controls.Add(_lblContrastCVal, 0, 2);
        contrastStack.Controls.Add(_trkContrastC, 0, 3);
        ModernCard cardContrast = ModernTheme.CreateToolbarCard(contrastStack, "2) KONTRAST (BÖLGE HİSTOGRAMI & FORMÜL)");
        cardContrast.Margin = new Padding(6, 0, 6, 6);

        // Renk Değişimi Kartı (3 TrackBar)
        var colorStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        _lblShiftRgb = new Label { Text = "ΔR: +40   ΔG: 0   ΔB: -20", Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, AutoSize = true };
        _trkShiftR = new TrackBar { Minimum = -255, Maximum = 255, Value = 40, TickFrequency = 51, Dock = DockStyle.Fill, AutoSize = false, Height = 26 };
        _trkShiftG = new TrackBar { Minimum = -255, Maximum = 255, Value = 0, TickFrequency = 51, Dock = DockStyle.Fill, AutoSize = false, Height = 26 };
        _trkShiftB = new TrackBar { Minimum = -255, Maximum = 255, Value = -20, TickFrequency = 51, Dock = DockStyle.Fill, AutoSize = false, Height = 26 };

        EventHandler onRgbShift = (_, _) =>
        {
            _lblShiftRgb.Text = $"ΔR: {_trkShiftR.Value:+#;-#;0}   ΔG: {_trkShiftG.Value:+#;-#;0}   ΔB: {_trkShiftB.Value:+#;-#;0}";
            if (_rbModeColorShift.Checked) ApplyRegionEffect();
        };
        _trkShiftR.ValueChanged += onRgbShift;
        _trkShiftG.ValueChanged += onRgbShift;
        _trkShiftB.ValueChanged += onRgbShift;

        colorStack.Controls.Add(_lblShiftRgb, 0, 0);
        colorStack.Controls.Add(_trkShiftR, 0, 1);
        colorStack.Controls.Add(_trkShiftG, 0, 2);
        colorStack.Controls.Add(_trkShiftB, 0, 3);
        ModernCard cardColor = ModernTheme.CreateToolbarCard(colorStack, "3) RENK DEĞİŞİMİ (R, G, B KAYDIRMA)");
        cardColor.Margin = new Padding(6, 0, 6, 6);

        rightStack.Controls.Add(cardMode, 0, 0);
        rightStack.Controls.Add(cardBright, 0, 1);
        rightStack.Controls.Add(cardContrast, 0, 2);
        rightStack.Controls.Add(cardColor, 0, 3);
        rightScroll.Controls.Add(rightStack);

        bodyGrid.Controls.Add(rightScroll, 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, sol tıkla poligon köşelerini belirleyin ve sağ tıkla (veya 'Bölgeyi Kapat' ile) kapatın.");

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
        ClearPolygon();
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
        _lblInfo.Text = $"Görüntü Yüklendi: {_sourceFast.Width}×{_sourceFast.Height}. Sol tıkla poligon köşeleri ekleyin, sağ tıkla kapatın.";
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null) return;

        if (e.Button == MouseButtons.Right)
        {
            ClosePolygon();
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (_isPolygonClosed)
        {
            _polygonPoints.Clear();
            _isPolygonClosed = false;
            _polygonMask = null;
        }

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        _polygonPoints.Add(pt.Value);
        _pbOriginal.Invalidate();
        _lblInfo.Text = $"Poligon Köşe Sayısı: {_polygonPoints.Count} (En az 3 nokta sonrası sağ tıklayarak kapatın).";
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_polygonPoints.Count == 0 || _pbOriginal.Image is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var screenPts = new PointF[_polygonPoints.Count];
        for (int i = 0; i < _polygonPoints.Count; i++)
        {
            screenPts[i] = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _polygonPoints[i]);
        }

        if (screenPts.Length >= 2)
        {
            using var dashPen = new Pen(Color.FromArgb(250, 204, 21), 2F) { DashStyle = DashStyle.Dash };
            if (_isPolygonClosed && screenPts.Length >= 3)
            {
                using var fill = new SolidBrush(Color.FromArgb(40, 56, 189, 248));
                g.FillPolygon(fill, screenPts);
                g.DrawPolygon(dashPen, screenPts);
            }
            else
            {
                g.DrawLines(dashPen, screenPts);
            }
        }

        using var ptBrush = new SolidBrush(Color.FromArgb(239, 68, 68));
        using var ptBorder = new Pen(Color.White, 1.5F);
        foreach (PointF p in screenPts)
        {
            g.FillEllipse(ptBrush, p.X - 4, p.Y - 4, 8, 8);
            g.DrawEllipse(ptBorder, p.X - 4, p.Y - 4, 8, 8);
        }
    }

    private void ClosePolygon()
    {
        if (_sourceFast is null) return;
        if (_polygonPoints.Count < 3)
        {
            MessageBox.Show(this, "Kapalı bir poligon oluşturmak için en az 3 köşe seçmelisiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _isPolygonClosed = true;
        _polygonMask = GeometryHelper.BuildPolygonMask(_sourceFast.Width, _sourceFast.Height, _polygonPoints);
        _regionHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Gray, _polygonMask);

        var stats = HistogramHelper.ComputeStats(_regionHist);
        _x1 = stats.Min;
        _x2 = Math.Max(stats.Min + 1, stats.Max);
        RedrawRegionHistogram();

        _pbOriginal.Invalidate();
        ApplyRegionEffect();
    }

    private void PbRegionHist_MouseDown(object? sender, MouseEventArgs e)
    {
        if (!_isPolygonClosed || _polygonMask is null) return;

        int tone = HistogramHelper.PictureBoxXToTone(_pbRegionHist, e.X);
        if (e.Button == MouseButtons.Left) _x1 = tone;
        else if (e.Button == MouseButtons.Right) _x2 = tone;
        else return;

        RedrawRegionHistogram();
        _rbModeContrastHist.Checked = true;
        ApplyRegionEffect();
    }

    private void RedrawRegionHistogram()
    {
        _lblHistBounds.Text = $"Histogram Sol:X1={_x1}  Sağ:X2={_x2}";
        var markers = new HistogramMarker[]
        {
            new(_x1, Color.FromArgb(239, 68, 68), $"X1:{_x1}"),
            new(_x2, Color.FromArgb(56, 189, 248), $"X2:{_x2}")
        };
        ImageHelper.SetPictureBoxImage(_pbRegionHist, HistogramHelper.DrawHistogram(_regionHist, 300, 140, HistogramChannel.Gray, markers, (_x1, _x2)));
    }

    private void ApplyRegionEffect()
    {
        if (_sourceFast is null || !_isPolygonClosed || _polygonMask is null) return;

        FastBitmap dst = _sourceFast.Clone();
        int w = dst.Width;
        int h = dst.Height;

        int bright = _trkBrightness.Value;
        double c = _trkContrastC.Value;
        double factor = (259.0 * (c + 255.0)) / (255.0 * (259.0 - c));
        double histScale = (_x2 != _x1) ? 255.0 / (_x2 - _x1) : 1.0;
        int sr = _trkShiftR.Value;
        int sg = _trkShiftG.Value;
        int sb = _trkShiftB.Value;

        int insidePixels = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (!_polygonMask[y, x]) continue;
                insidePixels++;

                _sourceFast.GetPixel(x, y, out byte r, out byte g, out byte b, out byte a);
                int nr = r, ng = g, nb = b;

                if (_rbModeBrightness.Checked)
                {
                    nr = r + bright;
                    ng = g + bright;
                    nb = b + bright;
                }
                else if (_rbModeContrastHist.Checked)
                {
                    nr = (int)Math.Round((r - _x1) * histScale);
                    ng = (int)Math.Round((g - _x1) * histScale);
                    nb = (int)Math.Round((b - _x1) * histScale);
                }
                else if (_rbModeContrastFormula.Checked)
                {
                    nr = (int)Math.Round(factor * (r - 128) + 128);
                    ng = (int)Math.Round(factor * (g - 128) + 128);
                    nb = (int)Math.Round(factor * (b - 128) + 128);
                }
                else if (_rbModeColorShift.Checked)
                {
                    nr = r + sr;
                    ng = g + sg;
                    nb = b + sb;
                }

                dst.SetPixel(x, y, (byte)ImageHelper.Clamp(nr), (byte)ImageHelper.Clamp(ng), (byte)ImageHelper.Clamp(nb), a);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());
        _lblInfo.Text = $"Kapalı Poligon ({_polygonPoints.Count} köşe)  ·  Ray-Casting İç Piksel: {insidePixels:N0}  ·  Dış bölge korundu.";
    }

    private void ClearPolygon()
    {
        _polygonPoints.Clear();
        _isPolygonClosed = false;
        _polygonMask = null;
        _regionHist = new int[256];
        ImageHelper.SetPictureBoxImage(_pbRegionHist, null);
        _pbOriginal.Invalidate();
        if (_sourceFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
        }
    }

    private void ResetEffects()
    {
        _trkBrightness.Value = 0;
        _trkContrastC.Value = 0;
        _trkShiftR.Value = 0;
        _trkShiftG.Value = 0;
        _trkShiftB.Value = 0;
        _x1 = 0;
        _x2 = 255;
        if (_isPolygonClosed)
        {
            RedrawRegionHistogram();
            ApplyRegionEffect();
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        _polygonMask = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
        ImageHelper.SetPictureBoxImage(_pbRegionHist, null);
    }
}
