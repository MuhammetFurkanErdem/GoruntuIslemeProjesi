using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 2: Sobel ve Compass ile 360° Çizgi Açısı Renklendirme
/// + Resim Dışında 10° Adımlı (0°..350°) Renk-Açı Skalası Grafiği (W7 Slayt 36–37).
/// </summary>
public sealed class FrmHafta07Odev02 : Form
{
    private FastBitmap? _source;
    private FastBitmap? _coloredOutput;
    private double[,]? _lastAngles;
    private double[,]? _lastMagnitudes;
    private int _lastThreshold = 55;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbColored = ModernTheme.CreateImageBox();
    private readonly Panel _legendPanel;

    private readonly RadioButton _rbSobel;
    private readonly RadioButton _rbCompass;
    private readonly ComboBox _cmbCompassType;
    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThresholdVal;
    private readonly Label _lblResultTitle;
    private readonly Label _lblPixelInfo;
    private readonly Label _lblStatus;

    public FrmHafta07Odev02()
    {
        Text = "Hafta 7 - Ödev 2: 360° Çizgi Açısı Renklendirme (10° Skala)";
        MinimumSize = new Size(1160, 720);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14),
            BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Kontrol Çubuğu
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnTruss = ModernTheme.CreateButton("Örnek Çelik Konstrüksiyon Üret", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Açıları Renklendir", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _rbSobel = new RadioButton
        {
            Text = "Sobel (0–360° Sürekli)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(10, 8, 8, 2)
        };
        _rbCompass = new RadioButton
        {
            Text = "Compass (8 Yön)", Checked = false, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 6, 2)
        };

