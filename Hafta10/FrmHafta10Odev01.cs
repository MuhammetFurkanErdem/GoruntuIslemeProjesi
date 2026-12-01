using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta10;

/// <summary>
/// Hafta 10 — Ödev 1 (Slayt 24–26 Ara Ödev): Mantıksal AND Maskeleme.
/// Mouse ile dairesel veya poligon hedef seçimi → S/B Maske → Bitsel AND izolasyonu →
/// (1) Slayt 25 1.1x/0.8x aydınlatma, (2) Dış kısmı bulanıklaştırma, (3) Hedef bölgesini büyütme (büyüteç).
/// </summary>
public sealed class FrmHafta10Odev01 : Form
{
    private FastBitmap? _source;
    private FastBitmap? _lastResult;

    // Daire seçimi
    private bool _draggingCircle;
    private Point _circleCenter;
    private int _circleRadius;

    // Poligon seçimi
    private readonly List<Point> _polyPoints = [];
    private bool _polyClosed;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbMask = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAndIsolated = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();

    private readonly RadioButton _rbCircleSel;
    private readonly RadioButton _rbPolySel;
    private readonly RadioButton _rbModeSlide25;
    private readonly RadioButton _rbModeOuterBlur;
    private readonly RadioButton _rbModeZoomTarget;
    private readonly ComboBox _cmbBlurKernel;
    private readonly NumericUpDown _nudZoomFactor;
    private readonly Label _lblResultTitle;
    private readonly Label _lblStatus;

