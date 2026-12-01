using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 12: Büyük Nesne Filtreli (Yaprak/Sinek Elemeli) Foto-Kapan (W9 Slayt 68).
/// İki kare farkı + Morfolojik Açma + ConnectedComponentsLabeling + Min Nesne Alanı filtresi ile
/// küçük yaprak/sinek gürültülerini eler, büyük nesneleri çerçeveleyip ağırlık merkezine kırmızı (+) koyar.
/// </summary>
public sealed class FrmHafta09Odev12 : Form
{
    private FastBitmap? _refFrame;
    private readonly List<FastBitmap> _frames = [];
    private int _frameIdx;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 240 };

    private readonly PictureBox _pbScene = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbRawDiff = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbFiltered = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbDiffThresh;
    private readonly Label _lblDiffThresh;
    private readonly TrackBar _tbMinArea;
    private readonly Label _lblMinArea;
    private readonly NumericUpDown _nudOpenIter;
    private readonly CheckBox _chkShowRejected;
    private readonly RoundedButton _btnPlay;
    private readonly Label _lblBigCount;
    private readonly Label _lblSmallCount;
    private readonly Label _lblStatus;

    public FrmHafta09Odev12()
    {
        Text = "Hafta 9 - Ödev 12: Büyük Nesne Filtreli (Yaprak/Sinek Elemeli) Foto-Kapan";
        MinimumSize = new Size(1180, 720);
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

        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoadRef = ModernTheme.CreateButton("1. Referans Sahne", ModernButtonVariant.Primary);
        var btnLoadFrames = ModernTheme.CreateButton("2. Hedef Kare(ler)", ModernButtonVariant.Primary);
        var btnSim = ModernTheme.CreateButton("Yaprak/Sinek + Büyük Nesne Simülasyonu", ModernButtonVariant.Accent);
        _btnPlay = ModernTheme.CreateButton("Durdur ⏸", ModernButtonVariant.Secondary);

        _tbDiffThresh = new TrackBar { Minimum = 10, Maximum = 120, Value = 28, TickFrequency = 10, Width = 115, Margin = new Padding(0, 2, 4, 0) };
        _lblDiffThresh = new Label { Text = "Eşik: 28", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };

        _tbMinArea = new TrackBar { Minimum = 50, Maximum = 3500, Value = 500, TickFrequency = 250, Width = 145, Margin = new Padding(0, 2, 4, 0) };
        _lblMinArea = new Label { Text = "Min Alan: 500 px", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 8, 2) };

        _nudOpenIter = new NumericUpDown { Minimum = 0, Maximum = 4, Value = 1, Width = 46, Margin = new Padding(0, 6, 8, 2) };
        _chkShowRejected = new CheckBox { Text = "Elenenleri Soluk Göster", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadRef, btnLoadFrames, btnSim, _btnPlay,
            ModernTheme.CreateFieldLabel("Fark:"), _tbDiffThresh, _lblDiffThresh,
            ModernTheme.CreateFieldLabel("Min Nesne:"), _tbMinArea, _lblMinArea,
            ModernTheme.CreateFieldLabel("Açma:"), _nudOpenIter,
            _chkShowRejected
        });

        // Sayaç özet şeridi
        var badgeFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, BackColor = Color.Transparent };
        _lblBigCount = new Label
        {
            Text = "Algılanan Büyük Nesne: 0", AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(22, 163, 74), Margin = new Padding(4, 2, 24, 2)
        };
        _lblSmallCount = new Label
        {
            Text = "Elenen Küçük Gürültü (Yaprak/Sinek): 0", AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(180, 83, 9), Margin = new Padding(4, 2, 12, 2)
        };
        badgeFlow.Controls.Add(_lblBigCount);
        badgeFlow.Controls.Add(_lblSmallCount);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Canlı Sahne · Büyük Nesneler (+) İşaretli", _pbScene), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Ham Fark (Yaprak, Sinek + Büyük Nesne)", _pbRawDiff), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Alan Filtreli Çıktı (Küçükler Elendi)", _pbFiltered), 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Referans ve hedef kareleri yükleyin ya da 'Yaprak/Sinek + Büyük Nesne Simülasyonu' ile küçük hareketlerin nasıl elendiğini izleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 12 — Büyük Nesne Filtreli (Yaprak/Sinek Elemeli) Foto-Kapan"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(badgeFlow), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoadRef.Click += (_, _) =>
        {
            _timer.Stop();
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _refFrame = FastBitmap.FromBitmap(bmp);
            if (_frames.Count > 0) ProcessCurrentFrame();
        };
        btnLoadFrames.Click += (_, _) => LoadTargetFrames();
        btnSim.Click += (_, _) => StartSimulation();
        _btnPlay.Click += (_, _) =>
        {
            if (_frames.Count <= 1) { StartSimulation(); return; }
            if (_timer.Enabled) { _timer.Stop(); _btnPlay.Text = "Oynat ▶"; }
            else { _timer.Start(); _btnPlay.Text = "Durdur ⏸"; }
        };
        _tbDiffThresh.Scroll += (_, _) => { _lblDiffThresh.Text = $"Eşik: {_tbDiffThresh.Value}"; if (_refFrame is not null && _frames.Count > 0) ProcessCurrentFrame(); };
        _tbMinArea.Scroll += (_, _) => { _lblMinArea.Text = $"Min Alan: {_tbMinArea.Value} px"; if (_refFrame is not null && _frames.Count > 0) ProcessCurrentFrame(); };
        _nudOpenIter.ValueChanged += (_, _) => { if (_refFrame is not null && _frames.Count > 0) ProcessCurrentFrame(); };
        _chkShowRejected.CheckedChanged += (_, _) => { if (_refFrame is not null && _frames.Count > 0) ProcessCurrentFrame(); };

        _timer.Tick += (_, _) =>
        {
            if (_frames.Count == 0) return;
            _frameIdx = (_frameIdx + 1) % _frames.Count;
            ProcessCurrentFrame();
        };

        FormClosed += (_, _) =>
        {
            _timer.Stop();
            _timer.Dispose();
            _pbScene.Image?.Dispose();
            _pbRawDiff.Image?.Dispose();
            _pbFiltered.Image?.Dispose();
        };
    }

    private void LoadTargetFrames()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Hedef Kare(leri) Seçin",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        _timer.Stop();
        _frames.Clear();
        foreach (string f in dlg.FileNames)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(f);
                using var ms = new MemoryStream(bytes);
                using var loaded = new Bitmap(ms);
                using var argb = ImageHelper.CloneAs32bppArgb(loaded);
                _frames.Add(FastBitmap.FromBitmap(argb));
            }
            catch { }
        }

        if (_frames.Count > 0)
        {
            _frameIdx = 0;
            if (_refFrame is not null) ProcessCurrentFrame();
            if (_frames.Count > 1) { _timer.Start(); _btnPlay.Text = "Durdur ⏸"; }
        }
    }

    private void StartSimulation()
    {
        _timer.Stop();
        const int w = 460, h = 320;
        var rng = new Random(99);

        using var bgBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bgBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(208, 218, 228));
            g.FillRectangle(new SolidBrush(Color.FromArgb(148, 154, 162)), 0, 200, w, 120);
            g.FillRectangle(new SolidBrush(Color.FromArgb(174, 184, 196)), 20, 45, 90, 155);
            g.FillRectangle(new SolidBrush(Color.FromArgb(164, 174, 188)), 340, 60, 100, 140);
        }

        _refFrame = FastBitmap.FromBitmap(bgBmp);
        _frames.Clear();

        for (int f = 0; f < 20; f++)
        {
            using var frame = (Bitmap)bgBmp.Clone();
            using (var g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // 1) 12 adet küçük yaprak / sinek / gölge gürültüsü (alan ~20..120 px)
                using var leafBrush = new SolidBrush(Color.FromArgb(62, 118, 54));
                using var bugBrush = new SolidBrush(Color.FromArgb(30, 30, 34));
                for (int k = 0; k < 12; k++)
                {
                    int lx = rng.Next(15, w - 25);
                    int ly = rng.Next(20, h - 25);
                    g.FillEllipse(k % 2 == 0 ? leafBrush : bugBrush, lx, ly, rng.Next(6, 13), rng.Next(5, 11));
                }

                // 2) Büyük hareketli nesne 1: Otomobil (alan ~2800 px)
                int carX = 20 + f * 18;
                g.FillRectangle(new SolidBrush(Color.FromArgb(38, 72, 138)), carX, 224, 96, 34);
                g.FillRectangle(new SolidBrush(Color.FromArgb(52, 92, 162)), carX + 16, 204, 62, 22);

                // 3) Büyük hareketli nesne 2: Yürüyen İnsan (alan ~1200 px)
                int px = 380 - f * 12;
                g.FillEllipse(new SolidBrush(Color.FromArgb(42, 34, 30)), px, 142, 20, 20);
                g.FillRectangle(new SolidBrush(Color.FromArgb(168, 52, 48)), px - 4, 162, 28, 46);
            }
            _frames.Add(FastBitmap.FromBitmap(frame));
        }

        _frameIdx = 0;
        ProcessCurrentFrame();
        _timer.Start();
        _btnPlay.Text = "Durdur ⏸";
    }

    private void ProcessCurrentFrame()
    {
        if (_refFrame is null || _frames.Count == 0) return;

        FastBitmap curr = _frames[_frameIdx];
        int w = curr.Width, h = curr.Height;
        FastBitmap bg = MorphologyHelper.ResizeBilinear(_refFrame, w, h);
        int thresh = _tbDiffThresh.Value;

        var rawDiff = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                curr.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                bg.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                int d = (Math.Abs(r1 - r2) + Math.Abs(g1 - g2) + Math.Abs(b1 - b2)) / 3;
                byte v = d >= thresh ? (byte)255 : (byte)0;
                rawDiff.SetPixel(x, y, v, v, v);
            }
        }
        ImageHelper.SetPictureBoxImage(_pbRawDiff, rawDiff.ToBitmap());

        int openIter = (int)_nudOpenIter.Value;
        FastBitmap morphed = openIter > 0
            ? MorphologyHelper.ApplyMorphology(rawDiff, MorphOperation.Opening, StructuringElement.Square3x3, 128, openIter)
            : rawDiff;

        CclResult ccl = MorphologyHelper.ConnectedComponentsLabeling(morphed, use8Connectivity: true);
        int minArea = _tbMinArea.Value;

        var acceptedIds = new HashSet<int>();
        var bigObjects = new List<ComponentInfo>();
        int smallNoiseCount = 0;

        foreach (ComponentInfo comp in ccl.Components)
        {
            if (comp.PixelCount >= minArea)
            {
                acceptedIds.Add(comp.LabelId);
                bigObjects.Add(comp);
            }
            else if (comp.PixelCount >= 3)
            {
                smallNoiseCount++;
            }
        }

        bool showRejected = _chkShowRejected.Checked;
        var filteredFb = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int lbl = ccl.Labels[y, x];
                if (lbl == 0) continue;
                if (acceptedIds.Contains(lbl))
                    filteredFb.SetPixel(x, y, 255, 255, 255);
                else if (showRejected)
                    filteredFb.SetPixel(x, y, 68, 72, 82); // Elenen yaprak/sinek soluk gri
            }
        }

        Bitmap sceneVis = curr.ToBitmap();
        Bitmap filteredVis = filteredFb.ToBitmap();

        void DrawDetections(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var boxPen = new Pen(Color.Lime, 2F);
            using var crossPen = new Pen(Color.FromArgb(239, 68, 68), 2.8F);
            using var font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

            int idx = 0;
            foreach (ComponentInfo obj in bigObjects)
            {
                idx++;
                g.DrawRectangle(boxPen, obj.MinX - 2, obj.MinY - 2, obj.Width + 4, obj.Height + 4);
                float cx = (float)obj.CenterX, cy = (float)obj.CenterY;
                g.DrawLine(crossPen, cx - 15, cy, cx + 15, cy);
                g.DrawLine(crossPen, cx, cy - 15, cx, cy + 15);
                g.FillRectangle(new SolidBrush(Color.FromArgb(185, 15, 23, 42)), obj.MinX - 2, Math.Max(2, obj.MinY - 19), 92, 17);
                g.DrawString($"N{idx} ({obj.PixelCount} px)", font, Brushes.White, obj.MinX + 1, Math.Max(3, obj.MinY - 18));
            }
        }

        using (var gs = Graphics.FromImage(sceneVis)) DrawDetections(gs);
        using (var gf = Graphics.FromImage(filteredVis)) DrawDetections(gf);

        ImageHelper.SetPictureBoxImage(_pbScene, sceneVis);
        ImageHelper.SetPictureBoxImage(_pbFiltered, filteredVis);

        _lblBigCount.Text = $"Algılanan Büyük Nesne: {bigObjects.Count}";
        _lblSmallCount.Text = $"Elenen Küçük Gürültü (Yaprak/Sinek): {smallNoiseCount}";
        _lblStatus.Text = $"Kare {_frameIdx + 1}/{_frames.Count} · Min Alan={minArea} px → {bigObjects.Count} büyük nesne (+) ile işaretlendi, {smallNoiseCount} küçük hareket gürültüsü elendi.";
    }
}
