using System.Diagnostics;
using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta11;

/// <summary>
/// Hafta 11 — Uygulama 2: Hough Daire Tespiti (W11 Slayt 7–8).
/// Gri → Gauss Blur → Canny Kenar Bulma → 3B Akümülatör A[a, b, r] (a = x - r·cosθ, b = y - r·sinθ)
/// → 3B Lokal Maksimum Baskılama → Task.Run + ProgressBar ile akıcı tespit.
/// </summary>
public sealed class FrmHafta11Odev02 : Form
{
    private sealed record DetectedCircle(int CenterX, int CenterY, int Radius, int Votes, double ScorePct);

    private FastBitmap? _source;
    private Bitmap? _resultBmp;
    private CancellationTokenSource? _cts;

    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCanny = ModernTheme.CreateImageBox();
    private readonly DataGridView _dgvCircles;

    private readonly NumericUpDown _nudRMin;
    private readonly NumericUpDown _nudRMax;
    private readonly TrackBar _tbScorePct;
    private readonly Label _lblScorePct;
    private readonly NumericUpDown _nudMaxCircles;
    private readonly CheckBox _chkAutoDownscale;
    private readonly ProgressBar _progressBar;
    private readonly RoundedButton _btnDetect;
    private readonly Label _lblStatus;

    public FrmHafta11Odev02()
    {
        Text = "Hafta 11 - Uygulama 2: Hough Daire Tespiti (3B Akümülatör A[a, b, r])";
        MinimumSize = new Size(1200, 740);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Kontrol Çubuğu
        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Daireler Test Resmi Üret", ModernButtonVariant.Secondary);
        _btnDetect = ModernTheme.CreateButton("Daireleri Tespit Et", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _nudRMin = new NumericUpDown { Minimum = 8, Maximum = 150, Value = 16, Width = 54, Margin = new Padding(0, 6, 8, 2) };
        _nudRMax = new NumericUpDown { Minimum = 12, Maximum = 220, Value = 64, Width = 54, Margin = new Padding(0, 6, 8, 2) };

        _tbScorePct = new TrackBar { Minimum = 25, Maximum = 95, Value = 52, TickFrequency = 10, Width = 135, Margin = new Padding(0, 2, 4, 0) };
        _lblScorePct = new Label { Text = "Eşik: %52", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        _nudMaxCircles = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 10, Width = 50, Margin = new Padding(0, 6, 8, 2) };
        _chkAutoDownscale = new CheckBox
        {
            Text = "Büyük Resmi Ön-Ölçekle (≤440px)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2)
        };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample,
            ModernTheme.CreateFieldLabel("rMin:"), _nudRMin,
            ModernTheme.CreateFieldLabel("rMax:"), _nudRMax,
            ModernTheme.CreateFieldLabel("Oylama:"), _tbScorePct, _lblScorePct,
            ModernTheme.CreateFieldLabel("Maks:"), _nudMaxCircles,
            _chkAutoDownscale, _btnDetect, btnSave
        });

