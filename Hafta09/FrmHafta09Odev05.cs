using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 5: Hareket Sensörü ile Hedef Merkezi ve Kamera/Eksen Sapma Açısı (W9 Slayt 62).
/// İki ardışık kare (veya simülasyon akışı) farkında ekran merkezi (+) ile hedef ağırlık merkezi (+) arasındaki
/// piksel sapması ve FOV_X × FOV_Y kamera görüş açısına göre Yatay (Pan°) / Dikey (Tilt°) dönme açısını hesaplar.
/// </summary>
public sealed class FrmHafta09Odev05 : Form
{
    private FastBitmap? _frame1;
    private FastBitmap? _frame2;
    private readonly List<FastBitmap> _simFrames = [];
    private int _simIndex;
    private readonly System.Windows.Forms.Timer _simTimer = new() { Interval = 240 };

    private readonly PictureBox _pbFrame1 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbFrame2 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDiffTrack = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThreshold;
    private readonly NumericUpDown _nudFovX;
    private readonly NumericUpDown _nudFovY;
    private readonly RoundedButton _btnSim;

    private readonly TextBox _txtCamCenter;
    private readonly TextBox _txtTargetCenter;
    private readonly TextBox _txtPixelOffset;
    private readonly TextBox _txtPanAngle;
    private readonly TextBox _txtTiltAngle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev05()
    {
        Text = "Hafta 9 - Ödev 5: Hareket Sensörü & Kamera/Eksen Sapma Açısı";
        MinimumSize = new Size(1160, 740);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad1 = ModernTheme.CreateButton("1. Kare (Önceki)", ModernButtonVariant.Primary);
        var btnLoad2 = ModernTheme.CreateButton("2. Kare (Şimdiki)", ModernButtonVariant.Primary);
        _btnSim = ModernTheme.CreateButton("Hareket Simülasyonu Başlat ▶", ModernButtonVariant.Accent);
        var btnCalc = ModernTheme.CreateButton("Sapmayı Hesapla", ModernButtonVariant.Secondary);

        _tbThreshold = new TrackBar { Minimum = 8, Maximum = 150, Value = 32, TickFrequency = 15, Width = 125, Margin = new Padding(0, 2, 4, 0) };
        _lblThreshold = new Label { Text = "Eşik: 32", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };

        _nudFovX = new NumericUpDown { Minimum = 15, Maximum = 140, Value = 60, Width = 54, Margin = new Padding(0, 6, 8, 2) };
        _nudFovY = new NumericUpDown { Minimum = 10, Maximum = 120, Value = 45, Width = 54, Margin = new Padding(0, 6, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad1, btnLoad2, _btnSim,
            ModernTheme.CreateFieldLabel("Fark Eşiği:"), _tbThreshold, _lblThreshold,
            ModernTheme.CreateFieldLabel("FOV_X (°):"), _nudFovX,
            ModernTheme.CreateFieldLabel("FOV_Y (°):"), _nudFovY,
            btnCalc
        });

        // Slayt 62 2×2 Düzeni: Üstte Kare 1 & Kare 2; Altta Fark + İki Kırmızı (+) ve Sağda Açı Hesap Paneli
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Kare (t - 1)", _pbFrame1), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Kare (t)", _pbFrame2), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Hareket Farkı · Büyük (+) = Kamera Ekseni · Küçük (+) = Hedef", _pbDiffTrack), 0, 1);