        _cmbCompassType = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Enabled = false,
            Margin = new Padding(0, 6, 10, 2)
        };
        _cmbCompassType.Items.AddRange(["Compass", "Kirsch", "Robinson", "Sobel8"]);
        _cmbCompassType.SelectedIndex = 1;

        _tbThreshold = new TrackBar
        {
            Minimum = 10, Maximum = 220, Value = 55, TickFrequency = 20, Width = 160,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblThresholdVal = new Label
        {
            Text = "Eşik: 55", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2)
        };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnTruss, _rbSobel, _rbCompass, _cmbCompassType,
            ModernTheme.CreateFieldLabel("Kenar Eşiği:"), _tbThreshold, _lblThresholdVal,
            btnApply, btnSave
        });

        // 2. Orta Alan: Sol Orijinal + Orta 360° Renkli Sonuç + Sağ 10° Renk Skalası Grafiği (Resmin Dışında)
        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 215F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _legendPanel = new DoubleBufferedLegendPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.CanvasDark
        };
        _legendPanel.Paint += LegendPanel_Paint;

        var legendCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(6),
            BorderRadius = 10
        };
        var legendLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        legendLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        legendLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        legendLayout.Controls.Add(new Label
        {
            Text = "360° Açı-Renk Skalası (10°)",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextPrimary,
            Padding = new Padding(2, 0, 2, 8),
            BackColor = Color.Transparent
        }, 0, 0);
        legendLayout.Controls.Add(_legendPanel, 0, 1);
        legendCard.Controls.Add(legendLayout);

        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        mainGrid.Controls.Add(ModernTheme.CreateImageCard("360° Açı Renklendirme (10° Dilimli)", _pbColored, out _lblResultTitle), 1, 0);
        mainGrid.Controls.Add(legendCard, 2, 0);

        // 3. Alt Durum ve Canlı Piksel Açı İnceleyici
        var bottomPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
        bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));

        _lblStatus = ModernTheme.CreateStatusLabel("Resim yükleyin veya 'Örnek Çelik Konstrüksiyon Üret' ile 360° çizgi açılarını 10° renk dilimleriyle görselleştirin.");
        _lblPixelInfo = new Label
        {
            Text = "Mouse ile renkli kenar üzerinde gezinin → Açı & Dilim bilgisi",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(4, 6, 4, 2)
        };
        bottomPanel.Controls.Add(_lblStatus, 0, 0);
        bottomPanel.Controls.Add(_lblPixelInfo, 1, 0);

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 7 · Ödev 2 — Sobel & Compass 360° Açı Renklendirme (10° Skala)"), 0, 0);
        root.Controls.Add(mainGrid, 0, 1);
        root.Controls.Add(bottomPanel, 0, 2);
        Controls.Add(root);

        // Eventler
        _rbSobel.CheckedChanged += (_, _) =>
        {
            _cmbCompassType.Enabled = _rbCompass.Checked;
            if (_source is not null) ApplyAngleColoring();
        };
        _cmbCompassType.SelectedIndexChanged += (_, _) =>
        {
            if (_source is not null && _rbCompass.Checked) ApplyAngleColoring();
        };
        _tbThreshold.Scroll += (_, _) => _lblThresholdVal.Text = $"Eşik: {_tbThreshold.Value}";
        _tbThreshold.MouseUp += (_, _) => { if (_source is not null) ApplyAngleColoring(); };
        btnLoad.Click += (_, _) => LoadImage();
        btnTruss.Click += (_, _) => GenerateSteelTrussSample();
        btnApply.Click += (_, _) => ApplyAngleColoring();
        btnSave.Click += (_, _) => SaveResult();
        _pbColored.MouseMove += PbColored_MouseMove;

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbColored.Image?.Dispose();
        };
    }

    private void LoadImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyAngleColoring();
    }

    private void GenerateSteelTrussSample()
    {
        const int w = 540, h = 380;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(20, 32, 52), Color.FromArgb(52, 74, 104), 90F);
            g.FillRectangle(bg, 0, 0, w, h);

            // Çelik kafes kirişler: 0°, 30°, 45°, 60°, 90°, 120°, 135°, 150° + dairesel kemerler
            using var beamThick = new Pen(Color.FromArgb(232, 238, 245), 6F);
            using var beamThin = new Pen(Color.FromArgb(208, 218, 230), 3.5F);

            // Yatay üst ve alt kirişler
            g.DrawLine(beamThick, 35, 90, 505, 90);
            g.DrawLine(beamThick, 35, 290, 505, 290);
            g.DrawLine(beamThin, 35, 190, 505, 190);

            // Dikey kolonlar ve 45° / 60° çapraz diyagonaller
            int[] xs = [35, 115, 195, 275, 355, 435, 505];
            for (int i = 0; i < xs.Length; i++)
            {
                g.DrawLine(beamThick, xs[i], 90, xs[i], 290);
                if (i < xs.Length - 1)
                {
                    g.DrawLine(beamThin, xs[i], 90, xs[i + 1], 190);
                    g.DrawLine(beamThin, xs[i], 190, xs[i + 1], 90);
                    g.DrawLine(beamThin, xs[i], 190, xs[i + 1], 290);
                    g.DrawLine(beamThin, xs[i], 290, xs[i + 1], 190);
                }
            }

            // Üst çelik kemer ve merkezden tüm açılara (0..360°) ışınsal gergiler
            g.DrawArc(beamThick, 55, 18, 430, 145, 180, 180);
            int cx = 270, cy = 190;
            g.DrawEllipse(beamThick, cx - 72, cy - 72, 144, 144);
            for (int deg = 0; deg < 360; deg += 30)
            {
                double rad = deg * Math.PI / 180.0;
                g.DrawLine(beamThin, cx + (float)(20 * Math.Cos(rad)), cy + (float)(20 * Math.Sin(rad)),
                    cx + (float)(72 * Math.Cos(rad)), cy + (float)(72 * Math.Sin(rad)));
            }
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyAngleColoring();
    }

    private void ApplyAngleColoring()
    {
        if (_source is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya örnek çelik konstrüksiyon sahnesi üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int w = _source.Width;
            int h = _source.Height;
            int threshold = _tbThreshold.Value;
            _lastThreshold = threshold;

            var mag = new double[h, w];
            double[,] angles;
            string algoName;

            if (_rbSobel.Checked)
            {
                SobelResult sobel = FilterHelper.ApplySobel(_source, useSqrt: true, threshold: 0);
                mag = sobel.Magnitude;
                angles = sobel.AngleDeg;
                algoName = "Sobel (0–360° sürekli açı → 10° dilim)";
            }
            else
            {
                CompassMatrixType cType = _cmbCompassType.SelectedIndex switch
                {
                    0 => CompassMatrixType.Compass,
                    2 => CompassMatrixType.Robinson,
                    3 => CompassMatrixType.Sobel8,
                    _ => CompassMatrixType.Kirsch
                };
                CompassResult compass = FilterHelper.ApplyCompass(_source, cType, threshold: 0);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        mag[y, x] = compass.Magnitude[y, x];
                angles = compass.AngleDeg;
                algoName = $"Compass ({cType}, 8 yön → 10° skala)";
            }

            _lastMagnitudes = mag;
            _lastAngles = angles;

            var colored = new FastBitmap(w, h);
            int edgeCount = 0;

            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (mag[y, x] >= threshold)
                    {
                        double deg = angles[y, x];
                        int bin10 = (((int)Math.Floor(deg / 10.0) % 36) + 36) % 36;
                        Color c = FilterHelper.HsvToColor(bin10 * 10.0, 1.0, 1.0);
                        colored.SetPixel(x, y, c.R, c.G, c.B);
                        edgeCount++;
                    }
                    else
                    {
                        colored.SetPixel(x, y, 0, 0, 0);
                    }
                }
            }

            _coloredOutput = colored;
            ImageHelper.SetPictureBoxImage(_pbColored, colored.ToBitmap());
            _lblResultTitle.Text = $"{algoName} · Eşik={threshold}";
            _lblStatus.Text = $"Tamamlandı: {edgeCount:N0} kenar pikseli 36 adet 10° renk dilimine (0°..350°) göre siyah zemin üzerinde renklendirildi.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void PbColored_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_lastAngles is null || _lastMagnitudes is null || _pbColored.Image is null) return;
        Point? imgPt = ImageHelper.TranslateZoomMousePosition(_pbColored, e.Location);
        if (imgPt is null) return;

        int x = imgPt.Value.X;
        int y = imgPt.Value.Y;
        if (y < 0 || y >= _lastAngles.GetLength(0) || x < 0 || x >= _lastAngles.GetLength(1)) return;

        double m = _lastMagnitudes[y, x];
        double deg = _lastAngles[y, x];
        int binDeg = ((((int)Math.Floor(deg / 10.0) % 36) + 36) % 36) * 10;

        _lblPixelInfo.Text = m >= _lastThreshold
            ? $"({x},{y}) · Güç={m:0.0} · Açı={deg:0.1}° · Dilim={binDeg}°–{binDeg + 10}°"
            : $"({x},{y}) · Eşik altı (Güç={m:0.0})";
    }

    /// <summary>
    /// 0°, 10°, 20°, ..., 350° arası 36 adet renk-açı dilimini özel Paint ile resim dışında çizer.
    /// </summary>
    private void LegendPanel_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(ModernTheme.CanvasDark);

        int padX = 10;
        int padY = 8;
        int availW = _legendPanel.Width - padX * 2;
        int availH = _legendPanel.Height - padY * 2;
        if (availW < 60 || availH < 100) return;

        const int rows = 18;
        const int cols = 2;
        int colGap = 10;
        int colW = (availW - colGap) / cols;
        float rowH = availH / (float)rows;

        using var font = new Font("Consolas", Math.Clamp(rowH * 0.48F, 7F, 9.5F), FontStyle.Bold);
        using var textBrush = new SolidBrush(Color.FromArgb(235, 240, 248));
        using var borderPen = new Pen(Color.FromArgb(70, 255, 255, 255), 1F);

        for (int i = 0; i < 36; i++)
        {
            int col = i / rows;
            int row = i % rows;
            int deg = i * 10;

            float x = padX + col * (colW + colGap);
            float y = padY + row * rowH;
            float swatchH = Math.Max(6F, rowH - 4F);
            float swatchW = Math.Min(36F, colW * 0.42F);

            var swatchRect = new RectangleF(x, y + (rowH - swatchH) * 0.5F, swatchW, swatchH);
            Color c = FilterHelper.HsvToColor(deg, 1.0, 1.0);
            using (var brush = new SolidBrush(c))
            {
                g.FillRectangle(brush, swatchRect);
            }
            g.DrawRectangle(borderPen, swatchRect.X, swatchRect.Y, swatchRect.Width, swatchRect.Height);

            string label = $"{deg,3}°";
            var textRect = new RectangleF(x + swatchW + 6F, y, colW - swatchW - 6F, rowH);
            using var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString(label, font, textBrush, textRect, sf);
        }
    }

    private void SaveResult()
    {
        if (_coloredOutput is null)
        {
            MessageBox.Show("Kaydedilecek renklendirilmiş görüntü yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using Bitmap bmp = _coloredOutput.ToBitmap();
        ImageHelper.SaveImageDialog(bmp, "hafta7_odev2_360_aci_renklendirme.png");
    }

    private sealed class DoubleBufferedLegendPanel : Panel
    {
        public DoubleBufferedLegendPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