        // 2. İlerleme Çubuğu
        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill, Height = 10, Minimum = 0, Maximum = 100, Value = 0,
            Style = ProgressBarStyle.Continuous, Margin = new Padding(2, 0, 2, 8)
        };

        // 3. Orta Alan: Sol Büyük Tespit Görüntüsü + Sağ Üst Canny Önizleme + Sağ Alt Daire Tablosu
        var mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));

        var resCard = ModernTheme.CreateImageCard("Hough Daire Tespiti Sonucu (Yeşil Çember + Kırmızı Merkez +)", _pbResult);
        mainGrid.Controls.Add(resCard, 0, 0);
        mainGrid.SetRowSpan(resCard, 2);

        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Ara Adım: Gri → Gauss → Canny Kenarlar", _pbCanny), 1, 0);

        _dgvCircles = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvCircles);
        _dgvCircles.RowTemplate.Height = 28;
        _dgvCircles.ColumnHeadersHeight = 32;
        _dgvCircles.Columns.Add("No", "#");
        _dgvCircles.Columns.Add("X", "Merkez X");
        _dgvCircles.Columns.Add("Y", "Merkez Y");
        _dgvCircles.Columns.Add("R", "Yarıçap r");
        _dgvCircles.Columns.Add("Oy", "Oy");
        _dgvCircles.Columns.Add("Skor", "Skor %");

        var tblCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(6), BorderRadius = 10 };
        var tblWrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        tblWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblWrap.Controls.Add(new Label
        {
            Text = "Tespit Edilen Daireler (Merkez X, Merkez Y, Yarıçap r, Oy)", AutoSize = true,
            Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, Padding = new Padding(2, 0, 2, 6)
        }, 0, 0);
        tblWrap.Controls.Add(_dgvCircles, 0, 1);
        tblCard.Controls.Add(tblWrap);
        mainGrid.Controls.Add(tblCard, 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Resim yükleyin veya 'Örnek Daireler Test Resmi Üret' ile 3B A[a, b, r] Hough Daire tespitini arka planda çalıştırın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 11 · Uygulama 2 — Hough Daire Tespiti (a = x - r·cosθ, b = y - r·sinθ)"), 0, 0);
        root.Controls.Add(_progressBar, 0, 1);
        root.Controls.Add(mainGrid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoad.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _source = FastBitmap.FromBitmap(bmp);
            _ = RunCircleDetectionAsync();
        };
        btnSample.Click += (_, _) => GenerateSampleCircles();
        _btnDetect.Click += (_, _) => _ = RunCircleDetectionAsync();
        btnSave.Click += (_, _) =>
        {
            if (_resultBmp is null) return;
            ImageHelper.SaveImageDialog(_resultBmp, "hafta11_odev2_hough_daireler.png", this);
        };
        _tbScorePct.Scroll += (_, _) => _lblScorePct.Text = $"Eşik: %{_tbScorePct.Value}";

        GenerateSampleCircles();

        FormClosed += (_, _) =>
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _pbResult.Image?.Dispose();
            _pbCanny.Image?.Dispose();
            _resultBmp?.Dispose();
        };
    }

    private void GenerateSampleCircles()
    {
        const int w = 440, h = 300;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(240, 244, 249));

            // 5 farklı yarıçapta daire + 1 şaşırtıcı dikdörtgen (yalnızca daireler bulunmalı!)
            g.FillEllipse(new SolidBrush(Color.FromArgb(37, 99, 235)), 50, 40, 84, 84);      // Merkez (92,82), r=42
            g.FillEllipse(new SolidBrush(Color.FromArgb(220, 38, 38)), 175, 45, 56, 56);     // Merkez (203,73), r=28
            g.FillEllipse(new SolidBrush(Color.FromArgb(22, 163, 74)), 285, 34, 110, 110);   // Merkez (340,89), r=55
            g.FillEllipse(new SolidBrush(Color.FromArgb(217, 119, 6)), 78, 175, 96, 96);     // Merkez (126,223), r=48
            g.DrawEllipse(new Pen(Color.FromArgb(30, 41, 59), 4F), 215, 195, 44, 44);        // Merkez (237,217), r=22 (içi boş çember)

            // Dikdörtgen (daire olmadığı için atlanmalı)
            g.FillRectangle(new SolidBrush(Color.FromArgb(100, 116, 139)), 305, 185, 100, 72);
        }

        _source = FastBitmap.FromBitmap(bmp);
        _ = RunCircleDetectionAsync();
    }

    private async Task RunCircleDetectionAsync()
    {
        if (_source is null) return;

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancellationToken ct = _cts.Token;

        int rMinOrig = (int)_nudRMin.Value;
        int rMaxOrig = (int)_nudRMax.Value;
        if (rMinOrig > rMaxOrig) (rMinOrig, rMaxOrig) = (rMaxOrig, rMinOrig);
        double minScore = _tbScorePct.Value / 100.0;
        int maxCircles = (int)_nudMaxCircles.Value;
        bool autoDownscale = _chkAutoDownscale.Checked;
        FastBitmap srcCopy = _source.Clone();

        _btnDetect.Enabled = false;
        _progressBar.Value = 5;
        _lblStatus.Text = "3B Hough Daire akümülatörü A[a, b, r] hesaplanıyor...";

        var progress = new Progress<int>(pct =>
        {
            if (!IsDisposed) _progressBar.Value = Math.Clamp(pct, 0, 100);
        });

        try
        {
            var sw = Stopwatch.StartNew();
            (FastBitmap cannyEdges, List<DetectedCircle> circles) = await Task.Run(() =>
                DetectCirclesCore(srcCopy, rMinOrig, rMaxOrig, minScore, maxCircles, autoDownscale, progress, ct), ct);
            sw.Stop();

            if (ct.IsCancellationRequested || IsDisposed) return;

            ImageHelper.SetPictureBoxImage(_pbCanny, cannyEdges.ToBitmap());

            Bitmap annotated = srcCopy.ToBitmap();
            _dgvCircles.Rows.Clear();

            using (var g = Graphics.FromImage(annotated))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var circlePen = new Pen(Color.FromArgb(34, 197, 94), 2.8F);
                using var crossPen = new Pen(Color.FromArgb(239, 68, 68), 2.2F);
                using var font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

                for (int i = 0; i < circles.Count; i++)
                {
                    DetectedCircle c = circles[i];
                    g.DrawEllipse(circlePen, c.CenterX - c.Radius, c.CenterY - c.Radius, c.Radius * 2, c.Radius * 2);
                    g.DrawLine(crossPen, c.CenterX - 7, c.CenterY, c.CenterX + 7, c.CenterY);
                    g.DrawLine(crossPen, c.CenterX, c.CenterY - 7, c.CenterX, c.CenterY + 7);

                    string tag = $"D{i + 1} (r={c.Radius})";
                    SizeF sz = g.MeasureString(tag, font);
                    float tx = Math.Clamp(c.CenterX - sz.Width / 2F, 2F, Math.Max(2F, annotated.Width - sz.Width - 2F));
                    float ty = Math.Clamp(c.CenterY - 18F, 2F, Math.Max(2F, annotated.Height - sz.Height - 2F));
                    g.FillRectangle(new SolidBrush(Color.FromArgb(185, 15, 23, 42)), tx - 2, ty - 1, sz.Width + 4, sz.Height + 2);
                    g.DrawString(tag, font, Brushes.White, tx, ty);

                    _dgvCircles.Rows.Add(i + 1, c.CenterX, c.CenterY, c.Radius, c.Votes, $"%{c.ScorePct:0.0}");
                }
            }

            _resultBmp?.Dispose();
            _resultBmp = (Bitmap)annotated.Clone();
            ImageHelper.SetPictureBoxImage(_pbResult, annotated);
            _progressBar.Value = 100;
            _lblStatus.Text = $"Hough Daire Tespiti tamamlandı ({sw.ElapsedMilliseconds} ms): r ∈ [{rMinOrig}..{rMaxOrig}] aralığında {circles.Count} daire tespit edildi.";
        }
        catch (OperationCanceledException)
        {
            // Yeni istek önceki iptali tetikledi
        }
        finally
        {
            if (!IsDisposed) _btnDetect.Enabled = true;
        }
    }

    private static (FastBitmap CannyEdges, List<DetectedCircle> Circles) DetectCirclesCore(
        FastBitmap original,
        int rMinOrig,
        int rMaxOrig,
        double minScoreRatio,
        int maxCircles,
        bool autoDownscale,
        IProgress<int> progress,
        CancellationToken ct)
    {
        double scale = 1.0;
        FastBitmap work = original;
        if (autoDownscale && Math.Max(original.Width, original.Height) > 440)
        {
            scale = 440.0 / Math.Max(original.Width, original.Height);
            work = MorphologyHelper.ResizeBilinear(
                original,
                Math.Max(64, (int)Math.Round(original.Width * scale)),
                Math.Max(64, (int)Math.Round(original.Height * scale)));
        }

        int w = work.Width, h = work.Height;
        int rMin = Math.Max(6, (int)Math.Round(rMinOrig * scale));
        int rMax = Math.Max(rMin + 1, (int)Math.Round(rMaxOrig * scale));
        rMax = Math.Min(rMax, Math.Min(w, h) / 2);

        // 1) Gri -> Gauss -> Canny
        FastBitmap edges = FilterHelper.ApplyCanny(work, sigma: 1.3, lowThreshold: 38, highThreshold: 100);
        progress.Report(15);

        // Kenar piksel listesini topla
        var edgePoints = new List<(int X, int Y)>();
        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                edges.GetPixel(x, y, out byte v, out _, out _);
                if (v >= 128) edgePoints.Add((x, y));
            }
        }

        int rCount = rMax - rMin + 1;
        // Her yarıçap için polar koordinatlarla (dx = -r*cosθ, dy = -r*sinθ) tekil çember ofsetlerini hazırla
        var offsetsByR = new (int Dx, int Dy)[rCount][];
        for (int ri = 0; ri < rCount; ri++)
        {
            int r = rMin + ri;
            int angleSteps = Math.Max(72, (int)Math.Ceiling(2.0 * Math.PI * r * 1.4));
            var set = new HashSet<(int, int)>();
            for (int k = 0; k < angleSteps; k++)
            {
                double theta = k * 2.0 * Math.PI / angleSteps;
                int dx = (int)Math.Round(-r * Math.Cos(theta));
                int dy = (int)Math.Round(-r * Math.Sin(theta));
                set.Add((dx, dy));
            }
            offsetsByR[ri] = set.ToArray();
        }

        // 2 & 3) 3B Akümülatör A[a, b, r] (yarıçap dilimleri halinde)
        var candidates = new List<(int A, int B, int R, int Votes, double Score)>();
        var accSlice = new int[h, w];

        for (int ri = 0; ri < rCount; ri++)
        {
            ct.ThrowIfCancellationRequested();
            Array.Clear(accSlice, 0, accSlice.Length);

            int r = rMin + ri;
            (int Dx, int Dy)[] ring = offsetsByR[ri];
            int maxPossible = ring.Length;
            int minVotes = Math.Max(18, (int)Math.Ceiling(maxPossible * minScoreRatio));

            for (int e = 0; e < edgePoints.Count; e++)
            {
                (int ex, int ey) = edgePoints[e];
                for (int k = 0; k < ring.Length; k++)
                {
                    int a = ex + ring[k].Dx;
                    int b = ey + ring[k].Dy;
                    if (a >= 0 && a < w && b >= 0 && b < h)
                    {
                        accSlice[b, a]++;
                    }
                }
            }

            // Bu yarıçap diliminde eşiği aşan yerel zirveleri topla
            for (int b = 2; b < h - 2; b++)
            {
                for (int a = 2; a < w - 2; a++)
                {
                    int votes = accSlice[b, a];
                    if (votes < minVotes) continue;

                    bool isLocalMax = true;
                    for (int dy = -2; dy <= 2 && isLocalMax; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (accSlice[b + dy, a + dx] > votes) { isLocalMax = false; break; }

                    if (isLocalMax)
                    {
                        double score = votes / (double)maxPossible;
                        candidates.Add((a, b, r, votes, score));
                    }
                }
            }

            if (ri % 2 == 0 || ri == rCount - 1)
            {
                progress.Report(15 + (int)Math.Round((ri + 1) * 78.0 / rCount));
            }
        }

        // 4) 3B (a, b, r) Lokal Maksimum Baskılama (NMS)
        candidates.Sort((x, y) => y.Score.CompareTo(x.Score));
        var finalCircles = new List<DetectedCircle>();

        foreach (var cand in candidates)
        {
            if (finalCircles.Count >= maxCircles) break;
            int origX = (int)Math.Round(cand.A / scale);
            int origY = (int)Math.Round(cand.B / scale);
            int origR = (int)Math.Round(cand.R / scale);

            bool duplicate = false;
            foreach (DetectedCircle kept in finalCircles)
            {
                double dist = Math.Sqrt(Math.Pow(origX - kept.CenterX, 2) + Math.Pow(origY - kept.CenterY, 2));
                if (dist < Math.Max(14, Math.Min(origR, kept.Radius) * 0.72))
                {
                    duplicate = true;
                    break;
                }
            }

            if (!duplicate)
            {
                finalCircles.Add(new DetectedCircle(origX, origY, origR, cand.Votes, cand.Score * 100.0));
            }
        }

        return (edges, finalCircles);
    }
}
