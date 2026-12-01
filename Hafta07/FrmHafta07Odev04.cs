using System.Diagnostics;
using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 4: 3 Farklı Matris Türüyle (Compass, Kirsch, Robinson) Renkli Compass Kenar Bulma.
/// 8 yöne göre renkli veya kullanıcı seçimli tek renk çizgilerle 2×2 karşılaştırma.
/// </summary>
public sealed class FrmHafta07Odev04 : Form
{
    private static readonly Color[] DirectionColors =
    [
        Color.FromArgb(255, 59, 48),   // 0°   - Kırmızı
        Color.FromArgb(255, 149, 0),   // 45°  - Turuncu
        Color.FromArgb(255, 224, 0),   // 90°  - Sarı
        Color.FromArgb(52, 199, 89),   // 135° - Yeşil
        Color.FromArgb(0, 212, 255),   // 180° - Camgöbeği
        Color.FromArgb(59, 130, 246),  // 225° - Mavi
        Color.FromArgb(168, 85, 247),  // 270° - Mor
        Color.FromArgb(244, 63, 158)   // 315° - Pembe
    ];

    private FastBitmap? _source;
    private FastBitmap? _resCompass;
    private FastBitmap? _resKirsch;
    private FastBitmap? _resRobinson;
    private Color _singleColor = Color.FromArgb(255, 225, 0); // Varsayılan Sarı

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCompass = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbKirsch = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbRobinson = ModernTheme.CreateImageBox();

    private readonly Label _lblCompassTitle;
    private readonly Label _lblKirschTitle;
    private readonly Label _lblRobinsonTitle;

    private readonly RadioButton _rbColorByDirection;
    private readonly RadioButton _rbSingleColor;
    private readonly Panel _colorPreview;
    private readonly RoundedButton _btnPickColor;
    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThresholdVal;
    private readonly ComboBox _cmbSaveTarget;
    private readonly Label _lblStatus;

    public FrmHafta07Odev04()
    {
        Text = "Hafta 7 - Ödev 4: 3 Matris Türüyle Renkli Compass Kenar Bulma";
        MinimumSize = new Size(1140, 720);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14),
            BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Araç Çubuğu
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Test Resmi", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("3 Matrisi Uygula", ModernButtonVariant.Accent);

