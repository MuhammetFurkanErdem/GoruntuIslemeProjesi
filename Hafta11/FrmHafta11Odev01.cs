using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta11;

/// <summary>
/// Hafta 11 — Uygulama 1: Hough Doğru Tespiti ve Parametre Uzayı (Kartezyen & Polar).
/// Mod A: Slayt 10–11 Kartezyen Parametre Uzayı (c = -mx + y, mouse ile nokta ekleme).
/// Mod B: Polar Hough Doğru Tespiti (Gri -> Gauss -> Canny -> int[rho, 180] akümülatör ısı haritası + NMS kırmızı doğrular).
/// </summary>
public sealed class FrmHafta11Odev01 : Form
{
    private sealed record DetectedLine(int Rho, int ThetaDeg, int Votes);

    // --- Mod A: Kartezyen Parametre Uzayı ---
    private Bitmap _cartCanvas;
    private readonly PictureBox _pbCartInput = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCartParam = ModernTheme.CreateImageBox();
    private readonly CheckBox _chkSlide11Exact;
    private readonly Label _lblCartStatus;

    // --- Mod B: Polar Hough Doğru Tespiti ---
    private FastBitmap? _polarSource;
    private Bitmap? _polarResultBmp;
    private readonly PictureBox _pbPolarResult = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbPolarCanny = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbPolarHeatmap = ModernTheme.CreateImageBox();
    private readonly DataGridView _dgvLines;
    private readonly TrackBar _tbVoteThresh;
    private readonly Label _lblVoteThresh;
    private readonly NumericUpDown _nudMaxLines;
    private readonly NumericUpDown _nudCannyLow;
    private readonly NumericUpDown _nudCannyHigh;
    private readonly Label _lblPolarStatus;

    public FrmHafta11Odev01()
    {
        Text = "Hafta 11 - Uygulama 1: Hough Doğru Tespiti (Kartezyen & Polar)";
        MinimumSize = new Size(1200, 740);
        ModernTheme.StyleForm(this);

        _cartCanvas = CreateBlankCartesianCanvas();

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.FontBody, Padding = new Point(12, 6) };

        // ==================== SEKME A: KARTEZYEN PARAMETRE UZAYI (SLAYT 10-11) ====================
        var tabA = new TabPage("Mod A — Kartezyen Parametre Uzayı (c = -mx + y)") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var rootA = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        rootA.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootA.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootA.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowA = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadCart = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSamplePts = ModernTheme.CreateButton("Örnek Noktalar / Çizgiler Çiz", ModernButtonVariant.Secondary);
        var btnClearCart = ModernTheme.CreateButton("Tuvali Temizle", ModernButtonVariant.Secondary);
        var btnRunCart = ModernTheme.CreateButton("HOUGH Parametre Uzayı Çiz", ModernButtonVariant.Accent);
        _chkSlide11Exact = new CheckBox
        {
            Text = "Merkezli Ölçekli Görünüm (m ∈ [-3, +3])", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(10, 8, 8, 2)
        };
        flowA.Controls.AddRange(new Control[] { btnLoadCart, btnSamplePts, btnClearCart, _chkSlide11Exact, btnRunCart });

        var gridA = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
        gridA.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _pbCartInput.Cursor = Cursors.Cross;
        _pbCartInput.BackColor = Color.White;
        gridA.Controls.Add(ModernTheme.CreateImageCard("Giriş Uzayı (x, y) — Siyah Nokta Eklemek İçin Tıklayın", _pbCartInput), 0, 0);
        gridA.Controls.Add(ModernTheme.CreateImageCard("Kartezyen Hough Parametre Uzayı (m, c) · Sarı: c = -mx + y", _pbCartParam), 1, 0);

        _lblCartStatus = ModernTheme.CreateStatusLabel("Aynı doğru üzerindeki siyah noktalar parametre uzayında (m, c) tek bir parlak kesişim noktasında buluşur.");

        rootA.Controls.Add(ModernTheme.CreateToolbarCard(flowA, "Mod A — Slayt 10–11 Kartezyen Parametre Uzayı (y = mx + c → c = -mx + y)"), 0, 0);
        rootA.Controls.Add(gridA, 0, 1);
        rootA.Controls.Add(_lblCartStatus, 0, 2);
        tabA.Controls.Add(rootA);

