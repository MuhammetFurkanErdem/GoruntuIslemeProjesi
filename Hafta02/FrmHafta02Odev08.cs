using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev08 : Form
{
    private sealed record ColorSeed(int X, int Y, byte GrayValue, Color Color);

    private FastBitmap? _grayFast;
    private readonly List<ColorSeed> _seeds = new();
    private Color _activeColor = Color.FromArgb(56, 189, 248);

    private readonly PictureBox _pbGray;
    private readonly PictureBox _pbColorized;
    private readonly Panel _pnlActiveColor;
    private readonly Label _lblCounter;
    private readonly ListBox _lstSeeds;
    private readonly TrackBar _trkIntensityWeight;
    private readonly Label _lblInfo;

    private static readonly Color[] QuickPalette =
    [
        Color.FromArgb(239, 68, 68),   // Kırmızı
        Color.FromArgb(249, 115, 22),  // Turuncu
        Color.FromArgb(250, 204, 21),  // Sarı
        Color.FromArgb(34, 197, 94),   // Yeşil
        Color.FromArgb(14, 165, 233),  // Gökyüzü Mavisi
        Color.FromArgb(59, 130, 246),  // Mavi
        Color.FromArgb(168, 85, 247),  // Mor
        Color.FromArgb(236, 72, 153),  // Pembe
        Color.FromArgb(180, 120, 75),  // Ten / Toprak
        Color.FromArgb(120, 80, 50)    // Kahverengi
    ];

    public FrmHafta02Odev08()
    {
        Text = "Hafta 2 — Ödev 8: 10 Nokta Renk Seçimiyle Siyah-Beyaz Resmi Renklendirme";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbGray = ModernTheme.CreateImageBox();
        _pbGray.Cursor = Cursors.Cross;
        _pbGray.MouseDown += PbGray_MouseDown;
        _pbGray.Paint += PbGray_Paint;

        _pbColorized = ModernTheme.CreateImageBox();

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 12, 16, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Üst kontrol barı
        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _pnlActiveColor = new Panel
        {
            Size = new Size(32, 32),
            BackColor = _activeColor,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand,
            Margin = new Padding(4, 3, 6, 3)
        };
        _pnlActiveColor.Click += (_, _) => PickColorDialog();

        var btnPickColor = ModernTheme.CreateButton("Renk Seç...", ModernButtonVariant.Secondary, width: 98);
        btnPickColor.Click += (_, _) => PickColorDialog();

        var btnColorize = ModernTheme.CreateButton("Renklendir", ModernButtonVariant.Primary, width: 112);
        btnColorize.Click += (_, _) => RunColorization();

        var btnUndo = ModernTheme.CreateButton("Son Noktayı Sil", ModernButtonVariant.Secondary, width: 122);
        btnUndo.Click += (_, _) => RemoveLastSeed();

        var btnClear = ModernTheme.CreateButton("Noktaları Temizle", ModernButtonVariant.Secondary, width: 132);
        btnClear.Click += (_, _) => ClearSeeds();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbColorized.Image, "hafta02_odev08_renklendirilmis.png", this);

        _lblCounter = new Label
        {
            Text = "Noktalar: 0 / 10",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(12, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(_pnlActiveColor);
        flowTop.Controls.Add(btnPickColor);
        flowTop.Controls.Add(btnColorize);
        flowTop.Controls.Add(btnUndo);
        flowTop.Controls.Add(btnClear);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblCounter);

        // Hızlı palet + Gri-ton benzerlik ağırlığı satırı
        var rowPalette = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(2, 6, 2, 0),
            BackColor = Color.Transparent
        };

        rowPalette.Controls.Add(ModernTheme.CreateFieldLabel("Hızlı Renk Paleti:"));
        foreach (Color c in QuickPalette)
        {
            Color swatchColor = c;
            var swatch = new Panel
            {
                Size = new Size(24, 24),
                BackColor = swatchColor,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand,
                Margin = new Padding(2, 4, 4, 2)
            };
            swatch.Click += (_, _) => SetActiveColor(swatchColor);
            rowPalette.Controls.Add(swatch);
        }

        rowPalette.Controls.Add(ModernTheme.CreateFieldLabel("   Gri-Ton Kenar Duyarlılığı:"));
        _trkIntensityWeight = new TrackBar
        {
            Minimum = 1,
            Maximum = 20,
            Value = 8,
            TickFrequency = 2,
            Width = 130,
            AutoSize = false,
            Height = 28,
            Margin = new Padding(0, 4, 4, 0)
        };
        rowPalette.Controls.Add(_trkIntensityWeight);

        var topStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        topStack.Controls.Add(flowTop, 0, 0);
        topStack.Controls.Add(rowPalette, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(topStack, "TOHUM NOKTA RENK YAYILIMI (LUMINANCE KORUMALI YCbCr IDW)");

        // İçerik: Sol Gri Resim, Orta Renklendirilmiş Sonuç, Sağ Tohum Listesi
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Gri Görüntü (Sol Tıkla Renk Noktası Ekle)", _pbGray), 0, 0);
        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Renklendirilmiş Sonuç", _pbColorized), 1, 0);

        var seedCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var seedStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        seedStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        seedStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblList = new Label { Text = "Seçilen Renk Noktaları", Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, AutoSize = true, Padding = new Padding(2, 0, 0, 6) };
        _lstSeeds = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 8.5F), BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false };

        seedStack.Controls.Add(lblList, 0, 0);
        seedStack.Controls.Add(_lstSeeds, 0, 1);
        seedCard.Controls.Add(seedStack);
        bodyGrid.Controls.Add(seedCard, 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin, hızlı paletten veya 'Renk Seç'ten renk alıp gri resim üzerinde noktalar (hedef 10 nokta) işaretleyin.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodyGrid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void SetActiveColor(Color c)
    {
        _activeColor = c;
        _pnlActiveColor.BackColor = c;
    }

    private void PickColorDialog()
    {
        using var dlg = new ColorDialog { Color = _activeColor, FullOpen = true };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            SetActiveColor(dlg.Color);
        }
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        using Bitmap grayBmp = ImageHelper.ToGrayscale(loaded);
        _grayFast = FastBitmap.FromBitmap(grayBmp);
        _seeds.Clear();
        RefreshSeedList();

        ImageHelper.SetPictureBoxImage(_pbGray, _grayFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbColorized, _grayFast.ToBitmap());
        _pbGray.Invalidate();
        _lblInfo.Text = $"Görüntü gri tona çevrildi ({_grayFast.Width}×{_grayFast.Height}). Renk seçip resim üzerine tıklayarak noktaları ekleyin.";
    }

    private void PbGray_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_grayFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbGray, e.Location);
        if (pt is null) return;

        _grayFast.GetPixel(pt.Value.X, pt.Value.Y, out byte gray, out _, out _);
        _seeds.Add(new ColorSeed(pt.Value.X, pt.Value.Y, gray, _activeColor));
        RefreshSeedList();
        _pbGray.Invalidate();
    }

    private void PbGray_Paint(object? sender, PaintEventArgs e)
    {
        if (_seeds.Count == 0 || _pbGray.Image is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Consolas", 8F, FontStyle.Bold);
        using var borderPen = new Pen(Color.White, 2F);

        for (int i = 0; i < _seeds.Count; i++)
        {
            ColorSeed s = _seeds[i];
            PointF sp = ImageHelper.ImageToPictureBoxPoint(_pbGray, new PointF(s.X, s.Y));
            using var brush = new SolidBrush(s.Color);
            g.FillEllipse(brush, sp.X - 7, sp.Y - 7, 14, 14);
            g.DrawEllipse(borderPen, sp.X - 7, sp.Y - 7, 14, 14);

            string idxText = (i + 1).ToString();
            g.DrawString(idxText, font, Brushes.White, sp.X + 8, sp.Y - 7);
        }
    }

    private void RefreshSeedList()
    {
        _lblCounter.Text = $"Noktalar: {_seeds.Count} / 10";
        _lstSeeds.BeginUpdate();
        try
        {
            _lstSeeds.Items.Clear();
            for (int i = 0; i < _seeds.Count; i++)
            {
                ColorSeed s = _seeds[i];
                _lstSeeds.Items.Add($"#{i + 1:00} ({s.X},{s.Y}) G={s.GrayValue} RGB({s.Color.R},{s.Color.G},{s.Color.B})");
            }
        }
        finally
        {
            _lstSeeds.EndUpdate();
        }
    }

    private void RemoveLastSeed()
    {
        if (_seeds.Count == 0) return;
        _seeds.RemoveAt(_seeds.Count - 1);
        RefreshSeedList();
        _pbGray.Invalidate();
    }

    private void ClearSeeds()
    {
        _seeds.Clear();
        RefreshSeedList();
        _pbGray.Invalidate();
        if (_grayFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbColorized, _grayFast.ToBitmap());
        }
    }

    /// <summary>
    /// Saf C# Uzamsal Mesafe + Gri-Ton Benzerliği Ağırlıklı (IDW) YCbCr Renk Yayılımı.
    /// Her pikselin orijinal parlaklığı (Y) korunur, tohum noktalarından ağırlıklı Cb ve Cr aktarılır.
    /// </summary>
    private void RunColorization()
    {
        if (_grayFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_seeds.Count == 0)
        {
            MessageBox.Show(this, "Lütfen gri görüntü üzerinde en az bir renk noktası seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int w = _grayFast.Width;
            int h = _grayFast.Height;
            double diagSq = (double)w * w + (double)h * h;
            double intensityScale = _trkIntensityWeight.Value * 1.5;

            int seedCount = _seeds.Count;
            double[] sx = new double[seedCount];
            double[] sy = new double[seedCount];
            double[] sGray = new double[seedCount];
            double[] sCb = new double[seedCount];
            double[] sCr = new double[seedCount];

            for (int k = 0; k < seedCount; k++)
            {
                ColorSeed s = _seeds[k];
                sx[k] = s.X;
                sy[k] = s.Y;
                sGray[k] = s.GrayValue / 255.0;
                // RGB -> Cb, Cr krominans bileşenleri
                sCb[k] = -0.168736 * s.Color.R - 0.331264 * s.Color.G + 0.5 * s.Color.B;
                sCr[k] = 0.5 * s.Color.R - 0.418688 * s.Color.G - 0.081312 * s.Color.B;
            }

            var dst = new FastBitmap(w, h);
            byte[] srcPx = _grayFast.Pixels;
            byte[] dstPx = dst.Pixels;
            int stride = _grayFast.Stride;

            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + (x * 4);
                    double lum = srcPx[idx]; // Orijinal gri parlaklık (Y)
                    double normLum = lum / 255.0;

                    double wSum = 0.0;
                    double cbSum = 0.0;
                    double crSum = 0.0;

                    for (int k = 0; k < seedCount; k++)
                    {
                        double dx = x - sx[k];
                        double dy = y - sy[k];
                        double spatialDistSq = (dx * dx + dy * dy) / diagSq;
                        double grayDiff = normLum - sGray[k];
                        double combined = spatialDistSq + (intensityScale * grayDiff * grayDiff);
                        double weight = 1.0 / ((combined * combined) + 1e-8);

                        wSum += weight;
                        cbSum += weight * sCb[k];
                        crSum += weight * sCr[k];
                    }

                    double cb = cbSum / wSum;
                    double cr = crSum / wSum;

                    // YCbCr -> RGB (Orijinal Y parlaklığı korunur)
                    int r = ImageHelper.Clamp((int)Math.Round(lum + 1.402 * cr));
                    int g = ImageHelper.Clamp((int)Math.Round(lum - 0.344136 * cb - 0.714136 * cr));
                    int b = ImageHelper.Clamp((int)Math.Round(lum + 1.772 * cb));

                    dstPx[idx] = (byte)b;
                    dstPx[idx + 1] = (byte)g;
                    dstPx[idx + 2] = (byte)r;
                    dstPx[idx + 3] = 255;
                }
            }

            ImageHelper.SetPictureBoxImage(_pbColorized, dst.ToBitmap());
            _lblInfo.Text = $"Renklendirme tamamlandı ({seedCount} tohum nokta · Parlaklık Y korundu · Kenar duyarlılığı: {_trkIntensityWeight.Value}).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DisposeImages()
    {
        _grayFast = null;
        ImageHelper.SetPictureBoxImage(_pbGray, null);
        ImageHelper.SetPictureBoxImage(_pbColorized, null);
    }
}
