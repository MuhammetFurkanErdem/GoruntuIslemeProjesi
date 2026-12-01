using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta08;

/// <summary>
/// Hafta 8 — Ödev 4 (a, b): Madeni Para Sayımı (25 kr, 50 kr, 1 TL) + Toplam Tutar
/// ve İç Kenar Deseni Yoğunluğuna Göre Yazı/Tura Tespiti (W8 Slayt 39).
/// </summary>
public sealed class FrmHafta08Odev04 : Form
{
    private FastBitmap? _source;
    private Bitmap? _annotatedOutput;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbAnalyzed = ModernTheme.CreateImageBox();

    private readonly CheckBox _chkOtsu;
    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThreshold;
    private readonly NumericUpDown _nudCloseIter;
    private readonly TrackBar _tbEdgeDensitySplit;
    private readonly Label _lblEdgeDensitySplit;
    private readonly CheckBox _chkAutoYaziTura;

    // W8 Slayt 39 sağ panel: 100 (1 TL), 50 (50 kr), 25 (25 kr) + Toplam TL + Yazı/Tura
    private readonly TextBox _txtCount100;
    private readonly TextBox _txtCount50;
    private readonly TextBox _txtCount25;
    private readonly TextBox _txtTotalTl;
    private readonly TextBox _txtYaziCount;
    private readonly TextBox _txtTuraCount;
    private readonly DataGridView _dgvCoins;
    private readonly Label _lblStatus;

