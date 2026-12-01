using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 1 (a, b): Gece Görüş Kamerası — Sabit Parlaklık Ekleme ve Sürgülü Normalizasyon.
/// Çoklu karanlık kare yükleme, Timer ile canlı akış oynatma ve dahili gece kamerası simülasyonu.
/// </summary>
public sealed class FrmHafta09Odev01 : Form
{
    private readonly List<FastBitmap> _frames = [];
    private int _currentFrameIdx;
    private FastBitmap? _lastConstantOut;
    private FastBitmap? _lastNormOut;

    private readonly System.Windows.Forms.Timer _playTimer = new() { Interval = 180 };
    private bool _isPlaying;

    private readonly PictureBox _pbDark = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbConst = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbNorm = ModernTheme.CreateImageBox();

    private readonly Label _lblDarkTitle;
    private readonly Label _lblConstTitle;
    private readonly Label _lblNormTitle;

    private readonly TrackBar _tbConstAdd;
    private readonly Label _lblConstVal;
    private readonly TrackBar _tbNormMin;
    private readonly Label _lblNormMinVal;
    private readonly RoundedButton _btnPlayPause;
    private readonly Label _lblStatus;

    public FrmHafta09Odev01()
    {
        Text = "Hafta 9 - Ödev 1: Gece Görüş Kamerası (Sabit Ekleme & Normalizasyon)";
        MinimumSize = new Size(1180, 720);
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
        var btnLoad = ModernTheme.CreateButton("Karanlık Kare(ler) Yükle", ModernButtonVariant.Primary);
        var btnSim = ModernTheme.CreateButton("Örnek Gece Kamera Simülasyonu", ModernButtonVariant.Secondary);
        _btnPlayPause = ModernTheme.CreateButton("Akışı Oynat ▶", ModernButtonVariant.Accent);
        var btnSaveNorm = ModernTheme.CreateButton("Normalize Çıktıyı Kaydet", ModernButtonVariant.Secondary);

        _tbConstAdd = new TrackBar { Minimum = 0, Maximum = 255, Value = 110, TickFrequency = 25, Width = 140, Margin = new Padding(0, 2, 4, 0) };
        _lblConstVal = new Label { Text = "+110", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2) };

        _tbNormMin = new TrackBar { Minimum = 0, Maximum = 200, Value = 100, TickFrequency = 20, Width = 140, Margin = new Padding(0, 2, 4, 0) };
        _lblNormMinVal = new Label { Text = "Alt Sınır: 100 → 255", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 10, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSim, _btnPlayPause,
            ModernTheme.CreateFieldLabel("a) Sabit Ekleme:"), _tbConstAdd, _lblConstVal,
            ModernTheme.CreateFieldLabel("b) Normalizasyon:"), _tbNormMin, _lblNormMinVal,
            btnSaveNorm
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Ham Gece / Düşük Işık Görüntüsü", _pbDark, out _lblDarkTitle), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. a) Sabit Değer Ekleme (P + C)", _pbConst, out _lblConstTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. b) Sürgülü Normalizasyon ([Alt..255])", _pbNorm, out _lblNormTitle), 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Karanlık fotoğraf/kare dizisi yükleyin veya 'Örnek Gece Kamera Simülasyonu' ile iki gece görüş yöntemini canlı kıyaslayın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 1 — Gece Görüş Kamerası (Sabit Ekleme vs Normalizasyon)"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Olay bağlantıları
        btnLoad.Click += (_, _) => LoadFrames();
        btnSim.Click += (_, _) => StartNightSimulation();
        _btnPlayPause.Click += (_, _) => TogglePlayback();
        btnSaveNorm.Click += (_, _) =>
        {
            if (_lastNormOut is null) return;
            using Bitmap bmp = _lastNormOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev1_gece_gorus_norm.png", this);
        };

        _tbConstAdd.Scroll += (_, _) =>
        {
            _lblConstVal.Text = $"+{_tbConstAdd.Value}";
            if (_frames.Count > 0) RenderCurrentFrame();
        };
        _tbNormMin.Scroll += (_, _) =>
        {
            _lblNormMinVal.Text = $"Alt Sınır: {_tbNormMin.Value} → 255";
            if (_frames.Count > 0) RenderCurrentFrame();
        };

        _playTimer.Tick += (_, _) =>
        {
            if (_frames.Count == 0) return;
            _currentFrameIdx = (_currentFrameIdx + 1) % _frames.Count;
            RenderCurrentFrame();
        };