        _rbColorByDirection = new RadioButton
        {
            Text = "8 Yöne Göre Renkli (0°–315°)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2)
        };
        _rbSingleColor = new RadioButton
        {
            Text = "Tek Renk", Checked = false, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 6, 2)
        };

        _colorPreview = new Panel
        {
            Size = new Size(26, 26),
            BackColor = _singleColor,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 5, 4, 2)
        };
        _btnPickColor = ModernTheme.CreateButton("Renk Seç", ModernButtonVariant.Secondary, height: 30);
        _btnPickColor.Enabled = false;

        _tbThreshold = new TrackBar
        {
            Minimum = 5, Maximum = 220, Value = 55, TickFrequency = 20, Width = 145,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblThresholdVal = new Label
        {
            Text = "Eşik: 55", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2)
        };

        _cmbSaveTarget = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115, Margin = new Padding(0, 6, 6, 2) };
        _cmbSaveTarget.Items.AddRange(["Compass", "Kirsch", "Robinson"]);
        _cmbSaveTarget.SelectedIndex = 1;
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample,
            _rbColorByDirection, _rbSingleColor, _colorPreview, _btnPickColor,
            ModernTheme.CreateFieldLabel("Eşik:"), _tbThreshold, _lblThresholdVal,
            btnApply, _cmbSaveTarget, btnSave
        });

        // 2. 8 Yön Renk Açıklama Şeridi
        var legendFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };
        legendFlow.Controls.Add(ModernTheme.CreateFieldLabel("8 Yön Renk Anahtarı:"));
        for (int i = 0; i < 8; i++)
        {
            var swatch = new Panel
            {
                Size = new Size(14, 14),
                BackColor = DirectionColors[i],
                Margin = new Padding(8, 10, 4, 2)
            };
            var lbl = new Label
            {
                Text = $"{i * 45}°",
                AutoSize = true,
                Font = ModernTheme.FontMono,
                ForeColor = ModernTheme.TextPrimary,
                Margin = new Padding(0, 8, 6, 2)
            };
            legendFlow.Controls.Add(swatch);
            legendFlow.Controls.Add(lbl);
        }

        // 3. 2×2 Karşılaştırma Izgarası
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Compass (Prewitt 8 Matris)", _pbCompass, out _lblCompassTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Kirsch (8 Matris: +5 / -3)", _pbKirsch, out _lblKirschTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. Robinson (8 Matris: +1 / 0 / -1)", _pbRobinson, out _lblRobinsonTitle), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Resim yükleyin veya 'Örnek Test Resmi' ile Compass, Kirsch ve Robinson şablonlarını 8 yönlü renkli veya tek renkte kıyaslayın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 7 · Ödev 4 — Compass, Kirsch ve Robinson Renkli Kenar Bulma"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(legendFlow), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        // Event bağlantıları
        _rbColorByDirection.CheckedChanged += (_, _) =>
        {
            _btnPickColor.Enabled = _rbSingleColor.Checked;
            if (_source is not null) ApplyAllThree();
        };
        _btnPickColor.Click += (_, _) =>
        {
            using var dlg = new ColorDialog { Color = _singleColor, FullOpen = true };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _singleColor = dlg.Color;
                _colorPreview.BackColor = _singleColor;
                if (_source is not null) ApplyAllThree();
            }
        };
        _tbThreshold.Scroll += (_, _) => _lblThresholdVal.Text = $"Eşik: {_tbThreshold.Value}";
        _tbThreshold.MouseUp += (_, _) => { if (_source is not null) ApplyAllThree(); };
        btnLoad.Click += (_, _) => LoadImage();
        btnSample.Click += (_, _) => GenerateSample();
        btnApply.Click += (_, _) => ApplyAllThree();
        btnSave.Click += (_, _) => SaveSelected();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbCompass.Image?.Dispose();
            _pbKirsch.Image?.Dispose();
            _pbRobinson.Image?.Dispose();
        };
    }

    private void LoadImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;
        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyAllThree();
    }

    private void GenerateSample()
    {
        const int w = 440, h = 300;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(24, 30, 42));

            // Sekizgen + yıldız + iç içe daire + kare: 8 yönün tamamını belirgin test eder
            using var pen1 = new Pen(Color.FromArgb(235, 240, 248), 5);
            using var pen2 = new Pen(Color.FromArgb(180, 200, 225), 3);

            int cx = 140, cy = 150, r = 96;
            var oct = new PointF[8];
            for (int i = 0; i < 8; i++)
            {
                double a = (i * 45 + 22.5) * Math.PI / 180.0;
                oct[i] = new PointF(cx + (float)(r * Math.Cos(a)), cy + (float)(r * Math.Sin(a)));
            }
            g.FillPolygon(new SolidBrush(Color.FromArgb(72, 94, 128)), oct);
            g.DrawPolygon(pen1, oct);
            g.DrawLine(pen2, cx - 80, cy, cx + 80, cy);
            g.DrawLine(pen2, cx, cy - 80, cx, cy + 80);
            g.DrawLine(pen2, cx - 58, cy - 58, cx + 58, cy + 58);
            g.DrawLine(pen2, cx - 58, cy + 58, cx + 58, cy - 58);

            g.FillEllipse(new SolidBrush(Color.FromArgb(210, 145, 78)), 265, 55, 130, 130);
            g.DrawEllipse(pen1, 265, 55, 130, 130);
            g.FillRectangle(new SolidBrush(Color.FromArgb(90, 165, 130)), 265, 205, 130, 62);
            g.DrawRectangle(pen1, 265, 205, 130, 62);
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyAllThree();
    }

    private void ApplyAllThree()
    {
        if (_source is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya örnek test resmi üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int threshold = _tbThreshold.Value;
            bool colorByDir = _rbColorByDirection.Checked;

            var sw = Stopwatch.StartNew();
            CompassResult cCompass = FilterHelper.ApplyCompass(_source, CompassMatrixType.Compass, 0);
            _resCompass = ColorizeCompass(cCompass, threshold, colorByDir, out int nComp);
            long tComp = sw.ElapsedMilliseconds;

            sw.Restart();
            CompassResult cKirsch = FilterHelper.ApplyCompass(_source, CompassMatrixType.Kirsch, 0);
            _resKirsch = ColorizeCompass(cKirsch, threshold, colorByDir, out int nKirsch);
            long tKirsch = sw.ElapsedMilliseconds;

            sw.Restart();
            CompassResult cRobinson = FilterHelper.ApplyCompass(_source, CompassMatrixType.Robinson, 0);
            _resRobinson = ColorizeCompass(cRobinson, threshold, colorByDir, out int nRob);
            long tRob = sw.ElapsedMilliseconds;

            ImageHelper.SetPictureBoxImage(_pbCompass, _resCompass.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbKirsch, _resKirsch.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbRobinson, _resRobinson.ToBitmap());

            _lblCompassTitle.Text = $"2. Compass (8 Matris) · {nComp:N0} piksel ({tComp} ms)";
            _lblKirschTitle.Text = $"3. Kirsch (8 Matris) · {nKirsch:N0} piksel ({tKirsch} ms)";
            _lblRobinsonTitle.Text = $"4. Robinson (8 Matris) · {nRob:N0} piksel ({tRob} ms)";

            string modeText = colorByDir ? "8 Yöne Göre Renkli" : $"Tek Renk (#{_singleColor.R:X2}{_singleColor.G:X2}{_singleColor.B:X2})";
            _lblStatus.Text = $"Eşik={threshold}, Mod={modeText} ile Compass, Kirsch ve Robinson karşılaştırması tamamlandı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private FastBitmap ColorizeCompass(CompassResult result, int threshold, bool colorByDirection, out int edgeCount)
    {
        int h = result.Magnitude.GetLength(0);
        int w = result.Magnitude.GetLength(1);
        var dst = new FastBitmap(w, h);
        edgeCount = 0;

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                if (result.Magnitude[y, x] >= threshold)
                {
                    Color c = colorByDirection
                        ? DirectionColors[result.WinningIndex[y, x] % DirectionColors.Length]
                        : _singleColor;
                    dst.SetPixel(x, y, c.R, c.G, c.B);
                    edgeCount++;
                }
                else
                {
                    dst.SetPixel(x, y, 0, 0, 0);
                }
            }
        }

        return dst;
    }

    private void SaveSelected()
    {
        FastBitmap? target = _cmbSaveTarget.SelectedIndex switch
        {
            0 => _resCompass,
            2 => _resRobinson,
            _ => _resKirsch
        };
        if (target is null)
        {
            MessageBox.Show("Kaydedilecek kenar çıktısı yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string name = _cmbSaveTarget.SelectedItem?.ToString()?.ToLowerInvariant() ?? "kirsch";
        using Bitmap bmp = target.ToBitmap();
        ImageHelper.SaveImageDialog(bmp, $"hafta7_odev4_{name}.png");
    }
}
