using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 11: Camdaki Yansımayı Kaldırma / Arka Plan Düzeltme (W9 Slayt 67).
/// (1) Işık kapalıyken camdan net dış manzara + (2) Işık açıkken oda aydınlık ama camda yansıma olan görüntü.
/// Mouse ile cam poligonu/dikdörtgeni seçimi (veya otomatik fark maskesi) ile kenar yumuşatmalı birleştirme yapar.
/// </summary>
public sealed class FrmHafta09Odev11 : Form
{
    private FastBitmap? _darkRoomClearView;
    private FastBitmap? _litRoomReflection;
    private FastBitmap? _fixedOutput;

    private readonly List<Point> _polyPoints = [];
    private bool _polyClosed;
    private bool _draggingRect;
    private Point _rectStart;
    private Rectangle _selectedRect;

    private readonly PictureBox _pbClearOut = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbLitReflect = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();

    private readonly RadioButton _rbPolygon;
    private readonly RadioButton _rbRect;
    private readonly RadioButton _rbAutoMask;
    private readonly TrackBar _tbFeather;
    private readonly Label _lblFeather;
    private readonly TrackBar _tbStrength;
    private readonly Label _lblStrength;
    private readonly Label _lblStatus;

    public FrmHafta09Odev11()
    {
        Text = "Hafta 9 - Ödev 11: Camdaki Yansımayı Kaldırma / Arka Plan Düzeltme";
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
        var btnLoad1 = ModernTheme.CreateButton("1. Işık Kapalı (Net Manzara)", ModernButtonVariant.Primary);
        var btnLoad2 = ModernTheme.CreateButton("2. Işık Açık (Yansımalı)", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Gece Penceresi Üret", ModernButtonVariant.Secondary);
        var btnClosePoly = ModernTheme.CreateButton("Çokgeni Kapat", ModernButtonVariant.Secondary);
        var btnClearSel = ModernTheme.CreateButton("Seçimi Temizle", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Yansımayı Kaldır", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _rbPolygon = new RadioButton { Text = "Cam Poligonu", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(6, 8, 6, 2) };
        _rbRect = new RadioButton { Text = "Cam Dikdörtgeni", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 6, 2) };
        _rbAutoMask = new RadioButton { Text = "Otomatik Cam Farkı", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };

        _tbFeather = new TrackBar { Minimum = 0, Maximum = 15, Value = 5, TickFrequency = 3, Width = 95, Margin = new Padding(0, 2, 4, 0) };
        _lblFeather = new Label { Text = "Yumuşatma: 5", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2) };

        _tbStrength = new TrackBar { Minimum = 10, Maximum = 100, Value = 100, TickFrequency = 10, Width = 105, Margin = new Padding(0, 2, 4, 0) };
        _lblStrength = new Label { Text = "Güç: %100", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad1, btnLoad2, btnSample,
            _rbPolygon, _rbRect, _rbAutoMask, btnClosePoly, btnClearSel,
            _tbFeather, _lblFeather, _tbStrength, _lblStrength,
            btnApply, btnSave
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _pbLitReflect.Cursor = Cursors.Cross;
        grid.Controls.Add(ModernTheme.CreateImageCard("1. Işık Kapalı — Camdan Net Dış Manzara", _pbClearOut), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Işık Açık — Cam Bölgesini Mouse ile Seçin", _pbLitReflect), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Sonuç — Oda Aydınlık & Cam Yansımasız", _pbResult), 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("2. resim üzerinde cam köşelerine tıklayıp sağ tık/butonla kapatın (veya Otomatik Cam Farkı modunu kullanın) ve 'Yansımayı Kaldır'a basın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 11 — Camdaki Yansımayı Kaldırma & Oda/Manzara Birleştirme"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        btnLoad1.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _darkRoomClearView = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbClearOut, _darkRoomClearView.ToBitmap());
        };
        btnLoad2.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _litRoomReflection = FastBitmap.FromBitmap(bmp);
            ClearSelection();
            ImageHelper.SetPictureBoxImage(_pbLitReflect, _litRoomReflection.ToBitmap());
        };
        btnSample.Click += (_, _) => GenerateNightWindowSample();
        btnClosePoly.Click += (_, _) =>
        {
            if (_polyPoints.Count >= 3) { _polyClosed = true; _pbLitReflect.Invalidate(); RemoveReflection(); }
        };
        btnClearSel.Click += (_, _) => ClearSelection();
        btnApply.Click += (_, _) => RemoveReflection();
        btnSave.Click += (_, _) =>
        {
            if (_fixedOutput is null) return;
            using Bitmap bmp = _fixedOutput.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev11_yansimasiz_cam.png", this);
        };

