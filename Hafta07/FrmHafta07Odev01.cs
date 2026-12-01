using System.Diagnostics;
using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 1: 5 Kenar Bulma Algoritması Karşılaştırması
/// (Sobel, Prewitt, Canny, Bulanıklaştırma Farkı, Aşındırma Farkı) + 5 slotlu hızlı resim galerisi.
/// </summary>
public sealed class FrmHafta07Odev01 : Form
{
    private sealed class ImageSlot
    {
        public string Label { get; init; } = "";
        public string? FileName { get; set; }
        public FastBitmap? Source { get; set; }
        public RoundedButton Button { get; set; } = null!;
    }

    private readonly ImageSlot[] _slots =
    [
        new() { Label = "1 · Mimari / Bina" },
        new() { Label = "2 · Portre / Nesne" },
        new() { Label = "3 · Doğa / Manzara" },
        new() { Label = "4 · Geometrik / Çizgi" },
        new() { Label = "5 · Düşük Kontrast" }
    ];

    private int _activeSlotIndex;
    private readonly Dictionary<string, FastBitmap> _lastResults = new();

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSobel = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbPrewitt = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbCanny = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBlurEdge = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbErosionEdge = ModernTheme.CreateImageBox();

    private readonly Label _lblOriginalTitle;
    private readonly Label _lblSobelTitle;
    private readonly Label _lblPrewittTitle;
    private readonly Label _lblCannyTitle;
    private readonly Label _lblBlurEdgeTitle;
    private readonly Label _lblErosionEdgeTitle;

    private readonly NumericUpDown _nudCannySigma;
    private readonly NumericUpDown _nudCannyLow;
    private readonly NumericUpDown _nudCannyHigh;
    private readonly CheckBox _chkGradThreshold;
    private readonly NumericUpDown _nudGradThreshold;
    private readonly NumericUpDown _nudBlurScale;
    private readonly ComboBox _cmbErosionSize;
    private readonly ComboBox _cmbSaveTarget;
    private readonly Label _lblStatus;

    public FrmHafta07Odev01()
    {
        Text = "Hafta 7 - Ödev 1: 5 Kenar Bulma Algoritması Karşılaştırması";
        MinimumSize = new Size(1180, 740);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14),
            BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Kontrol Çubuğu
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnLoad = ModernTheme.CreateButton("Aktif Slota Resim Yükle", ModernButtonVariant.Primary);
        var btnGen5 = ModernTheme.CreateButton("5 Test Sahnesi Üret", ModernButtonVariant.Secondary);
        var btnApply = ModernTheme.CreateButton("Tümünü Uygula", ModernButtonVariant.Accent);

        _nudCannySigma = new NumericUpDown
        {
            Minimum = 0.5M, Maximum = 3.0M, Increment = 0.1M, DecimalPlaces = 1, Value = 1.4M,
            Width = 56, Margin = new Padding(0, 6, 8, 2)
        };
        _nudCannyLow = new NumericUpDown
        {
            Minimum = 5, Maximum = 200, Value = 35, Width = 54, Margin = new Padding(0, 6, 8, 2)
        };
        _nudCannyHigh = new NumericUpDown
        {
            Minimum = 15, Maximum = 255, Value = 95, Width = 54, Margin = new Padding(0, 6, 10, 2)
        };

