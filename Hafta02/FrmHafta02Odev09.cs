using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev09 : Form
{
    private enum DragHandle { None, X1, PivotM, X2 }

    private FastBitmap? _sourceFast;
    private int[] _origHist = new int[256];

    // Çoklu lineer kontrast sınırları (Slayt 70 Pivot M)
    private int _x1 = 0;
    private int _pivotM = 70;
    private int _x2 = 255;
    private DragHandle _activeHandle = DragHandle.None;

    // Bölgesel ışık artırma dikdörtgeni
    private bool _isSelectingRoi;
    private Point _roiStart;
    private Rectangle _roiRect = Rectangle.Empty;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly PictureBox _pbHist;
    private readonly TrackBar _trkYMid;
    private readonly TrackBar _trkRoiBoost;
    private readonly CheckBox _chkGreenNightVision;
    private readonly Label _lblParams;
    private readonly Label _lblInfo;

    public FrmHafta02Odev09()
    {
        Text = "Hafta 2 — Ödev 9: Gece Görüş / Düşük Işık İyileştirme Algoritması";
        Size = new Size(1280, 810);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.MouseMove += PbOriginal_MouseMove;
        _pbOriginal.MouseUp += PbOriginal_MouseUp;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbResult = ModernTheme.CreateImageBox();

        _pbHist = ModernTheme.CreateImageBox();
        _pbHist.Cursor = Cursors.SizeWE;
        _pbHist.MouseDown += PbHist_MouseDown;
        _pbHist.MouseMove += PbHist_MouseMove;
        _pbHist.MouseUp += (_, _) => _activeHandle = DragHandle.None;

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

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnAutoNight = ModernTheme.CreateButton("Otomatik Gece Görüşü Uygula", ModernButtonVariant.Primary, width: 215);
        btnAutoNight.Click += (_, _) => ApplyAutoNightVisionPreset();

        var btnClearRoi = ModernTheme.CreateButton("Bölgeyi Temizle", ModernButtonVariant.Secondary, width: 125);
        btnClearRoi.Click += (_, _) =>
        {
            _roiRect = Rectangle.Empty;
            _pbOriginal.Invalidate();
            ApplyEnhancement();
        };

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => ResetAll();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta02_odev09_gece_gorusu.png", this);

        _chkGreenNightVision = new CheckBox
        {
            Text = "Klasik Yeşil Gece Görüş Filtresi",
            AutoSize = true,
            Margin = new Padding(10, 8, 4, 4)
        };
        _chkGreenNightVision.CheckedChanged += (_, _) => ApplyEnhancement();

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnAutoNight);
        flowTop.Controls.Add(btnClearRoi);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_chkGreenNightVision);

        // Sürgü satırı
        var rowSliders = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(2, 6, 2, 0),
            BackColor = Color.Transparent
        };

        _trkYMid = new TrackBar { Minimum = 128, Maximum = 240, Value = 195, TickFrequency = 16, Width = 160, AutoSize = false, Height = 28, Margin = new Padding(0, 4, 14, 0) };
        _trkYMid.ValueChanged += (_, _) => ApplyEnhancement();

        _trkRoiBoost = new TrackBar { Minimum = 0, Maximum = 120, Value = 45, TickFrequency = 20, Width = 140, AutoSize = false, Height = 28, Margin = new Padding(0, 4, 14, 0) };
        _trkRoiBoost.ValueChanged += (_, _) => ApplyEnhancement();

        _lblParams = new Label
        {
            Text = "X1=0  |  M(Pivot)=70 → Y_mid=195  |  X2=255",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(6, 7, 4, 0)
        };

        rowSliders.Controls.Add(ModernTheme.CreateFieldLabel("Karanlık Çıkış Hedefi (Y_mid):"));
        rowSliders.Controls.Add(_trkYMid);
        rowSliders.Controls.Add(ModernTheme.CreateFieldLabel("Seçili Bölge Ek Işık:"));
        rowSliders.Controls.Add(_trkRoiBoost);
        rowSliders.Controls.Add(_lblParams);

        var topStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        topStack.Controls.Add(flowTop, 0, 0);
        topStack.Controls.Add(rowSliders, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(topStack, "GECE GÖRÜŞ / DÜŞÜK IŞIK İYİLEŞTİRME (PİVOT M SÜRÜKLEME + BÖLGESEL IŞIK)");

        // Orta: Üstte Orijinal & Sonuç, Altta Sürüklenebilir Histogram
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));
        bodyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));

        var imgRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        imgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        imgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        imgRow.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Mouse Sürükleyerek Bölgesel Işık Alanı Seçebilirsiniz)", _pbOriginal), 0, 0);
        imgRow.Controls.Add(ModernTheme.CreateImageCard("Gece Görüş / İyileştirilmiş Sonuç", _pbResult), 1, 0);

        bodyGrid.Controls.Add(imgRow, 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Sürüklenebilir Histogram — Kırmızı: X1 · Mavi: Orta Pivot M · Yeşil: X2 (Mouse ile sağa/sola sürükleyin)", _pbHist), 0, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Karanlık bir görüntü yükleyin; histogramdaki mavi Pivot M (veya X1/X2) çizgisini sürükleyin ya da 'Otomatik Gece Görüşü Uygula'ya basın.");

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
        _origHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Gray);
        _roiRect = Rectangle.Empty;

        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ApplyAutoNightVisionPreset();
    }

    private void ApplyAutoNightVisionPreset()
    {
        if (_sourceFast is null) return;

        // Kümülatif histogram üzerinden otomatik %2 alt sınır, %60 karanlık pivot M ve %99 üst sınır
        var stats = HistogramHelper.ComputeStats(_origHist);
        long total = Math.Max(1, stats.TotalPixels);
        long acc = 0;
        int p02 = 0, p60 = 64, p99 = 255;
        bool got02 = false, got60 = false;

        for (int i = 0; i < 256; i++)
        {
            acc += _origHist[i];
            double ratio = acc / (double)total;
            if (!got02 && ratio >= 0.01) { p02 = i; got02 = true; }
            if (!got60 && ratio >= 0.60) { p60 = i; got60 = true; }
            if (ratio >= 0.995) { p99 = i; break; }
        }

        _x1 = Math.Clamp(p02, 0, 200);
        _x2 = Math.Clamp(Math.Max(p99, _x1 + 20), 20, 255);
        _pivotM = Math.Clamp(p60, _x1 + 5, _x2 - 5);
        _trkYMid.Value = 195;

        ApplyEnhancement();
    }

    private void PbHist_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        int tone = HistogramHelper.PictureBoxXToTone(_pbHist, e.X);
        int dX1 = Math.Abs(tone - _x1);
        int dM = Math.Abs(tone - _pivotM);
        int dX2 = Math.Abs(tone - _x2);

        if (dM <= dX1 && dM <= dX2) _activeHandle = DragHandle.PivotM;
        else if (dX1 <= dX2) _activeHandle = DragHandle.X1;
        else _activeHandle = DragHandle.X2;

        UpdateHandleFromTone(tone);
    }

    private void PbHist_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_activeHandle == DragHandle.None || _sourceFast is null) return;
        int tone = HistogramHelper.PictureBoxXToTone(_pbHist, e.X);
        UpdateHandleFromTone(tone);
    }

    private void UpdateHandleFromTone(int tone)
    {
        switch (_activeHandle)
        {
            case DragHandle.X1:
                _x1 = Math.Clamp(tone, 0, _pivotM - 2);
                break;
            case DragHandle.PivotM:
                _pivotM = Math.Clamp(tone, _x1 + 2, _x2 - 2);
                break;
            case DragHandle.X2:
                _x2 = Math.Clamp(tone, _pivotM + 2, 255);
                break;
        }

        ApplyEnhancement();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        _isSelectingRoi = true;
        _roiStart = pt.Value;
        _roiRect = new Rectangle(pt.Value, Size.Empty);
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isSelectingRoi || _sourceFast is null) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location, clampToBounds: true);
        if (pt is null) return;

        int x = Math.Min(_roiStart.X, pt.Value.X);
        int y = Math.Min(_roiStart.Y, pt.Value.Y);
        int w = Math.Abs(pt.Value.X - _roiStart.X);
        int h = Math.Abs(pt.Value.Y - _roiStart.Y);
        _roiRect = new Rectangle(x, y, w, h);
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isSelectingRoi) return;
        _isSelectingRoi = false;
        if (_roiRect.Width < 5 || _roiRect.Height < 5) _roiRect = Rectangle.Empty;
        _pbOriginal.Invalidate();
        ApplyEnhancement();
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_roiRect.IsEmpty || _pbOriginal.Image is null) return;

        PointF tl = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_roiRect.Left, _roiRect.Top));
        PointF br = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new PointF(_roiRect.Right, _roiRect.Bottom));
        var rect = RectangleF.FromLTRB(tl.X, tl.Y, br.X, br.Y);

        using var fill = new SolidBrush(Color.FromArgb(40, 34, 197, 94));
        using var pen = new Pen(Color.FromArgb(34, 197, 94), 2F) { DashStyle = DashStyle.Dash };
        e.Graphics.FillRectangle(fill, rect);
        e.Graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
    }

    private void ApplyEnhancement()
    {
        int yMid = _trkYMid.Value;
        _lblParams.Text = $"X1={_x1}  |  M(Pivot)={_pivotM} → Y_mid={yMid}  |  X2={_x2}";

        if (_sourceFast is null) return;

        // Çoklu Lineer Kontrast (Piecewise Linear) LUT
        byte[] lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            double mapped;
            if (v <= _x1) mapped = 0;
            else if (v <= _pivotM) mapped = (v - _x1) * (double)yMid / Math.Max(1, _pivotM - _x1);
            else if (v < _x2) mapped = yMid + (v - _pivotM) * (255.0 - yMid) / Math.Max(1, _x2 - _pivotM);
            else mapped = 255;

            lut[v] = (byte)ImageHelper.Clamp((int)Math.Round(mapped));
        }

        int w = _sourceFast.Width;
        int h = _sourceFast.Height;
        var dst = new FastBitmap(w, h);
        bool greenFilter = _chkGreenNightVision.Checked;
        int roiBoost = _trkRoiBoost.Value;
        bool hasRoi = !_roiRect.IsEmpty;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _sourceFast.GetPixel(x, y, out byte r, out byte g, out byte b, out byte a);
                int nr = lut[r];
                int ng = lut[g];
                int nb = lut[b];

                if (hasRoi && _roiRect.Contains(x, y) && roiBoost > 0)
                {
                    // Seçili bölgede ek parlaklık + hafif gamma açma
                    double gamma = 1.0 - (roiBoost / 220.0);
                    nr = ImageHelper.Clamp((int)Math.Round(Math.Pow(nr / 255.0, gamma) * 255.0) + (roiBoost / 3));
                    ng = ImageHelper.Clamp((int)Math.Round(Math.Pow(ng / 255.0, gamma) * 255.0) + (roiBoost / 3));
                    nb = ImageHelper.Clamp((int)Math.Round(Math.Pow(nb / 255.0, gamma) * 255.0) + (roiBoost / 3));
                }

                if (greenFilter)
                {
                    int lum = ImageHelper.Clamp((int)Math.Round(0.299 * nr + 0.587 * ng + 0.114 * nb));
                    nr = (int)(lum * 0.18);
                    ng = ImageHelper.Clamp((int)(lum * 1.15));
                    nb = (int)(lum * 0.15);
                }

                dst.SetPixel(x, y, (byte)nr, (byte)ng, (byte)nb, a);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbResult, dst.ToBitmap());

        var markers = new HistogramMarker[]
        {
            new(_x1, Color.FromArgb(239, 68, 68), $"X1:{_x1}"),
            new(_pivotM, Color.FromArgb(56, 189, 248), $"M:{_pivotM}"),
            new(_x2, Color.FromArgb(34, 197, 94), $"X2:{_x2}")
        };
        ImageHelper.SetPictureBoxImage(_pbHist, HistogramHelper.DrawHistogram(_origHist, 720, 200, HistogramChannel.Gray, markers, (_x1, _pivotM)));

        string roiInfo = hasRoi ? $" · Bölgesel Işık: {_roiRect.Width}×{_roiRect.Height} (+{roiBoost})" : "";
        _lblInfo.Text = $"Çoklu Lineer: [{_x1},{_pivotM}]→[0,{yMid}] & [{_pivotM},{_x2}]→[{yMid},255]{roiInfo}";
    }

    private void ResetAll()
    {
        _x1 = 0;
        _pivotM = 128;
        _x2 = 255;
        _trkYMid.Value = 128;
        _roiRect = Rectangle.Empty;
        _chkGreenNightVision.Checked = false;
        _pbOriginal.Invalidate();
        ApplyEnhancement();
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
        ImageHelper.SetPictureBoxImage(_pbHist, null);
    }
}
