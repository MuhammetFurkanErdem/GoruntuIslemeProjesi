using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta08;

/// <summary>
/// Hafta 8 — Ödev 2: Arka Plan Ayırma ve Manzara Resmi ile Birleştirme (Chroma / Düz Duvar Keying).
/// Mouse ile duvar rengi seçimi + Öklid RGB toleransı + Kenardan Taşma (Flood-Fill) / Global Renk modu + morfolojik maske temizleme.
/// </summary>
public sealed class FrmHafta08Odev02 : Form
{
    private FastBitmap? _personSrc;
    private FastBitmap? _bgSrc;
    private FastBitmap? _compositeResult;
    private Color _wallColor = Color.FromArgb(60, 175, 95);

    private readonly PictureBox _pbPerson = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBackground = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbMask = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();

    private readonly Panel _wallSwatch;
    private readonly Label _lblWallRgb;
    private readonly TrackBar _tbTolerance;
    private readonly Label _lblTolerance;
    private readonly RadioButton _rbFloodFill;
    private readonly RadioButton _rbGlobalColor;
    private readonly CheckBox _chkMorphClean;
    private readonly CheckBox _chkFeatherEdge;
    private readonly Label _lblStatus;

    public FrmHafta08Odev02()
    {
        Text = "Hafta 8 - Ödev 2: Arka Plan Ayırma ve Manzara Birleştirme";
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

        // 1. Üst Araç Çubuğu
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnLoadPerson = ModernTheme.CreateButton("1. Kişi / Duvar Resmi", ModernButtonVariant.Primary);
        var btnLoadBg = ModernTheme.CreateButton("2. Manzara Resmi", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Stüdyo & Manzara", ModernButtonVariant.Secondary);
        var btnAutoCorner = ModernTheme.CreateButton("Köşeden Duvar Al", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Birleştir", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _wallSwatch = new Panel
        {
            Size = new Size(24, 24), BackColor = _wallColor,
            BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(8, 6, 4, 2)
        };
        _lblWallRgb = new Label
        {
            Text = $"Duvar: ({_wallColor.R},{_wallColor.G},{_wallColor.B})",
            AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2)
        };

        _tbTolerance = new TrackBar
        {
            Minimum = 8, Maximum = 180, Value = 58, TickFrequency = 20, Width = 140,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblTolerance = new Label
        {
            Text = "Tolerans: 58", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 10, 2)
        };

        _rbFloodFill = new RadioButton
        {
            Text = "Kenardan Taşma (Flood-Fill)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2)
        };
        _rbGlobalColor = new RadioButton
        {
            Text = "Global Renk Benzerliği", Checked = false, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2)
        };

        _chkMorphClean = new CheckBox
        {
            Text = "Morfolojik Temizle", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2)
        };
        _chkFeatherEdge = new CheckBox
        {
            Text = "Kenar Yumuşat", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2)
        };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadPerson, btnLoadBg, btnSample, btnAutoCorner,
            _wallSwatch, _lblWallRgb,
            ModernTheme.CreateFieldLabel("RGB Mesafe:"), _tbTolerance, _lblTolerance,
            _rbFloodFill, _rbGlobalColor, _chkMorphClean, _chkFeatherEdge,
            btnApply, btnSave
        });

        // 2. 2×2 Görüntü Kartları
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));

        _pbPerson.Cursor = Cursors.Cross;
        grid.Controls.Add(ModernTheme.CreateImageCard("1. Düz Duvar Önündeki Kişi (Duvar Rengi İçin Tıklayın)", _pbPerson), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Yeni Arka Plan (Manzara Resmi)", _pbBackground), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Ön Plan Maskesi (Beyaz = Kişi, Siyah = Arka Plan)", _pbMask), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. Birleştirilmiş Sonuç Resmi", _pbResult), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Kişi ve manzara resmi yükleyin (veya 'Örnek Stüdyo & Manzara'ya tıklayın). Kişi resminde duvara tıklayarak referans rengi anında seçebilirsiniz.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 8 · Ödev 2 — Arka Plan Ayırma ve Manzara ile Birleştirme"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Event bağlantıları
        btnLoadPerson.Click += (_, _) => LoadPersonImage();
        btnLoadBg.Click += (_, _) => LoadBackgroundImage();
        btnSample.Click += (_, _) => GenerateSamples();
        btnAutoCorner.Click += (_, _) => { SampleCornerWallColor(); if (_personSrc is not null && _bgSrc is not null) RunComposite(); };
        btnApply.Click += (_, _) => RunComposite();
        btnSave.Click += (_, _) =>
        {
            if (_compositeResult is null) return;
            using Bitmap bmp = _compositeResult.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta8_odev2_manzara_birlestirme.png", this);
        };

        _pbPerson.MouseDown += PbPerson_MouseDown;
        _tbTolerance.Scroll += (_, _) => _lblTolerance.Text = $"Tolerans: {_tbTolerance.Value}";
        _tbTolerance.MouseUp += (_, _) => { if (_personSrc is not null && _bgSrc is not null) RunComposite(); };
        _rbFloodFill.CheckedChanged += (_, _) => { if (_personSrc is not null && _bgSrc is not null) RunComposite(); };
        _chkMorphClean.CheckedChanged += (_, _) => { if (_personSrc is not null && _bgSrc is not null) RunComposite(); };
        _chkFeatherEdge.CheckedChanged += (_, _) => { if (_personSrc is not null && _bgSrc is not null) RunComposite(); };

        FormClosed += (_, _) =>
        {
            _pbPerson.Image?.Dispose();
            _pbBackground.Image?.Dispose();
            _pbMask.Image?.Dispose();
            _pbResult.Image?.Dispose();
        };
    }

    private void LoadPersonImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;
        _personSrc = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbPerson, _personSrc.ToBitmap());
        SampleCornerWallColor();
        if (_bgSrc is not null) RunComposite();
    }

    private void LoadBackgroundImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;
        _bgSrc = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbBackground, _bgSrc.ToBitmap());
        if (_personSrc is not null) RunComposite();
    }

    private void SampleCornerWallColor()
    {
        if (_personSrc is null) return;
        int w = _personSrc.Width;
        int h = _personSrc.Height;
        int sumR = 0, sumG = 0, sumB = 0, cnt = 0;

        (int X, int Y)[] corners = [(2, 2), (w - 3, 2), (2, Math.Min(h - 3, h / 3)), (w - 3, Math.Min(h - 3, h / 3))];
        foreach (var c in corners)
        {
            _personSrc.GetPixel(Math.Clamp(c.X, 0, w - 1), Math.Clamp(c.Y, 0, h - 1), out byte r, out byte g, out byte b);
            sumR += r; sumG += g; sumB += b; cnt++;
        }

        SetWallColor(Color.FromArgb(sumR / cnt, sumG / cnt, sumB / cnt));
    }

    private void SetWallColor(Color c)
    {
        _wallColor = c;
        _wallSwatch.BackColor = c;
        _lblWallRgb.Text = $"Duvar: ({c.R},{c.G},{c.B})";
    }

    private void PbPerson_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_personSrc is null || e.Button != MouseButtons.Left) return;
        Point? imgPt = ImageHelper.TranslateZoomMousePosition(_pbPerson, e.Location);
        if (imgPt is null) return;

        _personSrc.GetPixel(imgPt.Value.X, imgPt.Value.Y, out byte r, out byte g, out byte b);
        SetWallColor(Color.FromArgb(r, g, b));
        if (_bgSrc is not null) RunComposite();
    }

    private void GenerateSamples()
    {
        const int w = 440, h = 300;
        // 1. Düz duvar önünde kişi
        using (var personBmp = new Bitmap(w, h))
        using (var g = Graphics.FromImage(personBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var wall = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(196, 214, 228), Color.FromArgb(172, 194, 212), 45F);
            g.FillRectangle(wall, 0, 0, w, h);

            // Kişi silueti (saç, baş, boyun, ceket, gömlek)
            g.FillPie(new SolidBrush(Color.FromArgb(44, 62, 92)), 120, 178, 200, 220, 180, 180);
            g.FillPolygon(new SolidBrush(Color.FromArgb(238, 240, 245)), new[] { new Point(198, 178), new Point(242, 178), new Point(220, 245) });
            g.FillRectangle(new SolidBrush(Color.FromArgb(228, 184, 154)), 202, 148, 36, 40);
            g.FillEllipse(new SolidBrush(Color.FromArgb(238, 196, 166)), 172, 52, 96, 114);
            g.FillPie(new SolidBrush(Color.FromArgb(52, 36, 28)), 168, 44, 104, 82, 180, 180);
            g.FillEllipse(new SolidBrush(Color.FromArgb(30, 32, 38)), 198, 100, 10, 10);
            g.FillEllipse(new SolidBrush(Color.FromArgb(30, 32, 38)), 232, 100, 10, 10);
            g.DrawArc(new Pen(Color.FromArgb(165, 78, 72), 3), 203, 128, 34, 18, 10, 160);

            _personSrc = FastBitmap.FromBitmap(personBmp);
        }

        // 2. Gün batımı dağ ve deniz manzarası
        using (var bgBmp = new Bitmap(w, h))
        using (var g = Graphics.FromImage(bgBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 190), Color.FromArgb(38, 68, 132), Color.FromArgb(245, 148, 92), 90F);
            g.FillRectangle(sky, 0, 0, w, 190);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 232, 148)), 310, 88, 70, 70);
            g.FillPolygon(new SolidBrush(Color.FromArgb(62, 52, 82)), new[] { new Point(0, 190), new Point(95, 102), new Point(205, 190) });
            g.FillPolygon(new SolidBrush(Color.FromArgb(82, 62, 94)), new[] { new Point(155, 190), new Point(275, 118), new Point(440, 190) });
            using var sea = new LinearGradientBrush(new Rectangle(0, 188, w, 112), Color.FromArgb(28, 78, 128), Color.FromArgb(14, 42, 78), 90F);
            g.FillRectangle(sea, 0, 188, w, 112);
            g.FillEllipse(new SolidBrush(Color.FromArgb(110, 255, 210, 120)), 305, 200, 80, 18);

            _bgSrc = FastBitmap.FromBitmap(bgBmp);
        }

        ImageHelper.SetPictureBoxImage(_pbPerson, _personSrc.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbBackground, _bgSrc.ToBitmap());
        SampleCornerWallColor();
        RunComposite();
    }

    private void RunComposite()
    {
        if (_personSrc is null || _bgSrc is null)
        {
            MessageBox.Show("Lütfen hem kişi (düz duvar) resmini hem de manzara resmini yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int w = _personSrc.Width;
            int h = _personSrc.Height;
            int tol = _tbTolerance.Value;
            double tolSq = tol * tol;

            // Arka plan manzarasını kişi resmiyle aynı boyuta getir
            FastBitmap resizedBg = MorphologyHelper.ResizeBilinear(_bgSrc, w, h);

            // Arka plan maskesi: true = arka plan (duvar), false = ön plan (kişi)
            var isBg = new bool[h, w];

            bool MatchesWall(int x, int y)
            {
                _personSrc.GetPixel(x, y, out byte r, out byte g, out byte b);
                int dr = r - _wallColor.R;
                int dg = g - _wallColor.G;
                int db = b - _wallColor.B;
                return (dr * dr + dg * dg + db * db) <= tolSq;
            }

            if (_rbFloodFill.Checked)
            {
                // Kenar piksellerinden başlayarak Flood-Fill (BFS) ile yalnızca dış duvarı ayır
                var queue = new Queue<(int X, int Y)>();
                void TrySeed(int x, int y)
                {
                    if (!isBg[y, x] && MatchesWall(x, y))
                    {
                        isBg[y, x] = true;
                        queue.Enqueue((x, y));
                    }
                }

                for (int x = 0; x < w; x++) { TrySeed(x, 0); TrySeed(x, h - 1); }
                for (int y = 0; y < h; y++) { TrySeed(0, y); TrySeed(w - 1, y); }

                while (queue.Count > 0)
                {
                    (int cx, int cy) = queue.Dequeue();
                    if (cx > 0) TrySeed(cx - 1, cy);
                    if (cx < w - 1) TrySeed(cx + 1, cy);
                    if (cy > 0) TrySeed(cx, cy - 1);
                    if (cy < h - 1) TrySeed(cx, cy + 1);
                }
            }
            else
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        isBg[y, x] = MatchesWall(x, y);
            }

            // Ön plan maskesini (Beyaz = Kişi = 255, Siyah = Duvar = 0) FastBitmap'e aktar
            var fgMask = new FastBitmap(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    byte v = isBg[y, x] ? (byte)0 : (byte)255;
                    fgMask.SetPixel(x, y, v, v, v);
                }
            }

            if (_chkMorphClean.Checked)
            {
                fgMask = MorphologyHelper.ApplyMorphology(fgMask, MorphOperation.Closing, StructuringElement.Square3x3, 128, 1);
                fgMask = MorphologyHelper.ApplyMorphology(fgMask, MorphOperation.Opening, StructuringElement.Square3x3, 128, 1);
            }

            FastBitmap alphaMap = _chkFeatherEdge.Checked ? FilterHelper.ApplyMean(fgMask, 3) : fgMask;
            ImageHelper.SetPictureBoxImage(_pbMask, alphaMap.ToBitmap());

            var result = new FastBitmap(w, h);
            int fgPixels = 0;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    alphaMap.GetPixel(x, y, out byte aByte, out _, out _);
                    double alpha = aByte / 255.0;
                    if (alpha >= 0.5) fgPixels++;

                    _personSrc.GetPixel(x, y, out byte pr, out byte pg, out byte pb);
                    resizedBg.GetPixel(x, y, out byte br, out byte bg, out byte bb);

                    byte rr = (byte)ImageHelper.Clamp((int)Math.Round(pr * alpha + br * (1.0 - alpha)));
                    byte gg = (byte)ImageHelper.Clamp((int)Math.Round(pg * alpha + bg * (1.0 - alpha)));
                    byte bl = (byte)ImageHelper.Clamp((int)Math.Round(pb * alpha + bb * (1.0 - alpha)));
                    result.SetPixel(x, y, rr, gg, bl);
                }
            }

            _compositeResult = result;
            ImageHelper.SetPictureBoxImage(_pbResult, result.ToBitmap());

            double fgRatio = fgPixels * 100.0 / (w * h);
            _lblStatus.Text = $"Birleştirme tamamlandı ({w}×{h}) · Ön plan (kişi): %{fgRatio:0.1} · Mod: {(_rbFloodFill.Checked ? "Flood-Fill" : "Global RGB")} · Tolerans: {tol}.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