    public FrmHafta10Odev01()
    {
        Text = "Hafta 10 - Ödev 1: Mantıksal AND Maskeleme (Dış Bulanık & Hedef Büyütme)";
        MinimumSize = new Size(1180, 740);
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

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Cadde & Araçlar Üret", ModernButtonVariant.Secondary);
        var btnClosePoly = ModernTheme.CreateButton("Poligonu Kapat", ModernButtonVariant.Secondary);
        var btnClearSel = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("AND Maskeyi Uygula", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _rbCircleSel = new RadioButton { Text = "Dairesel Seçim (Sürükle)", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2) };
        _rbPolySel = new RadioButton { Text = "Poligon Seçim (Tıkla)", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };

        row1.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample, _rbCircleSel, _rbPolySel, btnClosePoly, btnClearSel, btnApply, btnSave
        });

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        _rbModeSlide25 = new RadioButton { Text = "1. Slayt 25 Modu (İç 1.1× / Dış 0.8×)", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 12, 2) };
        _rbModeOuterBlur = new RadioButton { Text = "2. Dış Kısmı Bulanıklaştırma (Ödev)", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 10, 2) };
        _rbModeZoomTarget = new RadioButton { Text = "3. Hedef Bölgesini Büyütme / Büyüteç (Ödev)", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 10, 2) };

        _cmbBlurKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70, Margin = new Padding(0, 6, 10, 2) };
        _cmbBlurKernel.Items.AddRange(["5×5", "7×7", "9×9", "11×11"]);
        _cmbBlurKernel.SelectedIndex = 2;

        _nudZoomFactor = new NumericUpDown { Minimum = 1.3M, Maximum = 3.5M, Increment = 0.2M, DecimalPlaces = 1, Value = 1.8M, Width = 58, Margin = new Padding(0, 6, 8, 2) };

        row2.Controls.AddRange(new Control[]
        {
            _rbModeSlide25, _rbModeOuterBlur, _rbModeZoomTarget,
            ModernTheme.CreateFieldLabel("Dış Bulanıklık:"), _cmbBlurKernel,
            ModernTheme.CreateFieldLabel("Büyütme (×):"), _nudZoomFactor
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        _pbOriginal.Cursor = Cursors.Cross;
        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Resim (Mouse ile Hedef Bölgesi Seçin)", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. İkili Maske (Hedef = 255 / 11111111 · Dış = 0)", _pbMask), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Bitsel AND (Orijinal & Maske) ile İzole Hedef", _pbAndIsolated), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. İşlenmiş Sonuç", _pbResult, out _lblResultTitle), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Orijinal resim üzerinde dairesel alan sürükleyin veya poligon köşeleri tıklayıp 3 AND maskeleme modunu kıyaslayın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(row1, "Hafta 10 · Ödev 1 — Mantıksal AND Maskeleme & Hedef Seçimi"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(row2, "Birleştirme Modları"), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoad.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _source = FastBitmap.FromBitmap(bmp);
            ClearSelection();
            ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        };
        btnSample.Click += (_, _) => GenerateStreetSample();
        btnClosePoly.Click += (_, _) =>
        {
            if (_polyPoints.Count >= 3) { _polyClosed = true; _pbOriginal.Invalidate(); ApplyMaskPipeline(); }
        };
        btnClearSel.Click += (_, _) => ClearSelection();
        btnApply.Click += (_, _) => ApplyMaskPipeline();
        btnSave.Click += (_, _) =>
        {
            if (_lastResult is null) return;
            using Bitmap bmp = _lastResult.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta10_odev1_and_maske.png", this);
        };

        _rbModeSlide25.CheckedChanged += (_, _) => { if (_source is not null && HasSelection()) ApplyMaskPipeline(); };
        _rbModeOuterBlur.CheckedChanged += (_, _) => { if (_source is not null && HasSelection()) ApplyMaskPipeline(); };
        _rbModeZoomTarget.CheckedChanged += (_, _) => { if (_source is not null && HasSelection()) ApplyMaskPipeline(); };
        _cmbBlurKernel.SelectedIndexChanged += (_, _) => { if (_source is not null && HasSelection() && _rbModeOuterBlur.Checked) ApplyMaskPipeline(); };
        _nudZoomFactor.ValueChanged += (_, _) => { if (_source is not null && HasSelection() && _rbModeZoomTarget.Checked) ApplyMaskPipeline(); };

        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.MouseMove += PbOriginal_MouseMove;
        _pbOriginal.MouseUp += PbOriginal_MouseUp;
        _pbOriginal.Paint += PbOriginal_Paint;

        GenerateStreetSample();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbMask.Image?.Dispose();
            _pbAndIsolated.Image?.Dispose();
            _pbResult.Image?.Dispose();
        };
    }

    private bool HasSelection() =>
        (_rbCircleSel.Checked && _circleRadius >= 6) || (_rbPolySel.Checked && _polyPoints.Count >= 3);

    private void ClearSelection()
    {
        _circleRadius = 0;
        _polyPoints.Clear();
        _polyClosed = false;
        _pbOriginal.Invalidate();
    }

    private void GenerateStreetSample()
    {
        const int w = 480, h = 320;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(200, 214, 232));
            // Binalar (sol ve sağ cadde cepheleri)
            g.FillRectangle(new SolidBrush(Color.FromArgb(168, 174, 184)), 0, 25, 115, 295);
            g.FillRectangle(new SolidBrush(Color.FromArgb(152, 146, 140)), 360, 15, 120, 305);
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                {
                    g.FillRectangle(new SolidBrush(Color.FromArgb(62, 74, 92)), 14 + c * 32, 42 + r * 48, 20, 28);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(58, 66, 82)), 374 + c * 32, 32 + r * 48, 20, 28);
                }

            // Cadde asfaltı
            g.FillPolygon(new SolidBrush(Color.FromArgb(112, 118, 128)), new[] { new Point(115, 320), new Point(185, 85), new Point(295, 85), new Point(360, 320) });
            using var lanePen = new Pen(Color.FromArgb(232, 235, 240), 3) { DashStyle = DashStyle.Dash };
            g.DrawLine(lanePen, 240, 88, 240, 320);

            // Park halindeki araçlar (sağ altta hedef kırmızı araba — Slayt 24–26 gibi!)
            g.FillRectangle(new SolidBrush(Color.FromArgb(72, 96, 142)), 145, 190, 56, 32);
            g.FillRectangle(new SolidBrush(Color.FromArgb(208, 52, 48)), 286, 205, 64, 34);
            g.FillRectangle(new SolidBrush(Color.FromArgb(198, 224, 244)), 298, 210, 38, 14);
            g.FillEllipse(Brushes.Black, 292, 232, 16, 16);
            g.FillEllipse(Brushes.Black, 328, 232, 16, 16);
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());

        // Hedef aracın üzerine hazır dairesel seçim
        _rbCircleSel.Checked = true;
        _circleCenter = new Point(318, 224);
        _circleRadius = 46;
        _pbOriginal.Invalidate();
        ApplyMaskPipeline();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_source is null) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        if (_rbCircleSel.Checked && e.Button == MouseButtons.Left)
        {
            _draggingCircle = true;
            _circleCenter = pt.Value;
            _circleRadius = 2;
            _pbOriginal.Invalidate();
        }
        else if (_rbPolySel.Checked)
        {
            if (e.Button == MouseButtons.Right && _polyPoints.Count >= 3)
            {
                _polyClosed = true;
                _pbOriginal.Invalidate();
                ApplyMaskPipeline();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                if (_polyClosed) { _polyPoints.Clear(); _polyClosed = false; }
                _polyPoints.Add(pt.Value);
                _pbOriginal.Invalidate();
            }
        }
    }

    private void PbOriginal_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_draggingCircle || !_rbCircleSel.Checked) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;
        double dx = pt.Value.X - _circleCenter.X;
        double dy = pt.Value.Y - _circleCenter.Y;
        _circleRadius = (int)Math.Round(Math.Sqrt(dx * dx + dy * dy));
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_draggingCircle) return;
        _draggingCircle = false;
        _pbOriginal.Invalidate();
        if (_circleRadius >= 6) ApplyMaskPipeline();
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_source is null) return;
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_rbCircleSel.Checked && _circleRadius >= 4)
        {
            PointF? c = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _circleCenter);
            PointF? edge = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, new Point(_circleCenter.X + _circleRadius, _circleCenter.Y));
            if (c.HasValue && edge.HasValue)
            {
                float r = Math.Abs(edge.Value.X - c.Value.X);
                using var pen = new Pen(Color.FromArgb(255, 65, 65), 2F) { DashStyle = DashStyle.Dash };
                g.DrawEllipse(pen, c.Value.X - r, c.Value.Y - r, r * 2F, r * 2F);
            }
        }
        else if (_rbPolySel.Checked && _polyPoints.Count > 0)
        {
            var pts = new List<PointF>();
            foreach (Point p in _polyPoints)
            {
                PointF? m = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, p);
                if (m.HasValue) pts.Add(m.Value);
            }
            if (pts.Count >= 2)
            {
                using var pen = new Pen(Color.FromArgb(255, 65, 65), 2F);
                g.DrawLines(pen, pts.ToArray());
                if (_polyClosed) g.DrawLine(pen, pts[^1], pts[0]);
            }
            foreach (PointF pf in pts) g.FillEllipse(Brushes.Yellow, pf.X - 3.5F, pf.Y - 3.5F, 7F, 7F);
        }
    }

    private void ApplyMaskPipeline()
    {
        if (_source is null || !HasSelection())
        {
            MessageBox.Show("Lütfen önce resim üzerinde dairesel veya poligon bir hedef bölgesi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int w = _source.Width, h = _source.Height;
            var maskFb = new FastBitmap(w, h);
            int minX = w, maxX = 0, minY = h, maxY = 0;

            if (_rbCircleSel.Checked)
            {
                double rSq = (double)_circleRadius * _circleRadius;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        double dx = x - _circleCenter.X, dy = y - _circleCenter.Y;
                        if (dx * dx + dy * dy <= rSq)
                        {
                            maskFb.SetPixel(x, y, 255, 255, 255);
                            if (x < minX) minX = x; if (x > maxX) maxX = x;
                            if (y < minY) minY = y; if (y > maxY) maxY = y;
                        }
                    }
                }
            }
            else
            {
                bool[,] inside = GeometryHelper.BuildPolygonMask(w, h, _polyPoints);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (inside[y, x])
                        {
                            maskFb.SetPixel(x, y, 255, 255, 255);
                            if (x < minX) minX = x; if (x > maxX) maxX = x;
                            if (y < minY) minY = y; if (y > maxY) maxY = y;
                        }
                    }
                }
            }

            // Bitsel AND ile hedef bölgeyi izole et (Orijinal & Maske)
            FastBitmap andIsolated = BitwiseHelper.ApplyBitwise(_source, maskFb, BitwiseOp.And);
            ImageHelper.SetPictureBoxImage(_pbMask, maskFb.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbAndIsolated, andIsolated.ToBitmap());

            FastBitmap result;
            if (_rbModeSlide25.Checked)
            {
                // Slayt 25: Hedef 1.1x aydınlat, dışarısı 0.8x karart
                result = new FastBitmap(w, h);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        maskFb.GetPixel(x, y, out byte mv, out _, out _);
                        if (mv == 255)
                        {
                            andIsolated.GetPixel(x, y, out byte r, out byte g, out byte b);
                            result.SetPixel(x, y,
                                (byte)ImageHelper.Clamp((int)Math.Round(r * 1.1)),
                                (byte)ImageHelper.Clamp((int)Math.Round(g * 1.1)),
                                (byte)ImageHelper.Clamp((int)Math.Round(b * 1.1)));
                        }
                        else
                        {
                            _source.GetPixel(x, y, out byte r, out byte g, out byte b);
                            result.SetPixel(x, y,
                                (byte)ImageHelper.Clamp((int)Math.Round(r * 0.8)),
                                (byte)ImageHelper.Clamp((int)Math.Round(g * 0.8)),
                                (byte)ImageHelper.Clamp((int)Math.Round(b * 0.8)));
                        }
                    }
                }
                _lblResultTitle.Text = "4. Slayt 25 Modu (Hedef 1.1× Aydınlık · Dış 0.8× Karanlık)";
            }
            else if (_rbModeOuterBlur.Checked)
            {
                // Ödev Mod 2: Dış kısım bulanık, AND hedefli iç kısım net
                int kSize = _cmbBlurKernel.SelectedIndex switch { 0 => 5, 1 => 7, 3 => 11, _ => 9 };
                FastBitmap blurredOuter = FilterHelper.ApplyGaussian(_source, kSize, kSize / 3.0);
                result = new FastBitmap(w, h);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        maskFb.GetPixel(x, y, out byte mv, out _, out _);
                        if (mv == 255)
                        {
                            andIsolated.GetPixel(x, y, out byte r, out byte g, out byte b);
                            result.SetPixel(x, y, r, g, b);
                        }
                        else
                        {
                            blurredOuter.GetPixel(x, y, out byte r, out byte g, out byte b);
                            result.SetPixel(x, y, r, g, b);
                        }
                    }
                }
                _lblResultTitle.Text = $"4. Dış Bulanıklaştırma (Gauss {kSize}×{kSize}) + Net AND Hedefi";
            }
            else
            {
                // Ödev Mod 3: AND ile ayrılan hedef bölgesini manuel Bilinear ölçekleyip büyüteç gibi yerleştir
                double zoom = (double)_nudZoomFactor.Value;
                result = _source.Clone();
                if (maxX > minX && maxY > minY)
                {
                    int bw = maxX - minX + 1, bh = maxY - minY + 1;
                    var cropSrc = new FastBitmap(bw, bh);
                    var cropMask = new FastBitmap(bw, bh);
                    for (int y = 0; y < bh; y++)
                    {
                        for (int x = 0; x < bw; x++)
                        {
                            andIsolated.GetPixel(minX + x, minY + y, out byte r, out byte g, out byte b);
                            cropSrc.SetPixel(x, y, r, g, b);
                            maskFb.GetPixel(minX + x, minY + y, out byte mv, out _, out _);
                            cropMask.SetPixel(x, y, mv, mv, mv);
                        }
                    }

                    int zw = Math.Max(2, (int)Math.Round(bw * zoom));
                    int zh = Math.Max(2, (int)Math.Round(bh * zoom));
                    FastBitmap zoomedTarget = MorphologyHelper.ResizeBilinear(cropSrc, zw, zh);
                    FastBitmap zoomedMask = MorphologyHelper.ResizeBilinear(cropMask, zw, zh);

                    int centerX = (minX + maxX) / 2;
                    int centerY = (minY + maxY) / 2;
                    int dstStartX = centerX - zw / 2;
                    int dstStartY = centerY - zh / 2;

                    for (int y = 0; y < zh; y++)
                    {
                        int dy = dstStartY + y;
                        if (dy < 0 || dy >= h) continue;
                        for (int x = 0; x < zw; x++)
                        {
                            int dx = dstStartX + x;
                            if (dx < 0 || dx >= w) continue;
                            zoomedMask.GetPixel(x, y, out byte mv, out _, out _);
                            if (mv >= 128)
                            {
                                zoomedTarget.GetPixel(x, y, out byte r, out byte g, out byte b);
                                result.SetPixel(dx, dy, r, g, b);
                            }
                            else if (mv >= 35)
                            {
                                // Büyüteç dış çerçeve vurgusu
                                result.SetPixel(dx, dy, 255, 224, 0);
                            }
                        }
                    }
                }
                _lblResultTitle.Text = $"4. Hedef Bölgesini Büyütme (Büyüteç ×{zoom:0.0})";
            }

            _lastResult = result;
            ImageHelper.SetPictureBoxImage(_pbResult, result.ToBitmap());
            _lblStatus.Text = "Bitsel AND maskeleme (Orijinal & Maske) tamamlandı ve seçili görselleştirme modu uygulandı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