        var metricCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(16), Margin = new Padding(6), BorderRadius = 10 };
        var metricTable = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Color.Transparent };
        metricTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
        metricTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
        for (int r = 0; r < 6; r++) metricTable.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66F));

        var hdr = new Label
        {
            Text = "KAMERA / SİLAH EKSENİ DÖNME AÇISI HESABI",
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = ModernTheme.FontCaption, ForeColor = ModernTheme.Accent
        };
        metricTable.Controls.Add(hdr, 0, 0);
        metricTable.SetColumnSpan(hdr, 2);

        _txtCamCenter = CreateReadonlyMetric();
        _txtTargetCenter = CreateReadonlyMetric();
        _txtPixelOffset = CreateReadonlyMetric();
        _txtPanAngle = CreateReadonlyMetric(accent: true);
        _txtTiltAngle = CreateReadonlyMetric(accent: true);

        AddRow(metricTable, 1, "Kamera Ekseni (cx, cy):", _txtCamCenter);
        AddRow(metricTable, 2, "Hedef Merkezi (hx, hy):", _txtTargetCenter);
        AddRow(metricTable, 3, "Piksel Sapması (dx, dy):", _txtPixelOffset);
        AddRow(metricTable, 4, "Yatay Dönme (Pan°):", _txtPanAngle);
        AddRow(metricTable, 5, "Dikey Dönme (Tilt°):", _txtTiltAngle);
        metricCard.Controls.Add(metricTable);

        grid.Controls.Add(metricCard, 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("2 ardışık kare yükleyin veya 'Hareket Simülasyonu Başlat' ile hedefin kamera eksenine göre yatay/dikey dönme açılarını canlı izleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 5 — Hareket Sensörü ile Hedef Merkezi ve Kamera Sapma Açısı"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoad1.Click += (_, _) =>
        {
            StopSim();
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _frame1 = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbFrame1, _frame1.ToBitmap());
            if (_frame2 is not null) AnalyzeMotion();
        };
        btnLoad2.Click += (_, _) =>
        {
            StopSim();
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _frame2 = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbFrame2, _frame2.ToBitmap());
            if (_frame1 is not null) AnalyzeMotion();
        };
        _btnSim.Click += (_, _) => ToggleSim();
        btnCalc.Click += (_, _) => AnalyzeMotion();
        _tbThreshold.Scroll += (_, _) =>
        {
            _lblThreshold.Text = $"Eşik: {_tbThreshold.Value}";
            if (_frame1 is not null && _frame2 is not null) AnalyzeMotion();
        };
        _nudFovX.ValueChanged += (_, _) => { if (_frame1 is not null && _frame2 is not null) AnalyzeMotion(); };
        _nudFovY.ValueChanged += (_, _) => { if (_frame1 is not null && _frame2 is not null) AnalyzeMotion(); };

        _simTimer.Tick += (_, _) =>
        {
            if (_simFrames.Count < 2) return;
            int next = (_simIndex + 1) % _simFrames.Count;
            _frame1 = _simFrames[_simIndex];
            _frame2 = _simFrames[next];
            _simIndex = next;
            ImageHelper.SetPictureBoxImage(_pbFrame1, _frame1.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbFrame2, _frame2.ToBitmap());
            AnalyzeMotion();
        };

        FormClosed += (_, _) =>
        {
            _simTimer.Stop();
            _simTimer.Dispose();
            _pbFrame1.Image?.Dispose();
            _pbFrame2.Image?.Dispose();
            _pbDiffTrack.Image?.Dispose();
        };
    }

    private static TextBox CreateReadonlyMetric(bool accent = false) => new()
    {
        ReadOnly = true, Dock = DockStyle.Fill,
        Font = new Font("Consolas", accent ? 11.5F : 10F, FontStyle.Bold),
        BackColor = accent ? ModernTheme.AccentSoft : ModernTheme.SubtleSurface,
        ForeColor = accent ? ModernTheme.Accent : ModernTheme.TextPrimary,
        BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Center, Text = "-"
    };

    private static void AddRow(TableLayoutPanel tbl, int row, string label, TextBox box)
    {
        tbl.Controls.Add(new Label
        {
            Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = ModernTheme.FontBody, ForeColor = ModernTheme.TextPrimary
        }, 0, row);
        tbl.Controls.Add(box, 1, row);
    }

    private void ToggleSim()
    {
        if (_simTimer.Enabled)
        {
            StopSim();
            return;
        }

        if (_simFrames.Count == 0)
        {
            BuildSimulationFrames();
        }
        _simIndex = 0;
        _simTimer.Start();
        _btnSim.Text = "Simülasyonu Durdur ⏸";
    }

    private void StopSim()
    {
        _simTimer.Stop();
        _btnSim.Text = "Hareket Simülasyonu Başlat ▶";
    }

    private void BuildSimulationFrames()
    {
        _simFrames.Clear();
        const int w = 440, h = 280;
        const int steps = 20;

        for (int i = 0; i < steps; i++)
        {
            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Sabit oda/arazi arka planı
                g.Clear(Color.FromArgb(228, 232, 238));
                g.FillRectangle(new SolidBrush(Color.FromArgb(180, 190, 204)), 25, 35, 95, 160);
                g.FillRectangle(new SolidBrush(Color.FromArgb(165, 178, 194)), 330, 50, 85, 145);
                g.FillRectangle(new SolidBrush(Color.FromArgb(196, 200, 206)), 0, 195, w, 85);

                // Ekranda eliptik yörüngede hareket eden hedef (drone / kişi başı)
                double t = i * 2.0 * Math.PI / steps;
                float tx = w * 0.5F + (float)(135 * Math.Cos(t));
                float ty = h * 0.45F + (float)(68 * Math.Sin(t));
                g.FillEllipse(new SolidBrush(Color.FromArgb(46, 56, 74)), tx - 22, ty - 22, 44, 44);
                g.FillEllipse(new SolidBrush(Color.FromArgb(220, 92, 68)), tx - 10, ty - 10, 20, 20);
            }
            _simFrames.Add(FastBitmap.FromBitmap(bmp));
        }
    }

    private void AnalyzeMotion()
    {
        if (_frame1 is null || _frame2 is null) return;
        int w = _frame1.Width, h = _frame1.Height;
        FastBitmap f2 = MorphologyHelper.ResizeBilinear(_frame2, w, h);
        int threshold = _tbThreshold.Value;

        var diffFb = new FastBitmap(w, h);
        long sumX = 0, sumY = 0;
        int moveCount = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _frame1.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                f2.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                int d = (Math.Abs(r1 - r2) + Math.Abs(g1 - g2) + Math.Abs(b1 - b2)) / 3;
                if (d >= threshold)
                {
                    diffFb.SetPixel(x, y, 255, 255, 255);
                    sumX += x;
                    sumY += y;
                    moveCount++;
                }
                else
                {
                    diffFb.SetPixel(x, y, 0, 0, 0);
                }
            }
        }

        double cx = w / 2.0;
        double cy = h / 2.0;
        Bitmap vis = diffFb.ToBitmap();

        using (var g = Graphics.FromImage(vis))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Ekran tam merkezine büyük kırmızı (+) — Kamera/Silah Ekseni (Slayt 62)
            using var camPen = new Pen(Color.FromArgb(239, 68, 68), 3F);
            int armBig = Math.Max(26, Math.Min(w, h) / 7);
            g.DrawLine(camPen, (float)cx - armBig, (float)cy, (float)cx + armBig, (float)cy);
            g.DrawLine(camPen, (float)cx, (float)cy - armBig, (float)cx, (float)cy + armBig);

            if (moveCount >= 10)
            {
                double hx = sumX / (double)moveCount;
                double hy = sumY / (double)moveCount;
                double dx = hx - cx;
                double dy = hy - cy;

                double fovX = (double)_nudFovX.Value;
                double fovY = (double)_nudFovY.Value;
                double panDeg = (dx / (w / 2.0)) * (fovX / 2.0);
                double tiltDeg = (-dy / (h / 2.0)) * (fovY / 2.0); // Yukarı pozitif

                // Sapma vektörü ve hedefin merkezindeki kırmızı (+)
                using var vecPen = new Pen(Color.Gold, 1.8F) { DashStyle = DashStyle.Dash };
                g.DrawLine(vecPen, (float)cx, (float)cy, (float)hx, (float)hy);

                using var targetPen = new Pen(Color.FromArgb(255, 50, 50), 2.5F);
                int armSmall = 16;
                g.DrawLine(targetPen, (float)hx - armSmall, (float)hy, (float)hx + armSmall, (float)hy);
                g.DrawLine(targetPen, (float)hx, (float)hy - armSmall, (float)hx, (float)hy + armSmall);
                g.DrawEllipse(new Pen(Color.Lime, 1.5F), (float)hx - 12, (float)hy - 12, 24, 24);

                string panDir = panDeg >= 0 ? "Sağa" : "Sola";
                string tiltDir = tiltDeg >= 0 ? "Yukarı" : "Aşağı";

                _txtCamCenter.Text = $"({cx:0.0}, {cy:0.0}) px";
                _txtTargetCenter.Text = $"({hx:0.1}, {hy:0.1}) px";
                _txtPixelOffset.Text = $"dx={dx:+0.0;-0.0;0} px, dy={dy:+0.0;-0.0;0} px";
                _txtPanAngle.Text = $"{Math.Abs(panDeg):0.2}° {panDir} ({panDeg:+0.2;-0.2;0.0}°)";
                _txtTiltAngle.Text = $"{Math.Abs(tiltDeg):0.2}° {tiltDir} ({tiltDeg:+0.2;-0.2;0.0}°)";
                _lblStatus.Text = $"Hareket algılandı ({moveCount:N0} px): Kamera ekseni yatayda {Math.Abs(panDeg):0.1}° {panDir}, dikeyde {Math.Abs(tiltDeg):0.1}° {tiltDir} çevrilmelidir.";
            }
            else
            {
                _txtCamCenter.Text = $"({cx:0.0}, {cy:0.0}) px";
                _txtTargetCenter.Text = "Hareket Yok";
                _txtPixelOffset.Text = "0 px";
                _txtPanAngle.Text = "0.00°";
                _txtTiltAngle.Text = "0.00°";
                _lblStatus.Text = "İki kare arasında eşik üzerinde hareket tespit edilmedi.";
            }
        }

        ImageHelper.SetPictureBoxImage(_pbDiffTrack, vis);
    }
}
