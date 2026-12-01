using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev10 : Form
{
    private const int SpectrumSize = 256;
    private const int ToneBarWidth = 34;
    private const int CustomRows = 6;
    private const int CustomCols = 8;
    private const int CustomTotal = CustomRows * CustomCols; // 48 özel renk kutusu

    private double _hue = 210.0;       // 0..360
    private double _saturation = 0.85; // 0..1
    private double _lightness = 0.50;  // 0..1 (1=beyaz, 0.5=saf, 0=siyah)
    private bool _isDraggingSpectrum;
    private bool _isDraggingTone;
    private bool _syncingRgb;

    private readonly Color[] _customColors = new Color[CustomTotal];
    private readonly Panel[] _customBoxes = new Panel[CustomTotal];
    private int _selectedSlotIndex;

    private readonly PictureBox _pbSpectrum;
    private readonly PictureBox _pbToneBar;
    private readonly Panel _pnlArrowIndicator;
    private readonly Panel _pnlPreview;
    private readonly NumericUpDown _nudR;
    private readonly NumericUpDown _nudG;
    private readonly NumericUpDown _nudB;
    private readonly TextBox _txtHex;
    private readonly Label _lblHsl;
    private readonly Label _lblInfo;

    public FrmHafta02Odev10()
    {
        Text = "Hafta 2 — Ödev 10: Kişiye Özel Renk Paleti / 16 Milyon Renk Seçici";
        Size = new Size(1060, 680);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        for (int i = 0; i < CustomTotal; i++) _customColors[i] = Color.White;

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(20, 16, 20, 14),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var contentGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        contentGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
        contentGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));

        // --- SOL PANEL: ÖZEL RENKLER (6 x 8 = 48 kutu) ---
        var leftCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 10, 8),
            BorderRadius = 12
        };

        var leftStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        leftStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        leftStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblCustomTitle = new Label
        {
            Text = "Özel renkler: (48 Yuva — Seçili yuva kesikli çerçeveyle gösterilir)",
            Font = ModernTheme.FontCardTitle,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            Padding = new Padding(2, 0, 0, 12)
        };

        var customGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = CustomCols,
            RowCount = CustomRows,
            BackColor = Color.Transparent
        };
        for (int c = 0; c < CustomCols; c++) customGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / CustomCols));
        for (int r = 0; r < CustomRows; r++) customGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / CustomRows));

        for (int i = 0; i < CustomTotal; i++)
        {
            int slotIndex = i;
            var box = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                Cursor = Cursors.Hand,
                BackColor = Color.White
            };
            box.Paint += (_, e) => DrawCustomColorSlot(e.Graphics, box, slotIndex);
            box.Click += (_, _) => OnCustomSlotClicked(slotIndex);

            _customBoxes[i] = box;
            customGrid.Controls.Add(box, i % CustomCols, i / CustomCols);
        }

        var leftButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 12, 0, 0), BackColor = Color.Transparent };
        var btnResetPalette = ModernTheme.CreateButton("Özel Renkleri Sıfırla", ModernButtonVariant.Secondary, width: 155);
        btnResetPalette.Click += (_, _) => ResetCustomPalette();
        var btnSavePalette = ModernTheme.CreateButton("Paleti PNG Kaydet", ModernButtonVariant.Secondary, width: 145);
        btnSavePalette.Click += (_, _) => SaveCustomPaletteAsImage();
        leftButtons.Controls.Add(btnResetPalette);
        leftButtons.Controls.Add(btnSavePalette);

        leftStack.Controls.Add(lblCustomTitle, 0, 0);
        leftStack.Controls.Add(customGrid, 0, 1);
        leftStack.Controls.Add(leftButtons, 0, 2);
        leftCard.Controls.Add(leftStack);

        // --- SAĞ PANEL: ANA SPEKTRUM + DİKEY TON SKALASI + RGB KONTROLLERİ ---
        var rightCard = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            Margin = new Padding(6, 0, 0, 8),
            BorderRadius = 12
        };

        var rightStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblPickerTitle = new Label
        {
            Text = "16.7 Milyon Renk Seçici (HSL Spektrum + Dikey Parlaklık Skalası)",
            Font = ModernTheme.FontCardTitle,
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            Padding = new Padding(2, 0, 0, 12)
        };

        // Spektrum + Dikey Ton Barı + Ok Göstergesi
        var pickerRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 14)
        };

        _pbSpectrum = new PictureBox
        {
            Size = new Size(SpectrumSize, SpectrumSize),
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Cross,
            Margin = new Padding(2, 0, 14, 0)
        };
        _pbSpectrum.MouseDown += PbSpectrum_MouseDown;
        _pbSpectrum.MouseMove += PbSpectrum_MouseMove;
        _pbSpectrum.MouseUp += (_, _) => _isDraggingSpectrum = false;
        _pbSpectrum.Paint += PbSpectrum_Paint;

        _pbToneBar = new PictureBox
        {
            Size = new Size(ToneBarWidth, SpectrumSize),
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.SizeNS,
            Margin = new Padding(0, 0, 2, 0)
        };
        _pbToneBar.MouseDown += PbToneBar_MouseDown;
        _pbToneBar.MouseMove += PbToneBar_MouseMove;
        _pbToneBar.MouseUp += (_, _) => _isDraggingTone = false;

        _pnlArrowIndicator = new Panel
        {
            Size = new Size(18, SpectrumSize),
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        _pnlArrowIndicator.Paint += PnlArrowIndicator_Paint;

        pickerRow.Controls.Add(_pbSpectrum);
        pickerRow.Controls.Add(_pbToneBar);
        pickerRow.Controls.Add(_pnlArrowIndicator);

        // Alt RGB + Önizleme + "Özel Renklere Ekle" alanı
        var detailGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        detailGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
        detailGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
        detailGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detailGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Büyük Renk Önizleme (Renk | Düz)
        var previewStack = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        _pnlPreview = new Panel
        {
            Size = new Size(145, 76),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Margin = new Padding(2, 4, 12, 4)
        };
        var lblPreviewCaption = new Label { Text = "Renk | Düz", Font = ModernTheme.FontMuted, ForeColor = ModernTheme.TextSecondary, AutoSize = true, Padding = new Padding(32, 0, 0, 6) };
        _txtHex = new TextBox { ReadOnly = true, Width = 145, Font = ModernTheme.FontMono, TextAlign = HorizontalAlignment.Center, BackColor = ModernTheme.Background };

        previewStack.Controls.Add(_pnlPreview, 0, 0);
        previewStack.Controls.Add(lblPreviewCaption, 0, 1);
        previewStack.Controls.Add(_txtHex, 0, 2);

        // R, G, B NumericUpDown
        var rgbGrid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 4, BackColor = Color.Transparent };
        rgbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        rgbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _nudR = CreateChannelNud();
        _nudG = CreateChannelNud();
        _nudB = CreateChannelNud();
        _nudR.ValueChanged += (_, _) => OnRgbNumericChanged();
        _nudG.ValueChanged += (_, _) => OnRgbNumericChanged();
        _nudB.ValueChanged += (_, _) => OnRgbNumericChanged();

        _lblHsl = new Label { Text = "H:210° S:85% L:50%", Font = ModernTheme.FontMono, ForeColor = ModernTheme.TextSecondary, AutoSize = true, Padding = new Padding(2, 6, 0, 0) };

        rgbGrid.Controls.Add(ModernTheme.CreateFieldLabel("Kırmızı (R):"), 0, 0);
        rgbGrid.Controls.Add(_nudR, 1, 0);
        rgbGrid.Controls.Add(ModernTheme.CreateFieldLabel("Yeşil (G):"), 0, 1);
        rgbGrid.Controls.Add(_nudG, 1, 1);
        rgbGrid.Controls.Add(ModernTheme.CreateFieldLabel("Mavi (B):"), 0, 2);
        rgbGrid.Controls.Add(_nudB, 1, 2);
        rgbGrid.SetColumnSpan(_lblHsl, 2);
        rgbGrid.Controls.Add(_lblHsl, 0, 3);

        var btnAddCustom = ModernTheme.CreateButton("Özel Renklere Ekle", ModernButtonVariant.Primary, width: 220, height: 36);
        btnAddCustom.Margin = new Padding(2, 14, 0, 0);
        btnAddCustom.Click += (_, _) => AddCurrentColorToCustomSlot();

        detailGrid.Controls.Add(previewStack, 0, 0);
        detailGrid.Controls.Add(rgbGrid, 1, 0);
        detailGrid.SetColumnSpan(btnAddCustom, 2);
        detailGrid.Controls.Add(btnAddCustom, 0, 1);

        rightStack.Controls.Add(lblPickerTitle, 0, 0);
        rightStack.Controls.Add(pickerRow, 0, 1);
        rightStack.Controls.Add(detailGrid, 0, 2);
        rightCard.Controls.Add(rightStack);

        contentGrid.Controls.Add(leftCard, 0, 0);
        contentGrid.Controls.Add(rightCard, 1, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Spektrumda renk tonunu, sağdaki dikey skalada açıklık/koyuluk tonunu seçip 'Özel Renklere Ekle' ile sol palete kaydedin.");

        mainLayout.Controls.Add(contentGrid, 0, 0);
        mainLayout.Controls.Add(_lblInfo, 0, 1);

        Controls.Add(mainLayout);

        Load += (_, _) =>
        {
            RenderSpectrumBitmap();
            UpdateAllFromHsl();
        };
        FormClosed += (_, _) =>
        {
            ImageHelper.SetPictureBoxImage(_pbSpectrum, null);
            ImageHelper.SetPictureBoxImage(_pbToneBar, null);
        };
    }

    private static NumericUpDown CreateChannelNud() => new()
    {
        Minimum = 0,
        Maximum = 255,
        Width = 84,
        Font = ModernTheme.FontMono,
        Margin = new Padding(4, 4, 4, 4)
    };

    private void RenderSpectrumBitmap()
    {
        var fb = new FastBitmap(SpectrumSize, SpectrumSize);
        for (int y = 0; y < SpectrumSize; y++)
        {
            double sat = 1.0 - (y / (double)(SpectrumSize - 1));
            for (int x = 0; x < SpectrumSize; x++)
            {
                double hue = (x / (double)(SpectrumSize - 1)) * 360.0;
                HslToRgb(hue, sat, 0.5, out byte r, out byte g, out byte b);
                fb.SetPixel(x, y, r, g, b);
            }
        }
        ImageHelper.SetPictureBoxImage(_pbSpectrum, fb.ToBitmap());
    }

    private void RenderToneBarBitmap()
    {
        var fb = new FastBitmap(ToneBarWidth, SpectrumSize);
        for (int y = 0; y < SpectrumSize; y++)
        {
            // Üst = Beyaz (L=1.0), Orta = Saf renk (L=0.5), Alt = Siyah (L=0.0)
            double lightness = 1.0 - (y / (double)(SpectrumSize - 1));
            HslToRgb(_hue, _saturation, lightness, out byte r, out byte g, out byte b);
            for (int x = 0; x < ToneBarWidth; x++)
            {
                fb.SetPixel(x, y, r, g, b);
            }
        }
        ImageHelper.SetPictureBoxImage(_pbToneBar, fb.ToBitmap());
    }

    private void UpdateAllFromHsl()
    {
        RenderToneBarBitmap();
        HslToRgb(_hue, _saturation, _lightness, out byte r, out byte g, out byte b);

        _syncingRgb = true;
        try
        {
            _nudR.Value = r;
            _nudG.Value = g;
            _nudB.Value = b;
        }
        finally
        {
            _syncingRgb = false;
        }

        Color c = Color.FromArgb(r, g, b);
        _pnlPreview.BackColor = c;
        _txtHex.Text = $"#{r:X2}{g:X2}{b:X2}";
        _lblHsl.Text = $"H:{_hue:0}°  S:{_saturation * 100:0}%  L:{_lightness * 100:0}%";

        _pbSpectrum.Invalidate();
        _pnlArrowIndicator.Invalidate();
    }

    private void OnRgbNumericChanged()
    {
        if (_syncingRgb) return;
        byte r = (byte)_nudR.Value;
        byte g = (byte)_nudG.Value;
        byte b = (byte)_nudB.Value;

        RgbToHsl(r, g, b, out _hue, out _saturation, out _lightness);
        RenderToneBarBitmap();

        _pnlPreview.BackColor = Color.FromArgb(r, g, b);
        _txtHex.Text = $"#{r:X2}{g:X2}{b:X2}";
        _lblHsl.Text = $"H:{_hue:0}°  S:{_saturation * 100:0}%  L:{_lightness * 100:0}%";

        _pbSpectrum.Invalidate();
        _pnlArrowIndicator.Invalidate();
    }

    private void PbSpectrum_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _isDraggingSpectrum = true;
        UpdateSpectrumFromPoint(e.Location);
    }

    private void PbSpectrum_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDraggingSpectrum) return;
        UpdateSpectrumFromPoint(e.Location);
    }

    private void UpdateSpectrumFromPoint(Point pt)
    {
        int x = Math.Clamp(pt.X, 0, SpectrumSize - 1);
        int y = Math.Clamp(pt.Y, 0, SpectrumSize - 1);
        _hue = (x / (double)(SpectrumSize - 1)) * 360.0;
        _saturation = 1.0 - (y / (double)(SpectrumSize - 1));
        UpdateAllFromHsl();
    }

    private void PbSpectrum_Paint(object? sender, PaintEventArgs e)
    {
        int cx = (int)Math.Round((_hue / 360.0) * (SpectrumSize - 1));
        int cy = (int)Math.Round((1.0 - _saturation) * (SpectrumSize - 1));

        Graphics g = e.Graphics;
        using var outerPen = new Pen(Color.Black, 3F);
        using var innerPen = new Pen(Color.White, 1.5F);

        g.DrawLine(outerPen, cx - 8, cy, cx - 2, cy);
        g.DrawLine(outerPen, cx + 2, cy, cx + 8, cy);
        g.DrawLine(outerPen, cx, cy - 8, cx, cy - 2);
        g.DrawLine(outerPen, cx, cy + 2, cx, cy + 8);

        g.DrawLine(innerPen, cx - 8, cy, cx - 2, cy);
        g.DrawLine(innerPen, cx + 2, cy, cx + 8, cy);
        g.DrawLine(innerPen, cx, cy - 8, cx, cy - 2);
        g.DrawLine(innerPen, cx, cy + 2, cx, cy + 8);
    }

    private void PbToneBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _isDraggingTone = true;
        UpdateToneFromY(e.Y);
    }

    private void PbToneBar_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_isDraggingTone) return;
        UpdateToneFromY(e.Y);
    }

    private void UpdateToneFromY(int y)
    {
        int cy = Math.Clamp(y, 0, SpectrumSize - 1);
        _lightness = 1.0 - (cy / (double)(SpectrumSize - 1));
        UpdateAllFromHsl();
    }

    private void PnlArrowIndicator_Paint(object? sender, PaintEventArgs e)
    {
        int cy = (int)Math.Round((1.0 - _lightness) * (SpectrumSize - 1));
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Point[] arrow =
        [
            new(1, cy),
            new(13, cy - 6),
            new(13, cy + 6)
        ];
        using var brush = new SolidBrush(ModernTheme.TextPrimary);
        g.FillPolygon(brush, arrow);
    }

    private void DrawCustomColorSlot(Graphics g, Panel box, int slotIndex)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var inner = new Rectangle(3, 3, box.Width - 7, box.Height - 7);
        using (var fill = new SolidBrush(_customColors[slotIndex]))
        {
            g.FillRectangle(fill, inner);
        }
        using (var border = new Pen(ModernTheme.BorderHover, 1F))
        {
            g.DrawRectangle(border, inner);
        }

        if (slotIndex == _selectedSlotIndex)
        {
            using var dashPen = new Pen(ModernTheme.TextPrimary, 1.5F) { DashStyle = DashStyle.Dash };
            g.DrawRectangle(dashPen, 1, 1, box.Width - 3, box.Height - 3);
        }
    }

    private void OnCustomSlotClicked(int slotIndex)
    {
        int prev = _selectedSlotIndex;
        _selectedSlotIndex = slotIndex;
        _customBoxes[prev].Invalidate();
        _customBoxes[_selectedSlotIndex].Invalidate();

        Color c = _customColors[slotIndex];
        _syncingRgb = true;
        _nudR.Value = c.R;
        _nudG.Value = c.G;
        _nudB.Value = c.B;
        _syncingRgb = false;
        OnRgbNumericChanged();

        _lblInfo.Text = $"Özel renk yuvası #{slotIndex + 1} seçildi ({_txtHex.Text}).";
    }

    private void AddCurrentColorToCustomSlot()
    {
        Color current = _pnlPreview.BackColor;
        _customColors[_selectedSlotIndex] = current;
        _customBoxes[_selectedSlotIndex].Invalidate();

        int savedSlot = _selectedSlotIndex + 1;
        int prev = _selectedSlotIndex;
        _selectedSlotIndex = (_selectedSlotIndex + 1) % CustomTotal;
        _customBoxes[prev].Invalidate();
        _customBoxes[_selectedSlotIndex].Invalidate();

        _lblInfo.Text = $"Renk ({_txtHex.Text}) #{savedSlot} numaralı özel renk yuvasına kaydedildi → sıradaki yuva #{_selectedSlotIndex + 1}.";
    }

    private void ResetCustomPalette()
    {
        for (int i = 0; i < CustomTotal; i++)
        {
            _customColors[i] = Color.White;
            _customBoxes[i].Invalidate();
        }
        _selectedSlotIndex = 0;
        _customBoxes[0].Invalidate();
    }

    private void SaveCustomPaletteAsImage()
    {
        const int cellW = 64, cellH = 48, pad = 8;
        int bmpW = CustomCols * (cellW + pad) + pad;
        int bmpH = CustomRows * (cellH + pad) + pad;
        using var bmp = new Bitmap(bmpW, bmpH);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            for (int i = 0; i < CustomTotal; i++)
            {
                int col = i % CustomCols;
                int row = i / CustomCols;
                int x = pad + col * (cellW + pad);
                int y = pad + row * (cellH + pad);
                using var b = new SolidBrush(_customColors[i]);
                g.FillRectangle(b, x, y, cellW, cellH);
                g.DrawRectangle(Pens.Gray, x, y, cellW, cellH);
            }
        }
        ImageHelper.SaveImageDialog(bmp, "hafta02_odev10_ozel_renk_paleti.png", this);
    }

    private static void HslToRgb(double h, double s, double l, out byte r, out byte g, out byte b)
    {
        h = ((h % 360.0) + 360.0) % 360.0;
        double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = l - c / 2.0;

        double r1, g1, b1;
        if (h < 60) (r1, g1, b1) = (c, x, 0);
        else if (h < 120) (r1, g1, b1) = (x, c, 0);
        else if (h < 180) (r1, g1, b1) = (0, c, x);
        else if (h < 240) (r1, g1, b1) = (0, x, c);
        else if (h < 300) (r1, g1, b1) = (x, 0, c);
        else (r1, g1, b1) = (c, 0, x);

        r = (byte)ImageHelper.Clamp((int)Math.Round((r1 + m) * 255.0));
        g = (byte)ImageHelper.Clamp((int)Math.Round((g1 + m) * 255.0));
        b = (byte)ImageHelper.Clamp((int)Math.Round((b1 + m) * 255.0));
    }

    private static void RgbToHsl(byte rByte, byte gByte, byte bByte, out double h, out double s, out double l)
    {
        double r = rByte / 255.0;
        double g = gByte / 255.0;
        double b = bByte / 255.0;

        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        l = (max + min) / 2.0;

        if (delta < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        s = l > 0.5 ? delta / (2.0 - max - min) : delta / (max + min);

        if (Math.Abs(max - r) < 1e-6) h = 60.0 * (((g - b) / delta) % 6.0);
        else if (Math.Abs(max - g) < 1e-6) h = 60.0 * (((b - r) / delta) + 2.0);
        else h = 60.0 * (((r - g) / delta) + 4.0);

        if (h < 0) h += 360.0;
    }
}
