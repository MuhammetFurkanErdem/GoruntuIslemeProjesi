using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 5: Düz ve Dağınık Çizgide Açı Ölçümü: Sobel (2 Matris) vs Compass (8 Matris) (W7 Slayt 39–40).
/// Siyah zeminli etkileşimli çizim tuvali (Düz Çizgi / Serbest Çizgi / Açılı Üret / Resim Yükle)
/// ve çift-açılı dairesel ortalama ile hassas açı & hata kıyaslaması.
/// </summary>
public sealed class FrmHafta07Odev05 : Form
{
    private const int DefaultCanvasW = 580;
    private const int DefaultCanvasH = 400;

    private Bitmap _canvas;
    private bool _isDrawing;
    private Point _startImgPt;
    private Point _lastImgPt;
    private Point _previewImgPt;
    private double? _referenceAngleDeg;
    private string _drawSourceDesc = "Boş tuval";

    private readonly PictureBox _pbCanvas = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbEdgeMap = ModernTheme.CreateImageBox();

    private readonly RadioButton _rbStraightLine;
    private readonly RadioButton _rbFreehand;
    private readonly NumericUpDown _nudGenAngle;
    private readonly NumericUpDown _nudThickness;
    private readonly NumericUpDown _nudThreshold;
    private readonly ComboBox _cmbCompassType;

    private readonly TextBox _txtSobelAci;
    private readonly TextBox _txtCompassAci;
    private readonly TextBox _txtGercekAci;
    private readonly TextBox _txtHataFarki;
    private readonly Label _lblEdgeMapTitle;
    private readonly Label _lblStatus;

