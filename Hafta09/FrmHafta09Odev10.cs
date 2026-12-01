using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 10: Hareket Algılamalı ve Otomatik Zoomlu Foto-Kapan (W9 Slayt 66).
/// Boş referans sahneden fark alarak hareketli nesnenin ağırlık merkezine daire + (+) artikıl,
/// etrafına kırmızı çerçeve çizer ve tespit edilen bölgeyi manuel Bilinear ölçeklemeyle sağdaki Zoom panelinde büyütür.
/// </summary>
public sealed class FrmHafta09Odev10 : Form
{
    private FastBitmap? _emptyScene;
    private readonly List<FastBitmap> _targetFrames = [];
    private int _currentIdx;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 240 };

    private readonly PictureBox _pbScene = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbZoom = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDiff = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbDiffThresh;
    private readonly Label _lblDiffThresh;
    private readonly NumericUpDown _nudPadPx;
    private readonly RoundedButton _btnPlay;
    private readonly Label _lblZoomTitle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev10()
    {
        Text = "Hafta 9 - Ödev 10: Hareket Algılamalı ve Otomatik Zoomlu Foto-Kapan";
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
        var btnLoadEmpty = ModernTheme.CreateButton("1. Boş Referans Sahne", ModernButtonVariant.Primary);
        var btnLoadFrames = ModernTheme.CreateButton("2. Hedef Kare(ler) Yükle", ModernButtonVariant.Primary);
        var btnSim = ModernTheme.CreateButton("Foto-Kapan Simülasyonu Başlat", ModernButtonVariant.Accent);
        _btnPlay = ModernTheme.CreateButton("Durdur ⏸", ModernButtonVariant.Secondary);

        _tbDiffThresh = new TrackBar { Minimum = 10, Maximum = 140, Value = 32, TickFrequency = 15, Width = 130, Margin = new Padding(0, 2, 4, 0) };
        _lblDiffThresh = new Label { Text = "Eşik: 32", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };
        _nudPadPx = new NumericUpDown { Minimum = 4, Maximum = 60, Value = 16, Width = 54, Margin = new Padding(0, 6, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadEmpty, btnLoadFrames, btnSim, _btnPlay,
            ModernTheme.CreateFieldLabel("Hareket Eşiği:"), _tbDiffThresh, _lblDiffThresh,
            ModernTheme.CreateFieldLabel("Zoom Payı (px):"), _nudPadPx
        });

        // Sol: Büyük Canlı Foto-Kapan; Sağ Üst: Otomatik Zoomlanan Hedef; Sağ Alt: İkili Hareket Farkı
        var mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

        var mainCard = ModernTheme.CreateImageCard("Foto-Kapan Ana Görüntü (Çerçeve + Daire + Artikıl)", _pbScene);
        mainGrid.Controls.Add(mainCard, 0, 0);
        mainGrid.SetRowSpan(mainCard, 2);

        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Otomatik Zoomlanan Hedef (Manuel Bilinear)", _pbZoom, out _lblZoomTitle), 1, 0);
        mainGrid.Controls.Add(ModernTheme.CreateImageCard("Boş Sahneden Hareket Farkı", _pbDiff), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Boş sahne ve hedef kareleri yükleyin ya da 'Foto-Kapan Simülasyonu Başlat' ile hareket algılama + otomatik zoom akışını izleyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 10 — Hareket Algılamalı ve Otomatik Zoomlu Foto-Kapan"), 0, 0);
        root.Controls.Add(mainGrid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoadEmpty.Click += (_, _) =>
        {
            _timer.Stop();
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _emptyScene = FastBitmap.FromBitmap(bmp);
            if (_targetFrames.Count > 0) ProcessCurrentFrame();
        };
        btnLoadFrames.Click += (_, _) => LoadTargetFrames();
        btnSim.Click += (_, _) => StartSimulation();
        _btnPlay.Click += (_, _) =>
        {
            if (_targetFrames.Count <= 1) { StartSimulation(); return; }
            if (_timer.Enabled) { _timer.Stop(); _btnPlay.Text = "Oynat ▶"; }
            else { _timer.Start(); _btnPlay.Text = "Durdur ⏸"; }
        };
        _tbDiffThresh.Scroll += (_, _) =>
        {
            _lblDiffThresh.Text = $"Eşik: {_tbDiffThresh.Value}";
            if (_emptyScene is not null && _targetFrames.Count > 0) ProcessCurrentFrame();
        };
        _nudPadPx.ValueChanged += (_, _) =>
        {
            if (_emptyScene is not null && _targetFrames.Count > 0) ProcessCurrentFrame();
        };
        _timer.Tick += (_, _) =>
        {
            if (_targetFrames.Count == 0) return;
            _currentIdx = (_currentIdx + 1) % _targetFrames.Count;
            ProcessCurrentFrame();
        };

        FormClosed += (_, _) =>
        {
            _timer.Stop();
            _timer.Dispose();
            _pbScene.Image?.Dispose();
            _pbZoom.Image?.Dispose();
            _pbDiff.Image?.Dispose();
        };
    }

    private void LoadTargetFrames()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Foto-Kapan Hedef Kare(leri) Seçin",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        _timer.Stop();
        _targetFrames.Clear();
        foreach (string f in dlg.FileNames)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(f);
                using var ms = new MemoryStream(bytes);
                using var loaded = new Bitmap(ms);
                using var argb = ImageHelper.CloneAs32bppArgb(loaded);
                _targetFrames.Add(FastBitmap.FromBitmap(argb));
            }
            catch { }
        }

        if (_targetFrames.Count > 0)
        {
            _currentIdx = 0;
            if (_emptyScene is not null) ProcessCurrentFrame();
            if (_targetFrames.Count > 1) { _timer.Start(); _btnPlay.Text = "Durdur ⏸"; }
        }
    }

    private void StartSimulation()
    {
        _timer.Stop();
        const int w = 520, h = 340;
        using var bgBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bgBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 195), Color.FromArgb(148, 196, 238), Color.FromArgb(218, 236, 250), 90F);
            g.FillRectangle(sky, 0, 0, w, 195);
            g.FillRectangle(new SolidBrush(Color.FromArgb(115, 122, 132)), 0, 195, w, 145);
            using var dash = new Pen(Color.FromArgb(236, 238, 242), 3) { DashStyle = DashStyle.Dash };
            g.DrawLine(dash, 0, 265, w, 265);
            g.FillRectangle(new SolidBrush(Color.FromArgb(182, 190, 202)), 30, 88, 120, 108);
            g.FillRectangle(new SolidBrush(Color.FromArgb(168, 178, 192)), 340, 72, 145, 124);
        }

        _emptyScene = FastBitmap.FromBitmap(bgBmp);
        _targetFrames.Clear();

        for (int f = 0; f < 22; f++)
        {
            using var frame = (Bitmap)bgBmp.Clone();
            using (var g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int carX = 24 + f * 20;
                int carY = 216 + (int)(Math.Sin(f * 0.4) * 5);

                // Kırmızı spor otomobil (detaylı: camlar, tekerler, plaka)
                g.FillRectangle(new SolidBrush(Color.FromArgb(212, 42, 46)), carX, carY, 96, 30);
                g.FillPolygon(new SolidBrush(Color.FromArgb(190, 34, 38)), new[]
                {
                    new Point(carX + 16, carY),
                    new Point(carX + 30, carY - 20),
                    new Point(carX + 70, carY - 20),
                    new Point(carX + 82, carY)
                });
                g.FillPolygon(new SolidBrush(Color.FromArgb(196, 224, 246)), new[]
                {
                    new Point(carX + 22, carY - 2),
                    new Point(carX + 33, carY - 16),
                    new Point(carX + 66, carY - 16),
                    new Point(carX + 76, carY - 2)
                });
                g.FillEllipse(Brushes.Black, carX + 12, carY + 20, 22, 22);
                g.FillEllipse(Brushes.Silver, carX + 17, carY + 25, 12, 12);
                g.FillEllipse(Brushes.Black, carX + 62, carY + 20, 22, 22);
                g.FillEllipse(Brushes.Silver, carX + 67, carY + 25, 12, 12);
                g.DrawString("17", new Font("Consolas", 8F, FontStyle.Bold), Brushes.White, carX + 40, carY + 8);
            }
            _targetFrames.Add(FastBitmap.FromBitmap(frame));
        }

        _currentIdx = 0;
        ProcessCurrentFrame();
        _timer.Start();
        _btnPlay.Text = "Durdur ⏸";
    }

    private void ProcessCurrentFrame()
    {
        if (_emptyScene is null || _targetFrames.Count == 0) return;

        FastBitmap curr = _targetFrames[_currentIdx];
        int w = curr.Width, h = curr.Height;
        FastBitmap bg = MorphologyHelper.ResizeBilinear(_emptyScene, w, h);
        int thresh = _tbDiffThresh.Value;

        var diffBin = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                curr.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                bg.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                int d = (Math.Abs(r1 - r2) + Math.Abs(g1 - g2) + Math.Abs(b1 - b2)) / 3;
                byte v = d >= thresh ? (byte)255 : (byte)0;
                diffBin.SetPixel(x, y, v, v, v);
            }
        }

        FastBitmap cleaned = MorphologyHelper.ApplyMorphology(diffBin, MorphOperation.Opening, StructuringElement.Square3x3, 128, 1);
        ImageHelper.SetPictureBoxImage(_pbDiff, cleaned.ToBitmap());

        long sumX = 0, sumY = 0;
        int count = 0;
        int minX = w, maxX = 0, minY = h, maxY = 0;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                cleaned.GetPixel(x, y, out byte v, out _, out _);
                if (v >= 128)
                {
                    sumX += x; sumY += y; count++;
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
            }
        }

        Bitmap vis = curr.ToBitmap();
        if (count >= 25 && maxX > minX && maxY > minY)
        {
            double cx = sumX / (double)count;
            double cy = sumY / (double)count;
            int pad = (int)_nudPadPx.Value;

            int cropX1 = Math.Max(0, minX - pad);
            int cropY1 = Math.Max(0, minY - pad);
            int cropX2 = Math.Min(w - 1, maxX + pad);
            int cropY2 = Math.Min(h - 1, maxY + pad);
            int cropW = cropX2 - cropX1 + 1;
            int cropH = cropY2 - cropY1 + 1;

            // Manuel kırpma + Bilinear zoom (320 px hedef genişlik)
            var cropped = new FastBitmap(cropW, cropH);
            for (int y = 0; y < cropH; y++)
                for (int x = 0; x < cropW; x++)
                {
                    curr.GetPixel(cropX1 + x, cropY1 + y, out byte r, out byte g, out byte b);
                    cropped.SetPixel(x, y, r, g, b);
                }

            double zoomFactor = Math.Clamp(340.0 / Math.Max(cropW, cropH), 1.5, 5.0);
            int zoomW = (int)Math.Round(cropW * zoomFactor);
            int zoomH = (int)Math.Round(cropH * zoomFactor);
            FastBitmap zoomed = MorphologyHelper.ResizeBilinear(cropped, zoomW, zoomH);
            ImageHelper.SetPictureBoxImage(_pbZoom, zoomed.ToBitmap());

            using (var g = Graphics.FromImage(vis))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var rectPen = new Pen(Color.FromArgb(239, 68, 68), 2.5F);
                g.DrawRectangle(rectPen, cropX1, cropY1, cropW, cropH);
                int rad = Math.Max(14, Math.Min(cropW, cropH) / 4);
                g.DrawEllipse(rectPen, (float)cx - rad, (float)cy - rad, rad * 2, rad * 2);
                g.DrawLine(rectPen, (float)cx - 16, (float)cy, (float)cx + 16, (float)cy);
                g.DrawLine(rectPen, (float)cx, (float)cy - 16, (float)cx, (float)cy + 16);
            }

            _lblZoomTitle.Text = $"Otomatik Zoomlanan Hedef ({zoomFactor:0.1}× · {cropW}×{cropH} → {zoomW}×{zoomH})";
            _lblStatus.Text = $"Kare {_currentIdx + 1}/{_targetFrames.Count} · Hedef Merkezi: ({cx:0.1}, {cy:0.1}) · Çerçeve: [{cropX1},{cropY1}]–[{cropX2},{cropY2}] · {zoomFactor:0.1}× zoomlandı.";
        }
        else
        {
            ImageHelper.SetPictureBoxImage(_pbZoom, null);
            _lblZoomTitle.Text = "Otomatik Zoomlanan Hedef (Hareket Yok)";
            _lblStatus.Text = $"Kare {_currentIdx + 1}/{_targetFrames.Count} · Sahne sakin, hareket algılanmadı.";
        }

        ImageHelper.SetPictureBoxImage(_pbScene, vis);
    }
}