        _tbFeather.Scroll += (_, _) => { _lblFeather.Text = $"Yumuşatma: {_tbFeather.Value}"; if (_fixedOutput is not null) RemoveReflection(); };
        _tbStrength.Scroll += (_, _) => { _lblStrength.Text = $"Güç: %{_tbStrength.Value}"; if (_fixedOutput is not null) RemoveReflection(); };
        _rbAutoMask.CheckedChanged += (_, _) => { _pbLitReflect.Invalidate(); if (_rbAutoMask.Checked && _darkRoomClearView is not null && _litRoomReflection is not null) RemoveReflection(); };

        _pbLitReflect.MouseDown += PbLit_MouseDown;
        _pbLitReflect.MouseMove += PbLit_MouseMove;
        _pbLitReflect.MouseUp += PbLit_MouseUp;
        _pbLitReflect.Paint += PbLit_Paint;

        FormClosed += (_, _) =>
        {
            _pbClearOut.Image?.Dispose();
            _pbLitReflect.Image?.Dispose();
            _pbResult.Image?.Dispose();
        };
    }

    private void ClearSelection()
    {
        _polyPoints.Clear();
        _polyClosed = false;
        _selectedRect = Rectangle.Empty;
        _pbLitReflect.Invalidate();
    }

    private void GenerateNightWindowSample()
    {
        const int w = 440, h = 310;
        var windowRect = new Rectangle(92, 48, 256, 185);

        void DrawOutdoorCity(Graphics g)
        {
            using var nightSky = new LinearGradientBrush(windowRect, Color.FromArgb(12, 22, 52), Color.FromArgb(34, 54, 98), 90F);
            g.FillRectangle(nightSky, windowRect);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 245, 195)), 285, 66, 26, 26); // Ay
            // Karşı binalar ve ışıklı pencereler
            int[] bx = [100, 145, 200, 260, 305];
            int[] bh = [95, 128, 86, 115, 78];
            for (int i = 0; i < bx.Length; i++)
            {
                int top = windowRect.Bottom - bh[i];
                g.FillRectangle(new SolidBrush(Color.FromArgb(22, 28, 44)), bx[i], top, 38, bh[i]);
                for (int wy = top + 10; wy < windowRect.Bottom - 10; wy += 18)
                    for (int wx = bx[i] + 6; wx < bx[i] + 32; wx += 14)
                        g.FillRectangle(new SolidBrush(Color.FromArgb(252, 224, 120)), wx, wy, 8, 10);
            }
        }

        // 1. Işık kapalıyken: Oda karanlık, camdan dış manzara net
        using (var b1 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b1))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(18, 20, 26)); // Karanlık oda duvarı
            DrawOutdoorCity(g);
            g.DrawRectangle(new Pen(Color.FromArgb(40, 42, 48), 10), windowRect);
            g.FillRectangle(new SolidBrush(Color.FromArgb(28, 26, 24)), 0, 250, w, 60); // Karanlık masa
            _darkRoomClearView = FastBitmap.FromBitmap(b1);
        }

        // 2. Işık açıkken: Oda sıcak aydınlık ama camda iç lamba ve koltuk yansıması!
        using (var b2 = new Bitmap(w, h))
        using (var g = Graphics.FromImage(b2))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var wall = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(228, 214, 192), Color.FromArgb(198, 182, 160), 90F);
            g.FillRectangle(wall, 0, 0, w, h);
            g.FillRectangle(new SolidBrush(Color.FromArgb(148, 102, 68)), 0, 248, w, 62); // Aydınlık ahşap masa
            g.FillEllipse(new SolidBrush(Color.FromArgb(215, 76, 62)), 30, 208, 36, 44);   // Kırmızı vazo

            DrawOutdoorCity(g);
            // Cam üzerindeki yoğun oda yansıması (yarı saydam avize + parlak perde + oda ışığı puslanması)
            g.FillRectangle(new SolidBrush(Color.FromArgb(115, 242, 228, 198)), windowRect);
            g.FillEllipse(new SolidBrush(Color.FromArgb(165, 255, 245, 210)), 188, 72, 64, 48);
            g.FillRectangle(new SolidBrush(Color.FromArgb(120, 232, 195, 152)), 118, 155, 190, 68);
            g.DrawRectangle(new Pen(Color.FromArgb(236, 238, 244), 10), windowRect);
            _litRoomReflection = FastBitmap.FromBitmap(b2);
        }

        ImageHelper.SetPictureBoxImage(_pbClearOut, _darkRoomClearView.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbLitReflect, _litRoomReflection.ToBitmap());

        // Cam poligonunu hazır yerleştir (kullanıcı isterse temizleyip elle tekrar çizebilir)
        _polyPoints.Clear();
        _polyPoints.AddRange([
            new Point(windowRect.Left + 5, windowRect.Top + 5),
            new Point(windowRect.Right - 5, windowRect.Top + 5),
            new Point(windowRect.Right - 5, windowRect.Bottom - 5),
            new Point(windowRect.Left + 5, windowRect.Bottom - 5)
        ]);
        _polyClosed = true;
        _pbLitReflect.Invalidate();
        RemoveReflection();
    }

    private void PbLit_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_litRoomReflection is null || _rbAutoMask.Checked) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbLitReflect, e.Location);
        if (pt is null) return;

        if (_rbPolygon.Checked)
        {
            if (e.Button == MouseButtons.Right && _polyPoints.Count >= 3)
            {
                _polyClosed = true;
                _pbLitReflect.Invalidate();
                RemoveReflection();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                if (_polyClosed) { _polyPoints.Clear(); _polyClosed = false; }
                _polyPoints.Add(pt.Value);
                _pbLitReflect.Invalidate();
            }
        }
        else if (_rbRect.Checked && e.Button == MouseButtons.Left)
        {
            _draggingRect = true;
            _rectStart = pt.Value;
            _selectedRect = new Rectangle(pt.Value, Size.Empty);
            _pbLitReflect.Invalidate();
        }
    }

    private void PbLit_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_draggingRect || !_rbRect.Checked) return;
        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbLitReflect, e.Location);
        if (pt is null) return;
        int x1 = Math.Min(_rectStart.X, pt.Value.X), y1 = Math.Min(_rectStart.Y, pt.Value.Y);
        int x2 = Math.Max(_rectStart.X, pt.Value.X), y2 = Math.Max(_rectStart.Y, pt.Value.Y);
        _selectedRect = new Rectangle(x1, y1, x2 - x1, y2 - y1);
        _pbLitReflect.Invalidate();
    }

    private void PbLit_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_draggingRect) return;
        _draggingRect = false;
        _pbLitReflect.Invalidate();
        if (_selectedRect.Width > 5 && _selectedRect.Height > 5) RemoveReflection();
    }

    private void PbLit_Paint(object? sender, PaintEventArgs e)
    {
        if (_rbAutoMask.Checked) return;
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_rbPolygon.Checked && _polyPoints.Count > 0)
        {
            var pts = new List<PointF>();
            foreach (Point p in _polyPoints)
            {
                PointF? mapped = ImageHelper.ImageToPictureBoxPoint(_pbLitReflect, p);
                if (mapped.HasValue) pts.Add(mapped.Value);
            }
            if (pts.Count >= 2)
            {
                using var pen = new Pen(Color.Cyan, 2F);
                g.DrawLines(pen, pts.ToArray());
                if (_polyClosed) g.DrawLine(pen, pts[^1], pts[0]);
            }
            foreach (PointF pf in pts)
                g.FillEllipse(Brushes.Red, pf.X - 4, pf.Y - 4, 8, 8);
        }
        else if (_rbRect.Checked && _selectedRect.Width > 1 && _selectedRect.Height > 1)
        {
            PointF? tl = ImageHelper.ImageToPictureBoxPoint(_pbLitReflect, _selectedRect.Location);
            PointF? br = ImageHelper.ImageToPictureBoxPoint(_pbLitReflect, new Point(_selectedRect.Right, _selectedRect.Bottom));
            if (tl.HasValue && br.HasValue)
            {
                using var pen = new Pen(Color.Cyan, 2F) { DashStyle = DashStyle.Dash };
                g.DrawRectangle(pen, tl.Value.X, tl.Value.Y, br.Value.X - tl.Value.X, br.Value.Y - tl.Value.Y);
            }
        }
    }

    private void RemoveReflection()
    {
        if (_darkRoomClearView is null || _litRoomReflection is null)
        {
            MessageBox.Show("Lütfen hem ışık kapalı (net dış manzara) hem ışık açık (yansımalı) görüntüyü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _litRoomReflection.Width, h = _litRoomReflection.Height;
        FastBitmap clearOut = MorphologyHelper.ResizeBilinear(_darkRoomClearView, w, h);

        var glassMask = new FastBitmap(w, h);
        if (_rbAutoMask.Checked)
        {
            // Otomatik mod: Işık kapalıyken karanlık olmayan dış ışıklı cam bölgesi + orta fark bölgesi
            // (Karanlık odada duvar ~0-40 iken cam pencerede daha fazla varyans veya orta düzey fark oluşur;
            // farkı çok yüksek olan duvar dışındaki pikselleri ayırır)
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    clearOut.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                    _litRoomReflection.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                    int gClear = (r1 + g1 + b1) / 3;
                    int gLit = (r2 + g2 + b2) / 3;
                    int diff = gLit - gClear;
                    // Oda duvarı tamamen karanlıktan çok parlak duvara geçer (diff çok yüksek);
                    // cam bölgesi ise ışık kapalıyken de dışarıdan ışık alır (gClear >= 24)
                    bool isGlass = gClear >= 24 && diff > 10 && diff < 175;
                    byte v = isGlass ? (byte)255 : (byte)0;
                    glassMask.SetPixel(x, y, v, v, v);
                }
            }
            glassMask = MorphologyHelper.ApplyMorphology(glassMask, MorphOperation.Closing, StructuringElement.Square3x3, 128, 3);
            glassMask = MorphologyHelper.ApplyMorphology(glassMask, MorphOperation.Opening, StructuringElement.Square3x3, 128, 2);
        }
        else if (_rbPolygon.Checked && _polyPoints.Count >= 3)
        {
            bool[,] mask = GeometryHelper.BuildPolygonMask(w, h, _polyPoints);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte v = mask[y, x] ? (byte)255 : (byte)0;
                    glassMask.SetPixel(x, y, v, v, v);
                }
        }
        else if (_rbRect.Checked && _selectedRect.Width > 2 && _selectedRect.Height > 2)
        {
            for (int y = Math.Max(0, _selectedRect.Top); y < Math.Min(h, _selectedRect.Bottom); y++)
                for (int x = Math.Max(0, _selectedRect.Left); x < Math.Min(w, _selectedRect.Right); x++)
                    glassMask.SetPixel(x, y, 255, 255, 255);
        }
        else
        {
            MessageBox.Show("Lütfen 2. resim üzerinde cam alanını seçin veya 'Otomatik Cam Farkı' modunu işaretleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int feather = _tbFeather.Value;
        FastBitmap softMask = feather >= 2 ? FilterHelper.ApplyMean(glassMask, FilterHelper.EnsureOddSize(feather * 2 + 1)) : glassMask;
        double strength = _tbStrength.Value / 100.0;

        var result = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                softMask.GetPixel(x, y, out byte mv, out _, out _);
                double alpha = (mv / 255.0) * strength;

                clearOut.GetPixel(x, y, out byte cr, out byte cg, out byte cb);
                _litRoomReflection.GetPixel(x, y, out byte lr, out byte lg, out byte lb);

                byte rr = (byte)ImageHelper.Clamp((int)Math.Round(cr * alpha + lr * (1.0 - alpha)));
                byte gg = (byte)ImageHelper.Clamp((int)Math.Round(cg * alpha + lg * (1.0 - alpha)));
                byte bb = (byte)ImageHelper.Clamp((int)Math.Round(cb * alpha + lb * (1.0 - alpha)));
                result.SetPixel(x, y, rr, gg, bb);
            }
        }

        _fixedOutput = result;
        ImageHelper.SetPictureBoxImage(_pbResult, result.ToBitmap());
        _lblStatus.Text = $"Yansıma kaldırıldı: Oda içi aydınlık korunurken cam bölgesine %{strength * 100:0} oranında net dış manzara yumuşak geçişle ({feather} px) aktarıldı.";
    }
}