        FormClosed += (_, _) =>
        {
            _playTimer.Stop();
            _playTimer.Dispose();
            _pbDark.Image?.Dispose();
            _pbConst.Image?.Dispose();
            _pbNorm.Image?.Dispose();
        };
    }

    private void LoadFrames()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Karanlık Görüntü / Kare Dizisi Seçin",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        StopPlayback();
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
            _currentFrameIdx = 0;
            RenderCurrentFrame();
            if (_frames.Count > 1) StartPlayback();
        }
    }

    private void StartNightSimulation()
    {
        StopPlayback();
        _frames.Clear();

        const int w = 380, h = 260;
        const int frameCount = 16;

        for (int f = 0; f < frameCount; f++)
        {
            using var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // Çok düşük ışıkta gece sokağı (piksel aralığı ~4..38)
                using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 150), Color.FromArgb(4, 6, 12), Color.FromArgb(12, 16, 26), 90F);
                g.FillRectangle(sky, 0, 0, w, 150);
                g.FillRectangle(new SolidBrush(Color.FromArgb(9, 10, 14)), 0, 150, w, 110);

                // Karanlık binalar ve pencereler
                g.FillRectangle(new SolidBrush(Color.FromArgb(14, 15, 20)), 25, 45, 95, 110);
                g.FillRectangle(new SolidBrush(Color.FromArgb(18, 19, 24)), 250, 35, 110, 120);
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 3; c++)
                        g.FillRectangle(new SolidBrush(Color.FromArgb(26, 28, 32)), 38 + c * 26, 58 + r * 28, 14, 16);

                // Hareket eden araç ve yaya (çok düşük piksel değerlerinde!)
                int carX = 20 + f * 20;
                g.FillRectangle(new SolidBrush(Color.FromArgb(30, 22, 20)), carX, 165, 72, 26);
                g.FillRectangle(new SolidBrush(Color.FromArgb(24, 30, 36)), carX + 12, 150, 44, 17);
                g.FillEllipse(new SolidBrush(Color.FromArgb(8, 8, 10)), carX + 10, 184, 16, 16);
                g.FillEllipse(new SolidBrush(Color.FromArgb(8, 8, 10)), carX + 46, 184, 16, 16);

                int walkX = 330 - f * 12;
                g.FillEllipse(new SolidBrush(Color.FromArgb(34, 30, 28)), walkX, 162, 14, 14);
                g.FillRectangle(new SolidBrush(Color.FromArgb(26, 34, 30)), walkX - 2, 176, 18, 34);
                g.DrawString("GECE KAMERASI", new Font("Consolas", 9F, FontStyle.Bold), new SolidBrush(Color.FromArgb(38, 40, 44)), 135, 225);
            }
            _frames.Add(FastBitmap.FromBitmap(bmp));
        }

        _currentFrameIdx = 0;
        RenderCurrentFrame();
        StartPlayback();
    }

    private void TogglePlayback()
    {
        if (_frames.Count <= 1)
        {
            StartNightSimulation();
            return;
        }
        if (_isPlaying) StopPlayback(); else StartPlayback();
    }

    private void StartPlayback()
    {
        _isPlaying = true;
        _playTimer.Start();
        _btnPlayPause.Text = "Akışı Durdur ⏸";
    }

    private void StopPlayback()
    {
        _isPlaying = false;
        _playTimer.Stop();
        _btnPlayPause.Text = "Akışı Oynat ▶";
    }

    private void RenderCurrentFrame()
    {
        if (_frames.Count == 0) return;
        FastBitmap src = _frames[_currentFrameIdx];
        int w = src.Width, h = src.Height;

        int addVal = _tbConstAdd.Value;
        int targetMin = _tbNormMin.Value;

        // Önce en küçük ve en büyük renk değerini bul (W9 Slayt 26b)
        int minVal = 255, maxVal = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                if (r < minVal) minVal = r; if (g < minVal) minVal = g; if (b < minVal) minVal = b;
                if (r > maxVal) maxVal = r; if (g > maxVal) maxVal = g; if (b > maxVal) maxVal = b;
            }
        }

        var constOut = new FastBitmap(w, h);
        var normOut = new FastBitmap(w, h);
        double scale = maxVal > minVal ? (255.0 - targetMin) / (maxVal - minVal) : 1.0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);

                // a) Sabit ekleme
                constOut.SetPixel(
                    x, y,
                    (byte)ImageHelper.Clamp(r + addVal),
                    (byte)ImageHelper.Clamp(g + addVal),
                    (byte)ImageHelper.Clamp(b + addVal));

                // b) Doğrusal normalizasyon: [minVal, maxVal] -> [targetMin, 255]
                byte nr = (byte)ImageHelper.Clamp((int)Math.Round((r - minVal) * scale + targetMin));
                byte ng = (byte)ImageHelper.Clamp((int)Math.Round((g - minVal) * scale + targetMin));
                byte nb = (byte)ImageHelper.Clamp((int)Math.Round((b - minVal) * scale + targetMin));
                normOut.SetPixel(x, y, nr, ng, nb);
            }
        }

        _lastConstantOut = constOut;
        _lastNormOut = normOut;

        ImageHelper.SetPictureBoxImage(_pbDark, src.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbConst, constOut.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbNorm, normOut.ToBitmap());

        _lblDarkTitle.Text = $"1. Ham Gece Karesi ({_currentFrameIdx + 1}/{_frames.Count}) · Aralık [{minVal}..{maxVal}]";
        _lblConstTitle.Text = $"2. a) Sabit Parlaklık (+{addVal})";
        _lblNormTitle.Text = $"3. b) Normalizasyon ([{minVal}..{maxVal}] → [{targetMin}..255])";
        _lblStatus.Text = $"Kare {_currentFrameIdx + 1}/{_frames.Count}: Ham min={minVal}, max={maxVal} → Normalizasyon kontrastı dinamik olarak [{targetMin}..255] aralığına gerdi.";
    }
}