        // ==================== SEKME B: POLAR HOUGH DOĞRU TESPİTİ ====================
        var tabB = new TabPage("Mod B — Polar Hough Doğru Tespiti (ρ = x·cosθ + y·sinθ)") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var rootB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = ModernTheme.Background };
        rootB.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootB.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootB.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowB = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadPolar = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSampleRoad = ModernTheme.CreateButton("Örnek Şerit / Çizgili Test Resmi Üret", ModernButtonVariant.Secondary);
        var btnRunPolar = ModernTheme.CreateButton("Doğruları Tespit Et", ModernButtonVariant.Accent);
        var btnSavePolar = ModernTheme.CreateButton("Sonucu Kaydet", ModernButtonVariant.Secondary);

        _tbVoteThresh = new TrackBar { Minimum = 20, Maximum = 250, Value = 65, TickFrequency = 25, Width = 145, Margin = new Padding(0, 2, 4, 0) };
        _lblVoteThresh = new Label { Text = "Oy Eşiği: 65", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        _nudMaxLines = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 8, Width = 52, Margin = new Padding(0, 6, 8, 2) };
        _nudCannyLow = new NumericUpDown { Minimum = 10, Maximum = 180, Value = 40, Width = 54, Margin = new Padding(0, 6, 6, 2) };
        _nudCannyHigh = new NumericUpDown { Minimum = 30, Maximum = 250, Value = 105, Width = 54, Margin = new Padding(0, 6, 8, 2) };

        flowB.Controls.AddRange(new Control[]
        {
            btnLoadPolar, btnSampleRoad,
            ModernTheme.CreateFieldLabel("Oylama:"), _tbVoteThresh, _lblVoteThresh,
            ModernTheme.CreateFieldLabel("Maks Doğru:"), _nudMaxLines,
            ModernTheme.CreateFieldLabel("Canny Alt/Üst:"), _nudCannyLow, _nudCannyHigh,
            btnRunPolar, btnSavePolar
        });

        var mainB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        mainB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 77F));
        mainB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
        mainB.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var viewsB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        viewsB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        viewsB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        viewsB.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));
        viewsB.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));

        var resultCard = ModernTheme.CreateImageCard("Tespit Edilen Doğrular (Kırmızı · ρ = x·cosθ + y·sinθ)", _pbPolarResult);
        viewsB.Controls.Add(resultCard, 0, 0);
        viewsB.SetColumnSpan(resultCard, 2);
        viewsB.Controls.Add(ModernTheme.CreateImageCard("Ön İşleme: Gri → Gauss → Canny Kenarlar", _pbPolarCanny), 0, 1);
        viewsB.Controls.Add(ModernTheme.CreateImageCard("Polar Akümülatör Isı Haritası (θ: 0–179° × ρ)", _pbPolarHeatmap), 1, 1);

        _dgvLines = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvLines);
        _dgvLines.RowTemplate.Height = 28;
        _dgvLines.ColumnHeadersHeight = 32;
        _dgvLines.Columns.Add("No", "#");
        _dgvLines.Columns.Add("Rho", "ρ (px)");
        _dgvLines.Columns.Add("Theta", "θ (°)");
        _dgvLines.Columns.Add("Oy", "Oy");

        var tableCardB = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(6), BorderRadius = 10 };
        var tblWrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        tblWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblWrap.Controls.Add(new Label
        {
            Text = "Bulunan Doğrular (ρ, θ, Oy)", AutoSize = true, Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextPrimary, Padding = new Padding(2, 0, 2, 6)
        }, 0, 0);
        tblWrap.Controls.Add(_dgvLines, 0, 1);
        tableCardB.Controls.Add(tblWrap);

        mainB.Controls.Add(viewsB, 0, 0);
        mainB.Controls.Add(tableCardB, 1, 0);

        _lblPolarStatus = ModernTheme.CreateStatusLabel("Resim yükleyin veya 'Örnek Şerit / Çizgili Test Resmi Üret' ile Polar Hough doğru tespitini ve akümülatör ısı haritasını inceleyin.");

        rootB.Controls.Add(ModernTheme.CreateToolbarCard(flowB, "Mod B — Polar Hough Doğru Tespiti (Gri → Gauss → Canny → int[ρ, 180] Akümülatör)"), 0, 0);
        rootB.Controls.Add(mainB, 0, 1);
        rootB.Controls.Add(_lblPolarStatus, 0, 2);
        tabB.Controls.Add(rootB);

        tabs.TabPages.Add(tabB); // Polar sekmesi önce, Kartezyen hemen yanında
        tabs.TabPages.Add(tabA);
        Controls.Add(tabs);

        // --- Olaylar: Mod A ---
        btnLoadCart.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _cartCanvas.Dispose();
            _cartCanvas = MorphologyHelper.ResizeBilinear(FastBitmap.FromBitmap(bmp), 200, 200).ToBitmap();
            RefreshCartInput();
            RunCartesianHough();
        };
        btnSamplePts.Click += (_, _) => GenerateCartesianSamplePoints();
        btnClearCart.Click += (_, _) =>
        {
            _cartCanvas.Dispose();
            _cartCanvas = CreateBlankCartesianCanvas();
            RefreshCartInput();
            ImageHelper.SetPictureBoxImage(_pbCartParam, null);
        };
        btnRunCart.Click += (_, _) => RunCartesianHough();
        _chkSlide11Exact.CheckedChanged += (_, _) => RunCartesianHough();
        _pbCartInput.MouseDown += PbCartInput_MouseDown;

        // --- Olaylar: Mod B ---
        btnLoadPolar.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _polarSource = FastBitmap.FromBitmap(bmp);
            RunPolarHough();
        };
        btnSampleRoad.Click += (_, _) => GenerateRoadLaneSample();
        btnRunPolar.Click += (_, _) => RunPolarHough();
        btnSavePolar.Click += (_, _) =>
        {
            if (_polarResultBmp is null) return;
            ImageHelper.SaveImageDialog(_polarResultBmp, "hafta11_odev1_hough_dogrular.png", this);
        };
        _tbVoteThresh.Scroll += (_, _) => _lblVoteThresh.Text = $"Oy Eşiği: {_tbVoteThresh.Value}";
        _tbVoteThresh.MouseUp += (_, _) => { if (_polarSource is not null) RunPolarHough(); };
        _nudMaxLines.ValueChanged += (_, _) => { if (_polarSource is not null) RunPolarHough(); };

        // Başlangıçta her iki modda da hazır test örnekleri yüklensin
        GenerateCartesianSamplePoints();
        GenerateRoadLaneSample();

        FormClosed += (_, _) =>
        {
            _pbCartInput.Image?.Dispose();
            _pbCartParam.Image?.Dispose();
            _pbPolarResult.Image?.Dispose();
            _pbPolarCanny.Image?.Dispose();
            _pbPolarHeatmap.Image?.Dispose();
            _cartCanvas.Dispose();
            _polarResultBmp?.Dispose();
        };
    }

    private static Bitmap CreateBlankCartesianCanvas()
    {
        var bmp = new Bitmap(200, 200);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        return bmp;
    }

    private void RefreshCartInput()
    {
        ImageHelper.SetPictureBoxImage(_pbCartInput, (Bitmap)_cartCanvas.Clone());
    }

    private void PbCartInput_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbCartInput, e.Location);
        if (pt is null) return;

        using (var g = Graphics.FromImage(_cartCanvas))
        {
            g.FillRectangle(Brushes.Black, pt.Value.X - 1, pt.Value.Y - 1, 3, 3);
        }
        RefreshCartInput();
        RunCartesianHough();
    }

    private void GenerateCartesianSamplePoints()
    {
        _cartCanvas.Dispose();
        _cartCanvas = CreateBlankCartesianCanvas();
        using (var g = Graphics.FromImage(_cartCanvas))
        {
            g.Clear(Color.White);
            // Doğru 1: y = 0.8x + 30 üzerinde 6 siyah nokta
            for (int x = 25; x <= 175; x += 30)
            {
                int y = (int)Math.Round(0.8 * x + 30);
                g.FillRectangle(Brushes.Black, x, y, 2, 2);
            }
            // Doğru 2: y = -0.6x + 165 üzerinde 6 siyah nokta
            for (int x = 25; x <= 175; x += 30)
            {
                int y = (int)Math.Round(-0.6 * x + 165);
                g.FillRectangle(Brushes.Black, x, y, 2, 2);
            }
        }
        RefreshCartInput();
        RunCartesianHough();
    }

    /// <summary>
    /// W11 Slayt 10–11 Kartezyen Parametre Uzayı: Her siyah piksel (R < 128) için c = -m*x + y doğrusunu sarı çizgiyle çizer.
    /// </summary>
    private void RunCartesianHough()
    {
        FastBitmap src = FastBitmap.FromBitmap(_cartCanvas);
        int w = src.Width, h = src.Height;
        var darkPoints = new List<Point>();

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out _, out _);
                if (r < 128) darkPoints.Add(new Point(x, y));
            }
        }

        // Çok yoğun resimlerde hız için örnekleme
        int step = Math.Max(1, darkPoints.Count / 350);
        const int pw = 440, ph = 440;
        var paramBmp = new Bitmap(pw, ph);
        var acc = new int[ph, pw];

        using (var g = Graphics.FromImage(paramBmp))
        {
            g.Clear(Color.Black);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Eksen çizgileri (m=0 dikey, c=0 yatay)
            using var axisPen = new Pen(Color.FromArgb(65, 148, 163, 184), 1F) { DashStyle = DashStyle.Dash };
            g.DrawLine(axisPen, pw / 2, 0, pw / 2, ph);
            g.DrawLine(axisPen, 0, ph / 2, pw, ph / 2);

            using var yellowPen = new Pen(Color.FromArgb(135, 255, 224, 0), 1.4F);

            if (_chkSlide11Exact.Checked)
            {
                // m ∈ [-3.0, +3.0], c ∈ [-220, +220] ölçekli görünüm: kesişim noktaları net görünür!
                for (int i = 0; i < darkPoints.Count; i += step)
                {
                    int x = darkPoints[i].X;
                    int y = darkPoints[i].Y;
                    double m1 = -3.0, m2 = 3.0;
                    double c1 = -m1 * x + y;
                    double c2 = -m2 * x + y;

                    float px1 = 0F;
                    float py1 = (float)(ph / 2.0 - c1 * (ph / 560.0));
                    float px2 = pw - 1F;
                    float py2 = (float)(ph / 2.0 - c2 * (ph / 560.0));
                    g.DrawLine(yellowPen, px1, py1, px2, py2);

                    // Akümülatör zirvesi için oylama
                    for (int mx = 0; mx < pw; mx++)
                    {
                        double m = -3.0 + (mx / (double)(pw - 1)) * 6.0;
                        double c = -m * x + y;
                        int py = (int)Math.Round(ph / 2.0 - c * (ph / 560.0));
                        if (py >= 0 && py < ph) acc[py, mx]++;
                    }
                }
            }
            else
            {
                // Slayt 11 birebir tamsayı döngüsü: for (int m = -200; m < 200; m++) { c = -m*x + y; }
                for (int i = 0; i < darkPoints.Count; i += step)
                {
                    int x = darkPoints[i].X;
                    int y = darkPoints[i].Y;
                    for (int m = -200; m < 200; m++)
                    {
                        int c = -m * x + y;
                        int px = m + pw / 2;
                        int py = c + ph / 2;
                        if (px >= 0 && px < pw - 1 && py >= 0 && py < ph - 1)
                        {
                            g.DrawLine(yellowPen, px, py, px + 1, py + 1);
                            acc[py, px]++;
                        }
                    }
                }
            }

            // En yüksek kesişim zirvesini kırmızı daireyle işaretle
            int bestVotes = 0, bestX = 0, bestY = 0;
            for (int y = 0; y < ph; y++)
                for (int x = 0; x < pw; x++)
                    if (acc[y, x] > bestVotes) { bestVotes = acc[y, x]; bestX = x; bestY = y; }

            if (bestVotes >= 2)
            {
                g.DrawEllipse(new Pen(Color.Red, 2F), bestX - 8, bestY - 8, 16, 16);
                double peakM = _chkSlide11Exact.Checked ? -3.0 + (bestX / (double)(pw - 1)) * 6.0 : bestX - pw / 2.0;
                double peakC = _chkSlide11Exact.Checked ? (ph / 2.0 - bestY) * (560.0 / ph) : bestY - ph / 2.0;
                g.DrawString($"Zirve: m={peakM:0.2}, c={peakC:0.1} ({bestVotes} kesişim)", new Font("Consolas", 8.5F, FontStyle.Bold), Brushes.Cyan, 8, 8);
                _lblCartStatus.Text = $"{darkPoints.Count} koyu piksel için c = -mx + y doğruları çizildi · En güçlü kesişim: m = {peakM:0.2}, c = {peakC:0.1} ({bestVotes} çizgi).";
            }
            else
            {
                _lblCartStatus.Text = $"{darkPoints.Count} koyu piksel için c = -mx + y parametre uzayı çizildi.";
            }

            g.DrawString("m →", new Font("Consolas", 8F, FontStyle.Bold), Brushes.LightGray, pw - 32, ph / 2 + 4);
            g.DrawString("c ↑", new Font("Consolas", 8F, FontStyle.Bold), Brushes.LightGray, pw / 2 + 4, 6);
        }

        ImageHelper.SetPictureBoxImage(_pbCartParam, paramBmp);
    }

    private void GenerateRoadLaneSample()
    {
        const int w = 480, h = 320;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Gökyüzü ve ufuk çizgisi
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 130), Color.FromArgb(142, 188, 232), Color.FromArgb(215, 232, 248), 90F);
            g.FillRectangle(sky, 0, 0, w, 130);
            // Kenar arazi ve asfalt yol
            g.FillRectangle(new SolidBrush(Color.FromArgb(105, 132, 94)), 0, 130, w, 190);
            g.FillPolygon(new SolidBrush(Color.FromArgb(62, 66, 74)), new[] { new Point(35, h), new Point(205, 130), new Point(275, 130), new Point(445, h) });

            // Beyaz otoyol kenar şeritleri ve orta kesikli şerit
            using var solidLane = new Pen(Color.White, 5F);
            using var midLane = new Pen(Color.FromArgb(255, 224, 60), 4F) { DashStyle = DashStyle.Dash };
            g.DrawLine(solidLane, 56, h, 212, 130);
            g.DrawLine(solidLane, 424, h, 268, 130);
            g.DrawLine(midLane, 240, h, 240, 134);
            g.DrawLine(new Pen(Color.FromArgb(40, 50, 62), 3F), 0, 130, w, 130);
        }

        _polarSource = FastBitmap.FromBitmap(bmp);
        RunPolarHough();
    }

    private void RunPolarHough()
    {
        if (_polarSource is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya örnek şerit test resmi üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int w = _polarSource.Width, h = _polarSource.Height;
            int cannyLow = (int)_nudCannyLow.Value;
            int cannyHigh = (int)_nudCannyHigh.Value;

            // 1) Gri -> Gauss -> Canny (FilterHelper yeniden kullanımı)
            FastBitmap edges = FilterHelper.ApplyCanny(_polarSource, sigma: 1.4, lowThreshold: cannyLow, highThreshold: cannyHigh);
            ImageHelper.SetPictureBoxImage(_pbPolarCanny, edges.ToBitmap());

            // 2) Polar Hough Akümülatörü int[rhoSize, 180]
            int maxRho = (int)Math.Ceiling(Math.Sqrt((double)w * w + (double)h * h));
            int rhoSize = 2 * maxRho + 1;
            var accumulator = new int[rhoSize, 180];

            var cosTable = new double[180];
            var sinTable = new double[180];
            for (int t = 0; t < 180; t++)
            {
                double rad = t * Math.PI / 180.0;
                cosTable[t] = Math.Cos(rad);
                sinTable[t] = Math.Sin(rad);
            }

            int maxVotes = 1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    edges.GetPixel(x, y, out byte v, out _, out _);
                    if (v < 128) continue;

                    for (int theta = 0; theta < 180; theta++)
                    {
                        int rhoIdx = (int)Math.Round(x * cosTable[theta] + y * sinTable[theta]) + maxRho;
                        if (rhoIdx >= 0 && rhoIdx < rhoSize)
                        {
                            int votes = ++accumulator[rhoIdx, theta];
                            if (votes > maxVotes) maxVotes = votes;
                        }
                    }
                }
            }

            // 3) Akümülatör Isı Haritası
            var heatFb = new FastBitmap(180, rhoSize);
            for (int r = 0; r < rhoSize; r++)
            {
                for (int t = 0; t < 180; t++)
                {
                    double norm = Math.Sqrt(accumulator[r, t] / (double)maxVotes);
                    Color c = HeatColor(norm);
                    heatFb.SetPixel(t, r, c.R, c.G, c.B);
                }
            }
            ImageHelper.SetPictureBoxImage(_pbPolarHeatmap, heatFb.ToBitmap());

            // 4) Eşik + Lokal Maksimum Baskılama (NMS) ile en güçlü doğruları seç
            int voteThresh = _tbVoteThresh.Value;
            int maxLines = (int)_nudMaxLines.Value;
            var candidates = new List<DetectedLine>();

            for (int r = 0; r < rhoSize; r++)
            {
                for (int t = 0; t < 180; t++)
                {
                    int v = accumulator[r, t];
                    if (v >= voteThresh)
                    {
                        candidates.Add(new DetectedLine(r - maxRho, t, v));
                    }
                }
            }

            candidates.Sort((a, b) => b.Votes.CompareTo(a.Votes));
            var selected = new List<DetectedLine>();
            foreach (DetectedLine cand in candidates)
            {
                if (selected.Count >= maxLines) break;
                bool suppressed = false;
                foreach (DetectedLine kept in selected)
                {
                    int dTheta = Math.Abs(cand.ThetaDeg - kept.ThetaDeg);
                    dTheta = Math.Min(dTheta, 180 - dTheta);
                    int dRho = Math.Abs(cand.Rho - kept.Rho);
                    if (dTheta <= 9 && dRho <= 16) { suppressed = true; break; }
                }
                if (!suppressed) selected.Add(cand);
            }

            // 5) Bulunan doğruları orijinal resim üzerine kırmızı çiz + tabloyu doldur
            Bitmap resBmp = _polarSource.ToBitmap();
            _dgvLines.Rows.Clear();

            using (var g = Graphics.FromImage(resBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var linePen = new Pen(Color.FromArgb(239, 68, 68), 2.4F);

                for (int i = 0; i < selected.Count; i++)
                {
                    DetectedLine ln = selected[i];
                    DrawPolarLine(g, linePen, ln.Rho, ln.ThetaDeg, w, h);
                    _dgvLines.Rows.Add(i + 1, ln.Rho, $"{ln.ThetaDeg}°", ln.Votes);
                }
            }

            _polarResultBmp?.Dispose();
            _polarResultBmp = (Bitmap)resBmp.Clone();
            ImageHelper.SetPictureBoxImage(_pbPolarResult, resBmp);
            _lblPolarStatus.Text = $"Polar Hough tamamlandı: Maks oy={maxVotes}, Eşik={voteThresh} ile {selected.Count} baskın doğru kırmızıyla işaretlendi.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static void DrawPolarLine(Graphics g, Pen pen, int rho, int thetaDeg, int w, int h)
    {
        double rad = thetaDeg * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        var pts = new List<PointF>(4);

        // 4 kenarla kesişimlerden görüntü içinde kalan 2 ucu bul
        if (Math.Abs(sin) > 1e-6)
        {
            float y0 = (float)(rho / sin);
            if (y0 >= -1 && y0 <= h) pts.Add(new PointF(0, y0));
            float yW = (float)((rho - (w - 1) * cos) / sin);
            if (yW >= -1 && yW <= h) pts.Add(new PointF(w - 1, yW));
        }
        if (Math.Abs(cos) > 1e-6)
        {
            float x0 = (float)(rho / cos);
            if (x0 >= -1 && x0 <= w) pts.Add(new PointF(x0, 0));
            float xH = (float)((rho - (h - 1) * sin) / cos);
            if (xH >= -1 && xH <= w) pts.Add(new PointF(xH, h - 1));
        }

        if (pts.Count >= 2)
        {
            // Birbirine en uzak 2 kesişim noktasını çiz
            PointF bestA = pts[0], bestB = pts[1];
            double bestDist = -1;
            for (int i = 0; i < pts.Count; i++)
                for (int j = i + 1; j < pts.Count; j++)
                {
                    double d = Math.Pow(pts[i].X - pts[j].X, 2) + Math.Pow(pts[i].Y - pts[j].Y, 2);
                    if (d > bestDist) { bestDist = d; bestA = pts[i]; bestB = pts[j]; }
                }
            g.DrawLine(pen, bestA, bestB);
        }
    }

    private static Color HeatColor(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        if (t < 0.25) return Color.FromArgb(0, 0, (int)(t * 4 * 255));
        if (t < 0.50) return Color.FromArgb(0, (int)((t - 0.25) * 4 * 255), 255);
        if (t < 0.75) return Color.FromArgb((int)((t - 0.50) * 4 * 255), 255, (int)((0.75 - t) * 4 * 255));
        return Color.FromArgb(255, (int)((1.0 - t) * 4 * 255), (int)((t - 0.75) * 4 * 255));
    }
}