    public FrmHafta08Odev04()
    {
        Text = "Hafta 8 - Ödev 4: Madeni Para Sayımı (25 kr, 50 kr, 1 TL) & Yazı/Tura";
        MinimumSize = new Size(1200, 740);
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
        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Para Fotoğrafı Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Madeni Para Sahnesi Üret (25kr, 50kr, 1TL)", ModernButtonVariant.Secondary);
        var btnAnalyze = ModernTheme.CreateButton("Paraları Say & Yazı/Tura Bul", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);

        _chkOtsu = new CheckBox
        {
            Text = "Otsu Eşik", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 6, 2)
        };
        _tbThreshold = new TrackBar
        {
            Minimum = 30, Maximum = 245, Value = 190, TickFrequency = 20, Width = 110, Enabled = false,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblThreshold = new Label
        {
            Text = "190", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2)
        };
        _nudCloseIter = new NumericUpDown
        {
            Minimum = 0, Maximum = 6, Value = 2, Width = 46, Margin = new Padding(0, 6, 8, 2)
        };
        _chkAutoYaziTura = new CheckBox
        {
            Text = "Oto Yazı/Tura Eşiği", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 6, 2)
        };
        _tbEdgeDensitySplit = new TrackBar
        {
            Minimum = 5, Maximum = 60, Value = 22, TickFrequency = 5, Width = 115, Enabled = false,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblEdgeDensitySplit = new Label
        {
            Text = "Kenar %: Oto", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 6, 2)
        };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample, btnAnalyze, btnSave,
            _chkOtsu, _tbThreshold, _lblThreshold,
            ModernTheme.CreateFieldLabel("Kapama:"), _nudCloseIter,
            _chkAutoYaziTura, _tbEdgeDensitySplit, _lblEdgeDensitySplit
        });

        // 2. Orta Alan: Sol 2 Görüntü + Sağ Slayt 39 Sayım Paneli (295px)
        var mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        mainGrid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Kağıt & Madeni Paralar", _pbOriginal), 0, 0);
        mainGrid.Controls.Add(ModernTheme.CreateImageCard("2. x1, x2, y1, y2 Çap Ölçümü & Yazı/Tura Analizi (Slayt 39)", _pbAnalyzed), 1, 0);

        // Sağ Panel (Slayt 39 Düzeni)
        var rightStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var countCard = new ModernCard { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(12), Margin = new Padding(4), BorderRadius = 10 };
        var countTable = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 6, BackColor = Color.Transparent };
        countTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
        countTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));

        _txtCount100 = CreateCountBox();
        _txtCount50 = CreateCountBox();
        _txtCount25 = CreateCountBox();
        _txtTotalTl = CreateCountBox(isHighlight: true);
        _txtYaziCount = CreateCountBox();
        _txtTuraCount = CreateCountBox();

        AddCounterRow(countTable, 0, "100 (1 TL) Adet:", _txtCount100);
        AddCounterRow(countTable, 1, "50 (50 kr) Adet:", _txtCount50);
        AddCounterRow(countTable, 2, "25 (25 kr) Adet:", _txtCount25);
        AddCounterRow(countTable, 3, "TOPLAM TUTAR:", _txtTotalTl);
        AddCounterRow(countTable, 4, "Yazı Adedi:", _txtYaziCount);
        AddCounterRow(countTable, 5, "Tura Adedi:", _txtTuraCount);
        countCard.Controls.Add(countTable);

        _dgvCoins = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvCoins);
        _dgvCoins.RowTemplate.Height = 28;
        _dgvCoins.ColumnHeadersHeight = 32;
        _dgvCoins.Columns.Add("No", "#");
        _dgvCoins.Columns.Add("Deger", "Değer");
        _dgvCoins.Columns.Add("Cap", "Çap");
        _dgvCoins.Columns.Add("Kenar", "Kenar %");
        _dgvCoins.Columns.Add("Yuz", "Yüz");

        var tableCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(4), BorderRadius = 10 };
        tableCard.Controls.Add(_dgvCoins);

        rightStack.Controls.Add(countCard, 0, 0);
        rightStack.Controls.Add(tableCard, 0, 1);
        mainGrid.Controls.Add(rightStack, 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Beyaz kağıt üzerindeki 25 kr, 50 kr ve 1 TL fotoğrafı yükleyin ya da 'Örnek Madeni Para Sahnesi Üret' ile Slayt 39 analizini deneyin.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 8 · Ödev 4 — Madeni Para Sayımı ve Yazı/Tura Tespiti"), 0, 0);
        root.Controls.Add(mainGrid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Olay bağlantıları
        _chkOtsu.CheckedChanged += (_, _) => _tbThreshold.Enabled = !_chkOtsu.Checked;
        _tbThreshold.Scroll += (_, _) => _lblThreshold.Text = _tbThreshold.Value.ToString();
        _chkAutoYaziTura.CheckedChanged += (_, _) =>
        {
            _tbEdgeDensitySplit.Enabled = !_chkAutoYaziTura.Checked;
            _lblEdgeDensitySplit.Text = _chkAutoYaziTura.Checked ? "Kenar %: Oto" : $"Kenar %: {_tbEdgeDensitySplit.Value}";
            if (_source is not null) AnalyzeCoins();
        };
        _tbEdgeDensitySplit.Scroll += (_, _) => _lblEdgeDensitySplit.Text = $"Kenar %: {_tbEdgeDensitySplit.Value}";
        _tbEdgeDensitySplit.MouseUp += (_, _) => { if (_source is not null && !_chkAutoYaziTura.Checked) AnalyzeCoins(); };

        btnLoad.Click += (_, _) => LoadImage();
        btnSample.Click += (_, _) => GenerateSampleCoins();
        btnAnalyze.Click += (_, _) => AnalyzeCoins();
        btnSave.Click += (_, _) =>
        {
            if (_annotatedOutput is null) return;
            ImageHelper.SaveImageDialog(_annotatedOutput, "hafta8_odev4_madeni_para_sayimi.png", this);
        };

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbAnalyzed.Image?.Dispose();
            _annotatedOutput?.Dispose();
        };
    }

    private static TextBox CreateCountBox(bool isHighlight = false) => new()
    {
        ReadOnly = true,
        Dock = DockStyle.Fill,
        Font = isHighlight ? new Font("Consolas", 11F, FontStyle.Bold) : ModernTheme.FontMono,
        BackColor = isHighlight ? ModernTheme.AccentSoft : ModernTheme.SubtleSurface,
        ForeColor = isHighlight ? ModernTheme.Accent : ModernTheme.TextPrimary,
        BorderStyle = BorderStyle.FixedSingle,
        TextAlign = HorizontalAlignment.Center,
        Text = "0",
        Margin = new Padding(4, 3, 2, 3)
    };

    private static void AddCounterRow(TableLayoutPanel table, int row, string label, TextBox box)
    {
        table.Controls.Add(new Label
        {
            Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, AutoSize = true
        }, 0, row);
        table.Controls.Add(box, 1, row);
    }

    private void LoadImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;
        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        AnalyzeCoins();
    }

    private void GenerateSampleCoins()
    {
        const int w = 560, h = 380;
        // Fiziksel çap oranları: 1 TL = 26.15 mm (~84 px), 50 kr = 23.85 mm (~76 px), 25 kr = 20.50 mm (~65 px)
        (int Cx, int Cy, int Diam, int ValueKurus, bool IsTura)[] coins =
        [
            (115, 115, 84, 100, true),   // 1 TL Tura
            (285, 105, 84, 100, false),  // 1 TL Yazı
            (450, 120, 76, 50,  true),   // 50 kr Tura
            (165, 265, 76, 50,  false),  // 50 kr Yazı
            (325, 270, 65, 25,  false),  // 25 kr Yazı
            (460, 265, 65, 25,  true)    // 25 kr Tura
        ];

        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(245, 246, 249)); // Beyaz kağıt

            foreach (var c in coins)
            {
                int r = c.Diam / 2;
                int x = c.Cx - r, y = c.Cy - r;
                // Bimetalik veya gümüş renk
                Color outer = c.ValueKurus == 100 ? Color.FromArgb(196, 166, 98)
                    : c.ValueKurus == 50 ? Color.FromArgb(172, 176, 184)
                    : Color.FromArgb(164, 168, 176);
                Color inner = c.ValueKurus == 100 ? Color.FromArgb(178, 182, 190)
                    : c.ValueKurus == 50 ? Color.FromArgb(198, 172, 106)
                    : Color.FromArgb(156, 160, 168);

                g.FillEllipse(new SolidBrush(outer), x, y, c.Diam, c.Diam);
                g.DrawEllipse(new Pen(Color.FromArgb(90, 82, 68), 2), x, y, c.Diam, c.Diam);
                int pad = c.Diam / 6;
                g.FillEllipse(new SolidBrush(inner), x + pad, y + pad, c.Diam - 2 * pad, c.Diam - 2 * pad);

                if (c.IsTura)
                {
                    // Tura yüzü: yoğun rölyef/portre/çelenk kenar detayları
                    using var reliefPen = new Pen(Color.FromArgb(65, 58, 48), 1.6F);
                    for (int k = -18; k <= 18; k += 5)
                    {
                        g.DrawArc(reliefPen, c.Cx - r * 0.55F, c.Cy - r * 0.55F + k * 0.35F, r * 1.1F, r * 0.85F, 20, 140);
                        g.DrawLine(reliefPen, c.Cx - r * 0.42F, c.Cy + k * 0.65F, c.Cx + r * 0.42F, c.Cy - k * 0.45F);
                    }
                    g.DrawEllipse(reliefPen, c.Cx - r * 0.45F, c.Cy - r * 0.50F, r * 0.9F, r * 1.0F);
                    g.DrawEllipse(reliefPen, c.Cx - r * 0.25F, c.Cy - r * 0.28F, r * 0.5F, r * 0.56F);
                }
                else
                {
                    // Yazı yüzü: sade büyük rakam (daha düşük iç kenar yoğunluğu)
                    string txt = c.ValueKurus == 100 ? "1" : c.ValueKurus.ToString();
                    using var f = new Font("Segoe UI", c.Diam * 0.28F, FontStyle.Bold);
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(txt, f, new SolidBrush(Color.FromArgb(88, 82, 72)), new RectangleF(x, y, c.Diam, c.Diam), sf);
                }
            }
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        AnalyzeCoins();
    }

    private void AnalyzeCoins()
    {
        if (_source is null)
        {
            MessageBox.Show("Lütfen önce bir madeni para fotoğrafı yükleyin veya örnek sahne üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int thresh = _chkOtsu.Checked ? MorphologyHelper.ComputeOtsuThreshold(_source) : _tbThreshold.Value;
            _tbThreshold.Value = Math.Clamp(thresh, _tbThreshold.Minimum, _tbThreshold.Maximum);
            _lblThreshold.Text = thresh.ToString();

            FastBitmap bin = MorphologyHelper.Binarize(_source, thresh, invert: true);
            int closeIter = (int)_nudCloseIter.Value;
            if (closeIter > 0)
            {
                bin = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Closing, StructuringElement.Square3x3, 128, closeIter);
                bin = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Opening, StructuringElement.Square3x3, 128, 1);
            }

            CclResult ccl = MorphologyHelper.ConnectedComponentsLabeling(bin, use8Connectivity: true);
            // Yalnızca dairesel para boyutundaki bileşenleri al
            var coins = ccl.Components
                .Where(c => c.PixelCount >= 350 && c.AspectRatio >= 0.72 && c.AspectRatio <= 1.38)
                .OrderByDescending(c => c.Diameter)
                .ToList();

            if (coins.Count == 0)
            {
                ImageHelper.SetPictureBoxImage(_pbAnalyzed, ccl.ColoredImage.ToBitmap());
                _lblStatus.Text = "Eşik üzerinde madeni para tespit edilemedi. Eşik değerini ayarlayıp tekrar deneyin.";
                return;
            }

            // Çap oranları (1 TL = 26.15 mm referans; 50 kr / 1 TL = 0.912; 25 kr / 1 TL = 0.784)
            // Ara sınırlar: 1 TL >= 0.955 * maxDiam; 50 kr >= 0.845 * maxDiam; 25 kr < 0.845 * maxDiam
            double maxDiam = coins.Max(c => c.Diameter);

            // Yazı / Tura için Sobel kenar haritası üzerinden her paranın iç disk kenar yoğunluğunu hesapla
            SobelResult sobel = FilterHelper.ApplySobel(_source, useSqrt: true, threshold: 0);
            var edgeDensities = new double[coins.Count];

            for (int i = 0; i < coins.Count; i++)
            {
                ComponentInfo c = coins[i];
                double rad = (c.Diameter * 0.5) * 0.72; // Dış çember kenarını hariç tut, sadece iç desen!
                double radSq = rad * rad;
                int totalInner = 0;
                int strongEdges = 0;

                int xStart = Math.Max(1, (int)(c.CenterX - rad));
                int xEnd = Math.Min(_source.Width - 2, (int)(c.CenterX + rad));
                int yStart = Math.Max(1, (int)(c.CenterY - rad));
                int yEnd = Math.Min(_source.Height - 2, (int)(c.CenterY + rad));

                for (int y = yStart; y <= yEnd; y++)
                {
                    for (int x = xStart; x <= xEnd; x++)
                    {
                        double dx = x - c.CenterX, dy = y - c.CenterY;
                        if (dx * dx + dy * dy <= radSq)
                        {
                            totalInner++;
                            if (sobel.Magnitude[y, x] >= 55.0) strongEdges++;
                        }
                    }
                }

                edgeDensities[i] = totalInner > 0 ? (strongEdges * 100.0 / totalInner) : 0.0;
            }

            double yaziTuraSplit = _chkAutoYaziTura.Checked
                ? (edgeDensities.Min() + edgeDensities.Max()) * 0.5
                : _tbEdgeDensitySplit.Value;

            if (_chkAutoYaziTura.Checked)
                _lblEdgeDensitySplit.Text = $"Kenar %: {yaziTuraSplit:0.1} (Oto)";

            int c100 = 0, c50 = 0, c25 = 0, yaziCount = 0, turaCount = 0;
            Bitmap canvas = ccl.ColoredImage.ToBitmap();
            _dgvCoins.Rows.Clear();

            using (var g = Graphics.FromImage(canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var guidePen = new Pen(Color.FromArgb(200, 240, 245, 255), 1F);
                using var axisFont = new Font("Consolas", 8F, FontStyle.Bold);
                using var badgeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);

                for (int i = 0; i < coins.Count; i++)
                {
                    ComponentInfo coin = coins[i];
                    double ratio = coin.Diameter / maxDiam;
                    string coinLabel;
                    if (ratio >= 0.95) { coinLabel = "1 TL"; c100++; }
                    else if (ratio >= 0.84) { coinLabel = "50 kr"; c50++; }
                    else { coinLabel = "25 kr"; c25++; }

                    bool isTura = edgeDensities[i] >= yaziTuraSplit;
                    string face = isTura ? "Tura" : "Yazı";
                    if (isTura) turaCount++; else yaziCount++;

                    // İlk para (veya tüm paralar için) Slayt 39'daki x1, x2, y1, y2 kılavuz çizgileri
                    g.DrawRectangle(guidePen, coin.MinX, coin.MinY, coin.Width, coin.Height);
                    if (i == 0)
                    {
                        g.DrawLine(guidePen, coin.MinX, 0, coin.MinX, coin.MaxY);
                        g.DrawLine(guidePen, coin.MaxX, 0, coin.MaxX, coin.MaxY);
                        g.DrawLine(guidePen, 0, coin.MinY, coin.MaxX, coin.MinY);
                        g.DrawLine(guidePen, 0, coin.MaxY, coin.MaxX, coin.MaxY);
                        g.DrawString("x1", axisFont, Brushes.White, coin.MinX + 2, 2);
                        g.DrawString("x2", axisFont, Brushes.White, coin.MaxX + 2, 2);
                        g.DrawString("y1", axisFont, Brushes.White, 2, Math.Max(2, coin.MinY - 12));
                        g.DrawString("y2", axisFont, Brushes.White, 2, Math.Max(2, coin.MaxY - 12));
                    }

                    // İç kenar çizgilerini para üzerinde siyah vurgula (Slayt 39 görseli gibi)
                    double rad = (coin.Diameter * 0.5) * 0.72;
                    int xS = Math.Max(1, (int)(coin.CenterX - rad));
                    int xE = Math.Min(_source.Width - 2, (int)(coin.CenterX + rad));
                    int yS = Math.Max(1, (int)(coin.CenterY - rad));
                    int yE = Math.Min(_source.Height - 2, (int)(coin.CenterY + rad));
                    for (int y = yS; y <= yE; y++)
                        for (int x = xS; x <= xE; x++)
                            if ((x - coin.CenterX) * (x - coin.CenterX) + (y - coin.CenterY) * (y - coin.CenterY) <= rad * rad && sobel.Magnitude[y, x] >= 65)
                                canvas.SetPixel(x, y, Color.Black);

                    string tag = $"{coinLabel} · {face}";
                    SizeF sz = g.MeasureString(tag, badgeFont);
                    float tx = Math.Clamp((float)coin.CenterX - sz.Width / 2F, 2F, Math.Max(2F, canvas.Width - sz.Width - 2F));
                    float ty = Math.Clamp(coin.MaxY + 3F, 2F, Math.Max(2F, canvas.Height - sz.Height - 2F));
                    g.FillRectangle(new SolidBrush(Color.FromArgb(205, 15, 23, 42)), tx - 2, ty - 1, sz.Width + 4, sz.Height + 2);
                    g.DrawString(tag, badgeFont, isTura ? Brushes.Gold : Brushes.LightSkyBlue, tx, ty);

                    _dgvCoins.Rows.Add(i + 1, coinLabel, $"{coin.Diameter:0.0}", $"%{edgeDensities[i]:0.1}", face);
                }
            }

            _annotatedOutput?.Dispose();
            _annotatedOutput = (Bitmap)canvas.Clone();
            ImageHelper.SetPictureBoxImage(_pbAnalyzed, canvas);

            double totalTl = c100 * 1.00 + c50 * 0.50 + c25 * 0.25;
            _txtCount100.Text = c100.ToString();
            _txtCount50.Text = c50.ToString();
            _txtCount25.Text = c25.ToString();
            _txtTotalTl.Text = $"{totalTl:0.00} TL";
            _txtYaziCount.Text = yaziCount.ToString();
            _txtTuraCount.Text = turaCount.ToString();
            _lblStatus.Text = $"Toplam {coins.Count} madeni para tespit edildi: {c100}×1 TL, {c50}×50 kr, {c25}×25 kr = {totalTl:0.00} TL · Yazı: {yaziCount}, Tura: {turaCount}.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
