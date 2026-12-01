using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 6: Hareketli Nesnelerde Ağaç ile İnsanı Ayırt Etme ve (+) Artikıl Takibi (W9 Slayt 63).
/// Alan, Doluluk/Kompaktlık (Solidity), En-Boy Oranı (H/W) ve Parçalanmışlık özellikleriyle İnsan vs Ağaç ayrımı yapar.
/// </summary>
public sealed class FrmHafta09Odev06 : Form
{
    private readonly List<FastBitmap> _frames = [];
    private int _frameIdx;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 220 };

    private readonly PictureBox _pbScene = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbMotion = ModernTheme.CreateImageBox();
    private readonly DataGridView _dgvRegions;
    private readonly RoundedButton _btnPlay;
    private readonly TrackBar _tbDiffThresh;
    private readonly Label _lblDiffThresh;
    private readonly NumericUpDown _nudMinHumanArea;
    private readonly Label _lblStatus;

    public FrmHafta09Odev06()
    {
        Text = "Hafta 9 - Ödev 6: Ağaç vs İnsan Hareket Ayrımı ve (+) Artikıl Takibi";
        MinimumSize = new Size(1200, 740);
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
        var btnLoadSeq = ModernTheme.CreateButton("Çoklu Kare Yükle (2+)", ModernButtonVariant.Primary);
        var btnSim = ModernTheme.CreateButton("Ağaç + Yürüyen İnsan Simülasyonu", ModernButtonVariant.Accent);
        _btnPlay = ModernTheme.CreateButton("Durdur ⏸", ModernButtonVariant.Secondary);

        _tbDiffThresh = new TrackBar { Minimum = 10, Maximum = 120, Value = 28, TickFrequency = 10, Width = 125, Margin = new Padding(0, 2, 4, 0) };
        _lblDiffThresh = new Label { Text = "Eşik: 28", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };
        _nudMinHumanArea = new NumericUpDown { Minimum = 80, Maximum = 5000, Increment = 50, Value = 280, Width = 68, Margin = new Padding(0, 6, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadSeq, btnSim, _btnPlay,
            ModernTheme.CreateFieldLabel("Fark Eşiği:"), _tbDiffThresh, _lblDiffThresh,
            ModernTheme.CreateFieldLabel("Min İnsan Alanı:"), _nudMinHumanArea
        });

        var mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Canlı Takip (İnsan = Kırmızı (+) Artikıl · Ağaç = Sarı Kesikli)", _pbScene), 0, 0);
        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Hareket Maskesi & Bağlı Bileşenler", _pbMotion), 1, 0);

        _dgvRegions = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvRegions);
        _dgvRegions.RowTemplate.Height = 28;
        _dgvRegions.ColumnHeadersHeight = 32;
        _dgvRegions.Columns.Add("Sinif", "Sınıf");
        _dgvRegions.Columns.Add("Alan", "Alan");
        _dgvRegions.Columns.Add("Doluluk", "Doluluk");
        _dgvRegions.Columns.Add("Oran", "Y/G");
        _dgvRegions.Columns.Add("Parca", "Parça");

        var tableCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(6), BorderRadius = 10 };
        var tableWrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        tableWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tableWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableWrap.Controls.Add(new Label
        {
            Text = "Bölge Özellik Analizi", AutoSize = true, Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextPrimary, Padding = new Padding(2, 0, 2, 6)
        }, 0, 0);
        tableWrap.Controls.Add(_dgvRegions, 0, 1);
        tableCard.Controls.Add(tableWrap);
        mainGrid.Controls.Add(tableCard, 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Ardışık kamera kareleri yükleyin veya 'Ağaç + Yürüyen İnsan Simülasyonu' butonuna tıklayarak şekil tabanlı insan takibini izleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 6 — Hareketli Nesnelerde Ağaç vs İnsan Ayrımı ve Artikıl Takibi"), 0, 0);
        root.Controls.Add(mainGrid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoadSeq.Click += (_, _) => LoadCustomFrames();
        btnSim.Click += (_, _) => StartBuiltInSimulation();
        _btnPlay.Click += (_, _) =>
        {
            if (_frames.Count < 2) { StartBuiltInSimulation(); return; }
            if (_timer.Enabled) { _timer.Stop(); _btnPlay.Text = "Oynat ▶"; }
            else { _timer.Start(); _btnPlay.Text = "Durdur ⏸"; }
        };
        _tbDiffThresh.Scroll += (_, _) => _lblDiffThresh.Text = $"Eşik: {_tbDiffThresh.Value}";
        _timer.Tick += (_, _) => StepFrame();

        FormClosed += (_, _) =>
        {
            _timer.Stop();
            _timer.Dispose();
            _pbScene.Image?.Dispose();
            _pbMotion.Image?.Dispose();
        };
    }

    private void LoadCustomFrames()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Ardışık Kamera Kareleri Seçin (En az 2)",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.FileNames.Length < 2) return;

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

        if (_frames.Count >= 2)
        {
            _frameIdx = 0;
            StepFrame();
            _timer.Start();
            _btnPlay.Text = "Durdur ⏸";
        }
    }

    private void StartBuiltInSimulation()
    {
        _timer.Stop();
        _frames.Clear();
        const int w = 480, h = 300;
        const int totalFrames = 24;
        var rng = new Random(77);

        for (int f = 0; f < totalFrames; f++)
        {
            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Park sahnesi: gökyüzü + zemin
                using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 195), Color.FromArgb(178, 212, 242), Color.FromArgb(228, 240, 250), 90F);
                g.FillRectangle(sky, 0, 0, w, 195);
                g.FillRectangle(new SolidBrush(Color.FromArgb(132, 168, 122)), 0, 195, w, 105);
                g.FillRectangle(new SolidBrush(Color.FromArgb(182, 186, 194)), 0, 224, w, 46); // Yürüyüş yolu

                // SOLDA RÜZGARDA SALINAN AĞAÇ (çok parçalı, dağınık, düşük kompaktlıklı yaprak hareketi!)
                g.FillRectangle(new SolidBrush(Color.FromArgb(92, 62, 42)), 76, 130, 22, 85);
                int sway = (int)(Math.Sin(f * 0.9) * 7);
                using var leafDark = new SolidBrush(Color.FromArgb(46, 108, 56));
                using var leafLight = new SolidBrush(Color.FromArgb(72, 146, 74));
                g.FillEllipse(leafDark, 35, 62, 105, 78);
                // Dağınık titreşen dallar/yaprak kümeleri
                for (int leaf = 0; leaf < 18; leaf++)
                {
                    int lx = 24 + rng.Next(0, 125) + sway;
                    int ly = 42 + rng.Next(0, 96);
                    g.FillEllipse((leaf % 2 == 0) ? leafLight : leafDark, lx, ly, rng.Next(7, 14), rng.Next(6, 11));
                }

                // SAĞDA / ORTADA YÜRÜYEN İNSAN (tek parça, yüksek kompaktlık, dikey en-boy oranı yüksek!)
                int hx = 175 + f * 11;
                if (hx > w - 45) hx = 175 + ((hx - 175) % (w - 220));
                int stride = (int)(Math.Sin(f * 1.1) * 5);

                using var bodyBrush = new SolidBrush(Color.FromArgb(32, 48, 86));
                using var headBrush = new SolidBrush(Color.FromArgb(228, 182, 152));
                g.FillEllipse(headBrush, hx - 9, 156, 18, 18);             // Baş
                g.FillRectangle(bodyBrush, hx - 12, 175, 24, 42);          // Gövde
                g.FillRectangle(new SolidBrush(Color.FromArgb(40, 44, 54)), hx - 11 + stride / 2, 217, 9, 36); // Sol bacak
                g.FillRectangle(new SolidBrush(Color.FromArgb(40, 44, 54)), hx + 2 - stride / 2, 217, 9, 36);  // Sağ bacak
            }
            _frames.Add(FastBitmap.FromBitmap(bmp));
        }

        _frameIdx = 0;
        StepFrame();
        _timer.Start();
        _btnPlay.Text = "Durdur ⏸";
    }

    private void StepFrame()
    {
        if (_frames.Count < 2) return;
        int prevIdx = _frameIdx;
        int currIdx = (_frameIdx + 1) % _frames.Count;
        _frameIdx = currIdx;

        FastBitmap prev = _frames[prevIdx];
        FastBitmap curr = _frames[currIdx];
        int w = curr.Width, h = curr.Height;
        FastBitmap prevAligned = MorphologyHelper.ResizeBilinear(prev, w, h);

        int thresh = _tbDiffThresh.Value;
        var motionBin = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                curr.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                prevAligned.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                int diff = (Math.Abs(r1 - r2) + Math.Abs(g1 - g2) + Math.Abs(b1 - b2)) / 3;
                byte v = diff >= thresh ? (byte)255 : (byte)0;
                motionBin.SetPixel(x, y, v, v, v);
            }
        }

        // Çok ince pikselleri birleştirmek için hafif kapama
        FastBitmap cleaned = MorphologyHelper.ApplyMorphology(motionBin, MorphOperation.Closing, StructuringElement.Square3x3, 128, 1);
        CclResult ccl = MorphologyHelper.ConnectedComponentsLabeling(cleaned, use8Connectivity: true);
        ImageHelper.SetPictureBoxImage(_pbMotion, ccl.ColoredImage.ToBitmap());

        int minHumanArea = (int)_nudMinHumanArea.Value;
        var significant = ccl.Components.Where(c => c.PixelCount >= 35).OrderByDescending(c => c.PixelCount).ToList();

        Bitmap sceneVis = curr.ToBitmap();
        _dgvRegions.Rows.Clear();

        int humanCount = 0;
        int treeCount = 0;

        using (var g = Graphics.FromImage(sceneVis))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var humanBoxPen = new Pen(Color.Lime, 2F);
            using var reticlePen = new Pen(Color.Red, 2.5F);
            using var treePen = new Pen(Color.Gold, 1.8F) { DashStyle = DashStyle.Dash };
            using var font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

            foreach (ComponentInfo comp in significant)
            {
                // Parçalanmışlık: 55 px yarıçap içindeki komşu küçük hareket parçalarının sayısı
                int nearbyFragments = ccl.Components.Count(other =>
                    other.LabelId != comp.LabelId &&
                    other.PixelCount >= 12 &&
                    Math.Abs(other.CenterX - comp.CenterX) <= 65 &&
                    Math.Abs(other.CenterY - comp.CenterY) <= 65);

                // İnsan karar kuralı: yeterli alan, dikey en-boy oranı (>= 1.25), yüksek kompaktlık (>= 0.36) ve düşük parçalanmışlık (<= 4)
                bool isHuman =
                    comp.PixelCount >= minHumanArea &&
                    comp.AspectRatio >= 1.25 &&
                    comp.Solidity >= 0.36 &&
                    nearbyFragments <= 4;

                if (isHuman)
                {
                    humanCount++;
                    g.DrawRectangle(humanBoxPen, comp.MinX - 2, comp.MinY - 2, comp.Width + 4, comp.Height + 4);
                    // Kırmızı (+) Artikıl
                    float cx = (float)comp.CenterX, cy = (float)comp.CenterY;
                    g.DrawLine(reticlePen, cx - 18, cy, cx + 18, cy);
                    g.DrawLine(reticlePen, cx, cy - 18, cx, cy + 18);
                    g.DrawEllipse(reticlePen, cx - 10, cy - 10, 20, 20);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(190, 22, 163, 74)), comp.MinX - 2, Math.Max(2, comp.MinY - 20), 84, 17);
                    g.DrawString($"İNSAN #{humanCount}", font, Brushes.White, comp.MinX + 2, Math.Max(3, comp.MinY - 19));
                }
                else
                {
                    treeCount++;
                    g.DrawRectangle(treePen, comp.MinX, comp.MinY, comp.Width, comp.Height);
                    if (treeCount <= 3)
                    {
                        g.DrawString("Ağaç/Dal", font, Brushes.Gold, comp.MinX, Math.Max(2, comp.MinY - 15));
                    }
                }

                if (_dgvRegions.Rows.Count < 10)
                {
                    _dgvRegions.Rows.Add(
                        isHuman ? "İNSAN (+)" : "Ağaç/Gürültü",
                        comp.PixelCount,
                        $"{comp.Solidity:0.00}",
                        $"{comp.AspectRatio:0.00}",
                        nearbyFragments);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbScene, sceneVis);
        _lblStatus.Text = $"Kare {currIdx + 1}/{_frames.Count} · Tespit: {humanCount} İNSAN (Kırmızı + Artikıl kilitli), {treeCount} Ağaç/Dal salınımı elendi.";
    }
}