    public FrmHafta07Odev05()
    {
        Text = "Hafta 7 - Ödev 5: Çizgi Açı Ölçümü (Sobel vs Compass)";
        MinimumSize = new Size(1160, 720);
        ModernTheme.StyleForm(this);

        _canvas = CreateBlankCanvas();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14),
            BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Kontrol Çubuğu
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        _rbStraightLine = new RadioButton
        {
            Text = "Düz Çizgi Çiz", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2)
        };
        _rbFreehand = new RadioButton
        {
            Text = "Dağınık / Serbest Çizgi Çiz", Checked = false, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 10, 2)
        };

        _nudThickness = new NumericUpDown
        {
            Minimum = 2, Maximum = 24, Value = 8, Width = 50, Margin = new Padding(0, 6, 8, 2)
        };
        _nudGenAngle = new NumericUpDown
        {
            Minimum = 0, Maximum = 179, Value = 48, Width = 56, Margin = new Padding(0, 6, 6, 2)
        };
        var btnGenAngle = ModernTheme.CreateButton("Açılı Düz Çizgi Üret", ModernButtonVariant.Secondary);
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary);
        var btnClear = ModernTheme.CreateButton("Tuvali Temizle", ModernButtonVariant.Secondary);

        _nudThreshold = new NumericUpDown
        {
            Minimum = 15, Maximum = 220, Value = 60, Width = 54, Margin = new Padding(0, 6, 8, 2)
        };
        _cmbCompassType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96, Margin = new Padding(0, 6, 8, 2) };
        _cmbCompassType.Items.AddRange(["Kirsch", "Compass", "Robinson", "Sobel8"]);
        _cmbCompassType.SelectedIndex = 0;

        var btnCalc = ModernTheme.CreateButton("Açıyı Hesapla", ModernButtonVariant.Accent);

        topFlow.Controls.AddRange(new Control[]
        {
            _rbStraightLine, _rbFreehand,
            ModernTheme.CreateFieldLabel("Kalınlık:"), _nudThickness,
            ModernTheme.CreateFieldLabel("Açı (°):"), _nudGenAngle, btnGenAngle,
            btnLoad, btnClear,
            ModernTheme.CreateFieldLabel("Eşik:"), _nudThreshold,
            ModernTheme.CreateFieldLabel("Compass:"), _cmbCompassType,
            btnCalc
        });

        // 2. Orta Alan: Sol Çizim Tuvali + Sağ Kenar Açı Görselleştirme
        var midGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        midGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
        midGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
        midGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _pbCanvas.Cursor = Cursors.Cross;
        _pbCanvas.BackColor = Color.Black;
        midGrid.Controls.Add(ModernTheme.CreateImageCard("Etkileşimli Siyah Çizim Tuvali (Mouse ile Çiz)", _pbCanvas), 0, 0);
        midGrid.Controls.Add(ModernTheme.CreateImageCard("Kenar Açı Haritası (Sobel Sürekli Renkleri)", _pbEdgeMap, out _lblEdgeMapTitle), 1, 0);

        // 3. Alt Ölçüm Kartı (txtSobelAci, txtCompassAci, Referans & Hata Farkı)
        var resultFlow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        for (int c = 0; c < 4; c++) resultFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        resultFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        resultFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _txtSobelAci = CreateMetricBox();
        _txtCompassAci = CreateMetricBox();
        _txtGercekAci = CreateMetricBox();
        _txtHataFarki = CreateMetricBox();

        resultFlow.Controls.Add(ModernTheme.CreateFieldLabel("Sobel (2 Matris) Açısı:"), 0, 0);
        resultFlow.Controls.Add(ModernTheme.CreateFieldLabel("Compass (8 Matris) Açısı:"), 1, 0);
        resultFlow.Controls.Add(ModernTheme.CreateFieldLabel("Gerçek / Referans Açı:"), 2, 0);
        resultFlow.Controls.Add(ModernTheme.CreateFieldLabel("Hata Karşılaştırması:"), 3, 0);

        resultFlow.Controls.Add(_txtSobelAci, 0, 1);
        resultFlow.Controls.Add(_txtCompassAci, 1, 1);
        resultFlow.Controls.Add(_txtGercekAci, 2, 1);
        resultFlow.Controls.Add(_txtHataFarki, 3, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Tuvale mouse ile düz veya serbest çizgi çizin ya da 48° gibi bir açılı çizgi üretip 'Açıyı Hesapla' butonuna basın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 7 · Ödev 5 — Düz ve Dağınık Çizgide Açı Ölçümü: Sobel vs Compass"), 0, 0);
        root.Controls.Add(midGrid, 0, 1);
        root.Controls.Add(ModernTheme.CreateToolbarCard(resultFlow, "Hesaplanan Açı Değerleri (0° = Yatay —, 45° = /, 90° = Dikey |, 135° = \\)"), 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        // Eventler
        _pbCanvas.MouseDown += PbCanvas_MouseDown;
        _pbCanvas.MouseMove += PbCanvas_MouseMove;
        _pbCanvas.MouseUp += PbCanvas_MouseUp;
        _pbCanvas.Paint += PbCanvas_Paint;

        btnGenAngle.Click += (_, _) => GenerateAngledStraightLine((double)_nudGenAngle.Value);
        btnLoad.Click += (_, _) => LoadExternalImage();
        btnClear.Click += (_, _) => ClearCanvas();
        btnCalc.Click += (_, _) => CalculateAngles();

        // Başlangıçta Slayt 39 örneği gibi 48° düz çizgi hazır olsun
        GenerateAngledStraightLine(48.0);

        FormClosed += (_, _) =>
        {
            _pbCanvas.Image?.Dispose();
            _pbEdgeMap.Image?.Dispose();
            _canvas.Dispose();
        };
    }

    private static TextBox CreateMetricBox()
    {
        return new TextBox
        {
            ReadOnly = true,
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 11F, FontStyle.Bold),
            BackColor = ModernTheme.SubtleSurface,
            ForeColor = ModernTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
            Margin = new Padding(6, 2, 10, 4)
        };
    }

    private static Bitmap CreateBlankCanvas()
    {
        var bmp = new Bitmap(DefaultCanvasW, DefaultCanvasH);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        return bmp;
    }

    private void RefreshCanvasDisplay()
    {
        ImageHelper.SetPictureBoxImage(_pbCanvas, (Bitmap)_canvas.Clone());
    }

    private void ClearCanvas()
    {
        _canvas.Dispose();
        _canvas = CreateBlankCanvas();
        _referenceAngleDeg = null;
        _drawSourceDesc = "Temiz tuval";
        RefreshCanvasDisplay();
        ImageHelper.SetPictureBoxImage(_pbEdgeMap, null);
        _txtSobelAci.Text = "-";
        _txtCompassAci.Text = "-";
        _txtGercekAci.Text = "-";
        _txtHataFarki.Text = "-";
        _lblStatus.Text = "Tuval temizlendi. Mouse ile düz veya dağınık çizgi çizebilirsiniz.";
    }

    private void LoadExternalImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;

        _canvas.Dispose();
        _canvas = ImageHelper.CloneAs32bppArgb(bmp);
        _referenceAngleDeg = null;
        _drawSourceDesc = $"Harici resim ({_canvas.Width}×{_canvas.Height})";
        RefreshCanvasDisplay();
        CalculateAngles();
    }

    private void GenerateAngledStraightLine(double angleDeg)
    {
        _canvas.Dispose();
        _canvas = CreateBlankCanvas();

        double rad = angleDeg * Math.PI / 180.0;
        float cx = _canvas.Width / 2F;
        float cy = _canvas.Height / 2F;
        float halfLen = Math.Min(_canvas.Width, _canvas.Height) * 0.39F;

        float dx = (float)(halfLen * Math.Cos(rad));
        float dy = (float)(-halfLen * Math.Sin(rad)); // Standart matematiksel CCW (0° yatay, 45° /, 90° dikey)

        using (var g = Graphics.FromImage(_canvas))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Black);
            using var pen = new Pen(Color.White, (float)_nudThickness.Value)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(pen, cx - dx, cy - dy, cx + dx, cy + dy);
        }

        _referenceAngleDeg = ((angleDeg % 180.0) + 180.0) % 180.0;
        _drawSourceDesc = $"Otomatik Düz Çizgi ({_referenceAngleDeg:0.0}°)";
        RefreshCanvasDisplay();
        CalculateAngles();
    }

    private void PbCanvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, e.Location);
        if (pt is null) return;

        _isDrawing = true;
        _startImgPt = pt.Value;
        _lastImgPt = pt.Value;
        _previewImgPt = pt.Value;

        if (_rbFreehand.Checked)
        {
            _referenceAngleDeg = null;
            _drawSourceDesc = "Serbest / Dağınık Çizgi";
        }
    }

    private void PbCanvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDrawing) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, e.Location);
        if (pt is null) return;

        if (_rbStraightLine.Checked)
        {
            _previewImgPt = pt.Value;
            _pbCanvas.Invalidate();
        }
        else
        {
            using (var g = Graphics.FromImage(_canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.White, (float)_nudThickness.Value)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(pen, _lastImgPt, pt.Value);
            }
            _lastImgPt = pt.Value;
            RefreshCanvasDisplay();
        }
    }

    private void PbCanvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_isDrawing || e.Button != MouseButtons.Left) return;
        _isDrawing = false;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCanvas, e.Location);
        Point endPt = pt ?? _previewImgPt;

        if (_rbStraightLine.Checked)
        {
            double dx = endPt.X - _startImgPt.X;
            double dy = endPt.Y - _startImgPt.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist >= 8.0)
            {
                // Tek temiz düz çizgi ölçümü için yeni düz çizgiyi temiz siyah zemine çiz
                using (var g = Graphics.FromImage(_canvas))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Black);
                    using var pen = new Pen(Color.White, (float)_nudThickness.Value)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawLine(pen, _startImgPt, endPt);
                }

                double deg = Math.Atan2(-(endPt.Y - _startImgPt.Y), endPt.X - _startImgPt.X) * 180.0 / Math.PI;
                deg = ((deg % 180.0) + 180.0) % 180.0;
                _referenceAngleDeg = deg;
                _drawSourceDesc = $"Mouse Düz Çizgi ({deg:0.1}°)";
                RefreshCanvasDisplay();
                CalculateAngles();
            }
            else
            {
                _pbCanvas.Invalidate();
            }
        }
        else
        {
            CalculateAngles();
        }
    }

    private void PbCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (!_isDrawing || !_rbStraightLine.Checked) return;
        PointF? p1 = ImageHelper.ImageToPictureBoxPoint(_pbCanvas, _startImgPt);
        PointF? p2 = ImageHelper.ImageToPictureBoxPoint(_pbCanvas, _previewImgPt);
        if (p1 is null || p2 is null) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(255, 224, 0), 2F) { DashStyle = DashStyle.Dash };
        e.Graphics.DrawLine(pen, p1.Value, p2.Value);
    }

    private void CalculateAngles()
    {
        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap src = FastBitmap.FromBitmap(_canvas);
            int w = src.Width;
            int h = src.Height;
            int threshold = (int)_nudThreshold.Value;

            SobelResult sobel = FilterHelper.ApplySobel(src, useSqrt: true, threshold: 0);
            CompassMatrixType cType = _cmbCompassType.SelectedIndex switch
            {
                1 => CompassMatrixType.Compass,
                2 => CompassMatrixType.Robinson,
                3 => CompassMatrixType.Sobel8,
                _ => CompassMatrixType.Kirsch
            };
            CompassResult compass = FilterHelper.ApplyCompass(src, cType, threshold: 0);

            // Çift-açılı dairesel ortalama (0° ve 180° eşdeğerliği için sin(2φ), cos(2φ) ağırlıklı toplam)
            double sobelSin2 = 0, sobelCos2 = 0;
            int sobelCount = 0;

            double compSin2 = 0, compCos2 = 0;
            int compCount = 0;
            var compassDirVotes = new int[4]; // 0°, 45°, 90°, 135°

            var vis = new FastBitmap(w, h);

            for (int y = 2; y < h - 2; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    double sm = sobel.Magnitude[y, x];
                    if (sm >= threshold)
                    {
                        // Standart matematiksel çizgi açısı: 0° yatay, 45° '/', 90° dikey, 135° '\'
                        double lineAngle = (180.0 - (sobel.AngleDeg[y, x] % 180.0)) % 180.0;
                        double rad2 = lineAngle * 2.0 * Math.PI / 180.0;
                        sobelSin2 += sm * Math.Sin(rad2);
                        sobelCos2 += sm * Math.Cos(rad2);
                        sobelCount++;

                        Color c = FilterHelper.HsvToColor(lineAngle * 2.0, 1.0, 1.0);
                        vis.SetPixel(x, y, c.R, c.G, c.B);
                    }

                    int cm = compass.Magnitude[y, x];
                    if (cm >= threshold)
                    {
                        double compLineAngle = (180.0 - (compass.AngleDeg[y, x] % 180.0)) % 180.0;
                        double rad2 = compLineAngle * 2.0 * Math.PI / 180.0;
                        compSin2 += cm * Math.Sin(rad2);
                        compCos2 += cm * Math.Cos(rad2);
                        compCount++;

                        int bin4 = ((int)Math.Round(compLineAngle / 45.0)) % 4;
                        compassDirVotes[bin4]++;
                    }
                }
            }

            ImageHelper.SetPictureBoxImage(_pbEdgeMap, vis.ToBitmap());

            if (sobelCount == 0 && compCount == 0)
            {
                _txtSobelAci.Text = "Kenar yok";
                _txtCompassAci.Text = "Kenar yok";
                _txtGercekAci.Text = _referenceAngleDeg.HasValue ? $"{_referenceAngleDeg.Value:0.1}°" : "Serbest";
                _txtHataFarki.Text = "-";
                _lblStatus.Text = "Eşik üzerinde kenar pikseli bulunamadı. Tuvale beyaz çizgi çizin veya eşiği düşürün.";
                return;
            }

            double sobelAngle = Math.Atan2(sobelSin2, sobelCos2) * 90.0 / Math.PI;
            if (sobelAngle < 0) sobelAngle += 180.0;

            // Compass baskın şablon açısı (en çok oy alan 45° yönü + dairesel ortalaması)
            int dominantBin = 0;
            for (int i = 1; i < 4; i++)
                if (compassDirVotes[i] > compassDirVotes[dominantBin]) dominantBin = i;
            double compassDominant = dominantBin * 45.0;

            double compassMean = Math.Atan2(compSin2, compCos2) * 90.0 / Math.PI;
            if (compassMean < 0) compassMean += 180.0;

            _txtSobelAci.Text = $"{sobelAngle:0.1}°";
            _txtCompassAci.Text = $"{compassDominant:0.0}° (Ort: {compassMean:0.1}°)";

            if (_referenceAngleDeg.HasValue)
            {
                double refA = _referenceAngleDeg.Value;
                double errSobel = CircularDiff180(sobelAngle, refA);
                double errComp = CircularDiff180(compassDominant, refA);
                _txtGercekAci.Text = $"{refA:0.1}°";
                _txtHataFarki.Text = $"Sobel: ±{errSobel:0.1}° | Comp: ±{errComp:0.1}°";
                _lblStatus.Text = $"{_drawSourceDesc} — Sobel 2 matrisle sürekli açı ({sobelAngle:0.1}°, hata {errSobel:0.1}°), Compass 8 matrisle 45° adımına yuvarlanmış açı ({compassDominant:0.0}°, hata {errComp:0.1}°) ölçtü.";
            }
            else
            {
                double diffBetween = CircularDiff180(sobelAngle, compassMean);
                _txtGercekAci.Text = "Serbest / Resim";
                _txtHataFarki.Text = $"İki Yöntem Farkı: {diffBetween:0.1}°";
                _lblStatus.Text = $"{_drawSourceDesc} — {sobelCount:N0} kenar pikseli üzerinden Sobel={sobelAngle:0.1}°, Compass Baskın={compassDominant:0.0}° (Ort={compassMean:0.1}°) hesaplandı.";
            }

            _lblEdgeMapTitle.Text = $"Kenar Açı Haritası · Sobel={sobelAngle:0.1}° · Compass={compassDominant:0.0}°";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static double CircularDiff180(double a, double b)
    {
        double diff = Math.Abs(a - b) % 180.0;
        return diff > 90.0 ? 180.0 - diff : diff;
    }
}