        _chkGradThreshold = new CheckBox
        {
            Text = "Sobel/Prewitt Eşik:", AutoSize = true, Checked = false,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 4, 2)
        };
        _nudGradThreshold = new NumericUpDown
        {
            Minimum = 10, Maximum = 240, Value = 65, Width = 54, Enabled = false, Margin = new Padding(0, 6, 10, 2)
        };

        _nudBlurScale = new NumericUpDown
        {
            Minimum = 1.0M, Maximum = 6.0M, Increment = 0.5M, DecimalPlaces = 1, Value = 2.5M,
            Width = 56, Margin = new Padding(0, 6, 10, 2)
        };

        _cmbErosionSize = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 68, Margin = new Padding(0, 6, 10, 2)
        };
        _cmbErosionSize.Items.AddRange(["3×3", "5×5", "7×7"]);
        _cmbErosionSize.SelectedIndex = 0;

        _cmbSaveTarget = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(0, 6, 6, 2)
        };
        _cmbSaveTarget.Items.AddRange(["Sobel", "Prewitt", "Canny", "Bulanıklaştırma Farkı", "Aşındırma Farkı"]);
        _cmbSaveTarget.SelectedIndex = 2;

        var btnSave = ModernTheme.CreateButton("Seçiliyi Kaydet", ModernButtonVariant.Secondary);

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnGen5, btnApply,
            ModernTheme.CreateFieldLabel("Canny σ:"), _nudCannySigma,
            ModernTheme.CreateFieldLabel("Alt:"), _nudCannyLow,
            ModernTheme.CreateFieldLabel("Üst:"), _nudCannyHigh,
            _chkGradThreshold, _nudGradThreshold,
            ModernTheme.CreateFieldLabel("Blur Ölçek:"), _nudBlurScale,
            ModernTheme.CreateFieldLabel("Aşındırma:"), _cmbErosionSize,
            _cmbSaveTarget, btnSave
        });

        // 2. 5 Slotlu Hızlı Resim Galerisi Şeridi
        var galleryFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };
        galleryFlow.Controls.Add(ModernTheme.CreateFieldLabel("Resim Galerisi (5 Slot):"));
        for (int i = 0; i < _slots.Length; i++)
        {
            int idx = i;
            var slotBtn = ModernTheme.CreateButton(_slots[i].Label, i == 0 ? ModernButtonVariant.Accent : ModernButtonVariant.Secondary, height: 30);
            slotBtn.Click += (_, _) => SelectSlot(idx);
            _slots[i].Button = slotBtn;
            galleryFlow.Controls.Add(slotBtn);
        }

        // 3. 2×3 Karşılaştırma Izgarası
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Görüntü", _pbOriginal, out _lblOriginalTitle), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Sobel Kenar Bulma", _pbSobel, out _lblSobelTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Prewitt Kenar Bulma", _pbPrewitt, out _lblPrewittTitle), 2, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. Canny (5 Aşamalı NMS + Hysteresis)", _pbCanny, out _lblCannyTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("5. Bulanıklaştırma Farkı |Orijinal - Mean|", _pbBlurEdge, out _lblBlurEdgeTitle), 1, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("6. Aşındırma Farkı |Orijinal - Min(Erosion)|", _pbErosionEdge, out _lblErosionEdgeTitle), 2, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("5 farklı tarzda resim yükleyebilir veya '5 Test Sahnesi Üret' ile algoritmaları anında karşılaştırabilirsiniz.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 7 · Ödev 1 — 5 Kenar Bulma Algoritması Karşılaştırması"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(galleryFlow), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        // Event bağlantıları (tüm alanlar başlatıldıktan sonra)
        _chkGradThreshold.CheckedChanged += (_, _) => _nudGradThreshold.Enabled = _chkGradThreshold.Checked;
        btnLoad.Click += (_, _) => LoadIntoActiveSlot();
        btnGen5.Click += (_, _) => GenerateFiveSampleScenes();
        btnApply.Click += (_, _) => RunAllAlgorithms();
        btnSave.Click += (_, _) => SaveSelectedResult();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbSobel.Image?.Dispose();
            _pbPrewitt.Image?.Dispose();
            _pbCanny.Image?.Dispose();
            _pbBlurEdge.Image?.Dispose();
            _pbErosionEdge.Image?.Dispose();
        };
    }

    private void SelectSlot(int index)
    {
        _activeSlotIndex = index;
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].Button.Variant = i == _activeSlotIndex ? ModernButtonVariant.Accent : ModernButtonVariant.Secondary;
            _slots[i].Button.Invalidate();
        }

        ImageSlot slot = _slots[_activeSlotIndex];
        if (slot.Source is null)
        {
            ImageHelper.SetPictureBoxImage(_pbOriginal, null);
            ImageHelper.SetPictureBoxImage(_pbSobel, null);
            ImageHelper.SetPictureBoxImage(_pbPrewitt, null);
            ImageHelper.SetPictureBoxImage(_pbCanny, null);
            ImageHelper.SetPictureBoxImage(_pbBlurEdge, null);
            ImageHelper.SetPictureBoxImage(_pbErosionEdge, null);
            _lastResults.Clear();
            _lblOriginalTitle.Text = $"1. Orijinal — {slot.Label} (Boş)";
            _lblStatus.Text = $"'{slot.Label}' slotu boş. Bu slota bir resim yükleyebilir veya örnek sahne üretebilirsiniz.";
            return;
        }

        ImageHelper.SetPictureBoxImage(_pbOriginal, slot.Source.ToBitmap());
        _lblOriginalTitle.Text = $"1. Orijinal — {slot.FileName ?? slot.Label} ({slot.Source.Width}×{slot.Source.Height})";
        RunAllAlgorithms();
    }

    private void LoadIntoActiveSlot()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;

        _slots[_activeSlotIndex].Source = FastBitmap.FromBitmap(bmp);
        _slots[_activeSlotIndex].FileName = $"Yüklü Resim #{_activeSlotIndex + 1}";
        SelectSlot(_activeSlotIndex);
    }

    private void GenerateFiveSampleScenes()
    {
        _slots[0].Source = FastBitmap.FromBitmap(CreateSampleScene(0));
        _slots[0].FileName = "Örnek Mimari Cephe";
        _slots[1].Source = FastBitmap.FromBitmap(CreateSampleScene(1));
        _slots[1].FileName = "Örnek Portre / Şekil";
        _slots[2].Source = FastBitmap.FromBitmap(CreateSampleScene(2));
        _slots[2].FileName = "Örnek Manzara & Dağ";
        _slots[3].Source = FastBitmap.FromBitmap(CreateSampleScene(3));
        _slots[3].FileName = "Örnek Geometrik Kafes";
        _slots[4].Source = FastBitmap.FromBitmap(CreateSampleScene(4));
        _slots[4].FileName = "Örnek Düşük Kontrast";

        SelectSlot(_activeSlotIndex);
    }

    private void RunAllAlgorithms()
    {
        FastBitmap? src = _slots[_activeSlotIndex].Source;
        if (src is null)
        {
            MessageBox.Show("Lütfen önce aktif slota bir resim yükleyin veya test sahneleri üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int gradThreshold = _chkGradThreshold.Checked ? (int)_nudGradThreshold.Value : 0;
            double sigma = (double)_nudCannySigma.Value;
            int lowT = (int)_nudCannyLow.Value;
            int highT = (int)_nudCannyHigh.Value;
            double blurScale = (double)_nudBlurScale.Value;
            int erosionSize = _cmbErosionSize.SelectedIndex switch { 1 => 5, 2 => 7, _ => 3 };

            var sw = Stopwatch.StartNew();
            SobelResult sobel = FilterHelper.ApplySobel(src, useSqrt: true, threshold: gradThreshold);
            long tSobel = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap prewitt = FilterHelper.ApplyPrewitt(src, useSqrt: true, threshold: gradThreshold);
            long tPrewitt = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap canny = FilterHelper.ApplyCanny(src, sigma, lowT, highT);
            long tCanny = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap blurEdge = FilterHelper.ApplyBlurEdge(src, 3, blurScale);
            long tBlur = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap erosionEdge = FilterHelper.ApplyErosionEdge(src, erosionSize, 2.0);
            long tErosion = sw.ElapsedMilliseconds;

            _lastResults["Sobel"] = sobel.GxyImage;
            _lastResults["Prewitt"] = prewitt;
            _lastResults["Canny"] = canny;
            _lastResults["Bulanıklaştırma Farkı"] = blurEdge;
            _lastResults["Aşındırma Farkı"] = erosionEdge;

            ImageHelper.SetPictureBoxImage(_pbSobel, sobel.GxyImage.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbPrewitt, prewitt.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbCanny, canny.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbBlurEdge, blurEdge.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbErosionEdge, erosionEdge.ToBitmap());

            _lblSobelTitle.Text = $"2. Sobel ({tSobel} ms)";
            _lblPrewittTitle.Text = $"3. Prewitt ({tPrewitt} ms)";
            _lblCannyTitle.Text = $"4. Canny σ={sigma:0.0} [{lowT}-{highT}] ({tCanny} ms)";
            _lblBlurEdgeTitle.Text = $"5. Bulanıklaştırma Farkı ×{blurScale:0.0} ({tBlur} ms)";
            _lblErosionEdgeTitle.Text = $"6. Aşındırma Farkı {erosionSize}×{erosionSize} ({tErosion} ms)";

            _lblStatus.Text = $"Slot {_activeSlotIndex + 1} ({_slots[_activeSlotIndex].FileName}) için 5 kenar bulma algoritması toplam {tSobel + tPrewitt + tCanny + tBlur + tErosion} ms içinde çalıştırıldı.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void SaveSelectedResult()
    {
        string key = _cmbSaveTarget.SelectedItem?.ToString() ?? "Canny";
        if (!_lastResults.TryGetValue(key, out FastBitmap? fb))
        {
            MessageBox.Show("Kaydedilecek kenar sonucu henüz üretilmedi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using Bitmap bmp = fb.ToBitmap();
        ImageHelper.SaveImageDialog(bmp, $"hafta7_odev1_{key.ToLowerInvariant().Replace(' ', '_')}.png");
    }

    private static Bitmap CreateSampleScene(int kind)
    {
        const int w = 380, h = 270;
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        switch (kind)
        {
            case 0: // Mimari cephe
                using (var sky = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(185, 215, 245), Color.FromArgb(240, 246, 252), 90F))
                    g.FillRectangle(sky, 0, 0, w, h);
                g.FillRectangle(new SolidBrush(Color.FromArgb(190, 198, 208)), 65, 50, 250, 220);
                g.DrawRectangle(new Pen(Color.FromArgb(60, 70, 85), 2), 65, 50, 250, 220);
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 5; c++)
                        g.FillRectangle(new SolidBrush(Color.FromArgb(45, 75, 115)), 82 + c * 44, 68 + r * 44, 28, 30);
                g.FillPolygon(new SolidBrush(Color.FromArgb(120, 62, 52)), new[] { new Point(50, 50), new Point(190, 12), new Point(330, 50) });
                break;

            case 1: // Portre / stilize nesne
                g.Clear(Color.FromArgb(228, 232, 238));
                g.FillEllipse(new SolidBrush(Color.FromArgb(236, 198, 168)), 120, 42, 140, 175);
                g.FillPie(new SolidBrush(Color.FromArgb(55, 40, 32)), 114, 34, 152, 110, 180, 180);
                g.FillEllipse(Brushes.White, 150, 108, 28, 16);
                g.FillEllipse(Brushes.White, 202, 108, 28, 16);
                g.FillEllipse(new SolidBrush(Color.FromArgb(35, 35, 40)), 160, 111, 10, 10);
                g.FillEllipse(new SolidBrush(Color.FromArgb(35, 35, 40)), 212, 111, 10, 10);
                g.DrawArc(new Pen(Color.FromArgb(150, 72, 65), 3), 165, 154, 50, 26, 15, 150);
                g.FillRectangle(new SolidBrush(Color.FromArgb(48, 88, 140)), 100, 212, 180, 58);
                break;

            case 2: // Manzara & dağlar
                using (var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 170), Color.FromArgb(90, 150, 215), Color.FromArgb(220, 236, 250), 90F))
                    g.FillRectangle(sky, 0, 0, w, 170);
                g.FillEllipse(new SolidBrush(Color.FromArgb(255, 244, 190)), 295, 24, 48, 48);
                g.FillPolygon(new SolidBrush(Color.FromArgb(95, 115, 130)), new[] { new Point(0, 180), new Point(110, 72), new Point(225, 180) });
                g.FillPolygon(new SolidBrush(Color.FromArgb(72, 92, 108)), new[] { new Point(145, 185), new Point(265, 58), new Point(380, 185) });
                g.FillRectangle(new SolidBrush(Color.FromArgb(62, 122, 82)), 0, 175, w, 95);
                g.DrawLine(new Pen(Color.FromArgb(230, 235, 240), 3), 0, 175, w, 175);
                break;

            case 3: // Geometrik kafes
                g.Clear(Color.FromArgb(22, 26, 34));
                using (var pen = new Pen(Color.FromArgb(235, 240, 248), 4))
                {
                    g.DrawRectangle(pen, 40, 35, 300, 200);
                    g.DrawLine(pen, 40, 35, 340, 235);
                    g.DrawLine(pen, 340, 35, 40, 235);
                    g.DrawEllipse(pen, 115, 60, 150, 150);
                    g.DrawLine(pen, 190, 35, 190, 235);
                    g.DrawLine(pen, 40, 135, 340, 135);
                }
                break;

            default: // Düşük kontrastlı yumuşak sahne
                g.Clear(Color.FromArgb(128, 132, 138));
                g.FillEllipse(new SolidBrush(Color.FromArgb(152, 156, 162)), 45, 45, 130, 130);
                g.FillRectangle(new SolidBrush(Color.FromArgb(105, 110, 118)), 195, 65, 135, 145);
                g.FillPolygon(new SolidBrush(Color.FromArgb(146, 148, 155)), new[] { new Point(80, 235), new Point(195, 145), new Point(255, 235) });
                break;
        }

        return bmp;
    }
}
