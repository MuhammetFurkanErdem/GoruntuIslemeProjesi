using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta08;

/// <summary>
/// Hafta 8 — Ödev 1: Bant Üzerindeki Ceviz ve Fındıkları Sayma ve Ayırt Etme.
/// Ters eşikleme + Morfolojik Açma/Kapama + ConnectedComponentsLabeling + Alan tabanlı 2-küme/manuel sınıflandırma
/// + 5+ fotoğraflı galeri.
/// </summary>
public sealed class FrmHafta08Odev01 : Form
{
    private sealed record GalleryEntry(string Name, FastBitmap Image);

    private readonly List<GalleryEntry> _gallery = [];
    private int _selectedIndex = -1;
    private Bitmap? _annotatedOutput;

    private readonly ListBox _lstGallery;
    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBinary = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();

    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThreshold;
    private readonly CheckBox _chkInvert;
    private readonly CheckBox _chkOtsu;
    private readonly NumericUpDown _nudMorphIter;
    private readonly NumericUpDown _nudMinNoiseArea;
    private readonly CheckBox _chkAutoSplit;
    private readonly TrackBar _tbSplitArea;
    private readonly Label _lblSplitArea;

    private readonly Label _lblCevizCount;
    private readonly Label _lblFindikCount;
    private readonly Label _lblNoiseCount;
    private readonly DataGridView _dgvDetails;
    private readonly Label _lblStatus;

    public FrmHafta08Odev01()
    {
        Text = "Hafta 8 - Ödev 1: Bant Üzerindeki Ceviz ve Fındık Sayımı";
        MinimumSize = new Size(1220, 740);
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

        var btnAddPhotos = ModernTheme.CreateButton("Fotoğraf(lar) Ekle (5+)", ModernButtonVariant.Primary);
        var btnGen5 = ModernTheme.CreateButton("5 Örnek Ceviz/Fındık Sahnesi Üret", ModernButtonVariant.Secondary);
        var btnAnalyze = ModernTheme.CreateButton("Say & Sınıflandır", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("Sonucu Kaydet", ModernButtonVariant.Secondary);

        _chkInvert = new CheckBox
        {
            Text = "Ters Eşik (Koyu Nesne)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2)
        };
        _chkOtsu = new CheckBox
        {
            Text = "Otsu Otomatik Eşik", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2)
        };
        _tbThreshold = new TrackBar
        {
            Minimum = 20, Maximum = 240, Value = 155, TickFrequency = 20, Width = 110, Enabled = false,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblThreshold = new Label
        {
            Text = "155", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(0, 9, 8, 2)
        };

        _nudMorphIter = new NumericUpDown
        {
            Minimum = 0, Maximum = 6, Value = 2, Width = 48, Margin = new Padding(0, 6, 8, 2)
        };
        _nudMinNoiseArea = new NumericUpDown
        {
            Minimum = 5, Maximum = 5000, Increment = 25, Value = 120, Width = 68, Margin = new Padding(0, 6, 8, 2)
        };

        _chkAutoSplit = new CheckBox
        {
            Text = "Otomatik 2-Küme Ayrımı", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 6, 2)
        };
        _tbSplitArea = new TrackBar
        {
            Minimum = 200, Maximum = 8000, Value = 1800, TickFrequency = 500, Width = 125, Enabled = false,
            Margin = new Padding(0, 2, 4, 0)
        };
        _lblSplitArea = new Label
        {
            Text = "Ayrım: Oto", AutoSize = true, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 8, 2)
        };

        topFlow.Controls.AddRange(new Control[]
        {
            btnAddPhotos, btnGen5, btnAnalyze, btnSave,
            _chkInvert, _chkOtsu, _tbThreshold, _lblThreshold,
            ModernTheme.CreateFieldLabel("Açma/Kapama:"), _nudMorphIter,
            ModernTheme.CreateFieldLabel("Min Alan:"), _nudMinNoiseArea,
            _chkAutoSplit, _tbSplitArea, _lblSplitArea
        });

        // 2. Orta Alan: Sol Galeri (180px) + Orta 3 Görüntü + Sağ Sayaç & Detay Tablosu (285px)
        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // Sol Çoklu Fotoğraf Galerisi
        _lstGallery = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = ModernTheme.Surface,
            ForeColor = ModernTheme.TextPrimary,
            Font = ModernTheme.FontBody,
            IntegralHeight = false
        };
        var galleryCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(4), BorderRadius = 10 };
        var galleryLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        galleryLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        galleryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        galleryLayout.Controls.Add(new Label
        {
            Text = "Fotoğraf Galerisi (5+ Test)", AutoSize = true, Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.TextSecondary, Padding = new Padding(2, 0, 2, 6)
        }, 0, 0);
        galleryLayout.Controls.Add(_lstGallery, 0, 1);
        galleryCard.Controls.Add(galleryLayout);

        // Orta Görüntü Düzeni: Üstte Orijinal + İkili, Altta Büyük Etiketli Sonuç
        var viewGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        viewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        viewGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        viewGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
        viewGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));

        viewGrid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Bant Görüntüsü", _pbOriginal), 0, 0);
        viewGrid.Controls.Add(ModernTheme.CreateImageCard("2. Eşiklenmiş + Morfolojik Temizlenmiş", _pbBinary), 1, 0);
        var resultCard = ModernTheme.CreateImageCard("3. Bağlı Bileşen Etiketleme (Ceviz = C, Fındık = F)", _pbResult);
        viewGrid.Controls.Add(resultCard, 0, 1);
        viewGrid.SetColumnSpan(resultCard, 2);

        // Sağ Özet & Tablo Paneli
        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var countersCard = new ModernCard { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(12), Margin = new Padding(4), BorderRadius = 10 };
        var countersGrid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 2, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) countersGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));

        _lblCevizCount = CreateBigCounter(Color.FromArgb(180, 83, 9));
        _lblFindikCount = CreateBigCounter(Color.FromArgb(22, 163, 74));
        _lblNoiseCount = CreateBigCounter(ModernTheme.TextSecondary);

        countersGrid.Controls.Add(CreateMiniHeader("CEVİZ"), 0, 0);
        countersGrid.Controls.Add(CreateMiniHeader("FINDIK"), 1, 0);
        countersGrid.Controls.Add(CreateMiniHeader("GÜRÜLTÜ"), 2, 0);
        countersGrid.Controls.Add(_lblCevizCount, 0, 1);
        countersGrid.Controls.Add(_lblFindikCount, 1, 1);
        countersGrid.Controls.Add(_lblNoiseCount, 2, 1);
        countersCard.Controls.Add(countersGrid);

        _dgvDetails = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvDetails);
        _dgvDetails.RowTemplate.Height = 28;
        _dgvDetails.ColumnHeadersHeight = 32;
        _dgvDetails.Columns.Add("Kod", "Kod");
        _dgvDetails.Columns.Add("Tur", "Tür");
        _dgvDetails.Columns.Add("Alan", "Alan (px)");
        _dgvDetails.Columns.Add("Merkez", "Merkez");

        var tableCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(4), BorderRadius = 10 };
        tableCard.Controls.Add(_dgvDetails);

        rightStack.Controls.Add(countersCard, 0, 0);
        rightStack.Controls.Add(tableCard, 0, 1);

        mainGrid.Controls.Add(galleryCard, 0, 0);
        mainGrid.Controls.Add(viewGrid, 1, 0);
        mainGrid.Controls.Add(rightStack, 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("En az 5 ceviz/fındık fotoğrafı yükleyebilir veya '5 Örnek Ceviz/Fındık Sahnesi Üret' ile anında deneyebilirsiniz.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 8 · Ödev 1 — Ceviz & Fındık Sayımı ve Alan Tabanlı Sınıflandırma"), 0, 0);
        root.Controls.Add(mainGrid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Olay bağlantıları
        _chkOtsu.CheckedChanged += (_, _) => _tbThreshold.Enabled = !_chkOtsu.Checked;
        _tbThreshold.Scroll += (_, _) => _lblThreshold.Text = _tbThreshold.Value.ToString();
        _chkAutoSplit.CheckedChanged += (_, _) =>
        {
            _tbSplitArea.Enabled = !_chkAutoSplit.Checked;
            _lblSplitArea.Text = _chkAutoSplit.Checked ? "Ayrım: Oto" : $"Ayrım: {_tbSplitArea.Value} px";
            if (_selectedIndex >= 0) AnalyzeCurrent();
        };
        _tbSplitArea.Scroll += (_, _) => _lblSplitArea.Text = $"Ayrım: {_tbSplitArea.Value} px";
        _tbSplitArea.MouseUp += (_, _) => { if (_selectedIndex >= 0 && !_chkAutoSplit.Checked) AnalyzeCurrent(); };

        _lstGallery.SelectedIndexChanged += (_, _) =>
        {
            if (_lstGallery.SelectedIndex >= 0 && _lstGallery.SelectedIndex < _gallery.Count)
            {
                _selectedIndex = _lstGallery.SelectedIndex;
                AnalyzeCurrent();
            }
        };

        btnAddPhotos.Click += (_, _) => AddPhotosToGallery();
        btnGen5.Click += (_, _) => GenerateFiveSampleScenes();
        btnAnalyze.Click += (_, _) => AnalyzeCurrent();
        btnSave.Click += (_, _) =>
        {
            if (_annotatedOutput is null) return;
            ImageHelper.SaveImageDialog(_annotatedOutput, "hafta8_odev1_ceviz_findik.png", this);
        };

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbBinary.Image?.Dispose();
            _pbResult.Image?.Dispose();
            _annotatedOutput?.Dispose();
        };
    }

    private static Label CreateMiniHeader(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
        Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextSecondary, AutoSize = true
    };

    private static Label CreateBigCounter(Color color) => new()
    {
        Text = "0", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = color, AutoSize = true
    };

    private void AddPhotosToGallery()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Ceviz / Fındık Fotoğrafları Seçin (Çoklu Seçim Destekli)",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        int firstAdded = _gallery.Count;
        foreach (string file in dlg.FileNames)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(file);
                using var ms = new MemoryStream(bytes);
                using var loaded = new Bitmap(ms);
                using var argb = ImageHelper.CloneAs32bppArgb(loaded);
                string name = Path.GetFileName(file);
                _gallery.Add(new GalleryEntry(name, FastBitmap.FromBitmap(argb)));
                _lstGallery.Items.Add($"{_gallery.Count}. {name}");
            }
            catch
            {
                // Bozuk dosyayı atla
            }
        }

        if (_gallery.Count > firstAdded)
        {
            _lstGallery.SelectedIndex = firstAdded;
        }
    }

    private void GenerateFiveSampleScenes()
    {
        _gallery.Clear();
        _lstGallery.Items.Clear();

        (int Ceviz, int Findik, int Seed)[] specs =
        [
            (3, 5, 101),
            (4, 3, 202),
            (2, 7, 303),
            (5, 4, 404),
            (3, 6, 505)
        ];

        for (int i = 0; i < specs.Length; i++)
        {
            using Bitmap bmp = CreateNutScene(specs[i].Ceviz, specs[i].Findik, specs[i].Seed);
            string title = $"Sahne {i + 1} ({specs[i].Ceviz}C / {specs[i].Findik}F)";
            _gallery.Add(new GalleryEntry(title, FastBitmap.FromBitmap(bmp)));
            _lstGallery.Items.Add(title);
        }

        _lstGallery.SelectedIndex = 0;
    }

    private void AnalyzeCurrent()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _gallery.Count)
        {
            MessageBox.Show("Lütfen önce galeriye fotoğraf ekleyin veya örnek sahneler üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            FastBitmap src = _gallery[_selectedIndex].Image;
            ImageHelper.SetPictureBoxImage(_pbOriginal, src.ToBitmap());

            int threshold = _chkOtsu.Checked ? MorphologyHelper.ComputeOtsuThreshold(src) : _tbThreshold.Value;
            _tbThreshold.Value = Math.Clamp(threshold, _tbThreshold.Minimum, _tbThreshold.Maximum);
            _lblThreshold.Text = threshold.ToString();

            FastBitmap binary = MorphologyHelper.Binarize(src, threshold, invert: _chkInvert.Checked);

            int iter = (int)_nudMorphIter.Value;
            if (iter > 0)
            {
                // Küçük noktasal gölgeleri silmek için Açma + iç delikleri kapatmak için Kapama
                binary = MorphologyHelper.ApplyMorphology(binary, MorphOperation.Opening, StructuringElement.Square3x3, 128, iter);
                binary = MorphologyHelper.ApplyMorphology(binary, MorphOperation.Closing, StructuringElement.Square3x3, 128, iter);
            }

            ImageHelper.SetPictureBoxImage(_pbBinary, binary.ToBitmap());

            CclResult ccl = MorphologyHelper.ConnectedComponentsLabeling(binary, use8Connectivity: true);
            int minNoise = (int)_nudMinNoiseArea.Value;

            var valid = ccl.Components.Where(c => c.PixelCount >= minNoise).OrderByDescending(c => c.PixelCount).ToList();
            int noiseCount = ccl.Components.Count - valid.Count;

            double splitThreshold;
            if (_chkAutoSplit.Checked)
            {
                splitThreshold = ComputeTwoClusterSplit(valid.Select(c => (double)c.PixelCount).ToList());
                _lblSplitArea.Text = $"Ayrım: {splitThreshold:0} px (Oto)";
            }
            else
            {
                splitThreshold = _tbSplitArea.Value;
                _lblSplitArea.Text = $"Ayrım: {splitThreshold:0} px";
            }

            int cevizCount = 0;
            int findikCount = 0;

            Bitmap annotated = ccl.ColoredImage.ToBitmap();
            _dgvDetails.Rows.Clear();

            using (var g = Graphics.FromImage(annotated))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var font = new Font("Segoe UI", 9F, FontStyle.Bold);
                using var penCeviz = new Pen(Color.FromArgb(255, 215, 0), 2F);
                using var penFindik = new Pen(Color.FromArgb(74, 222, 128), 2F);

                foreach (ComponentInfo comp in valid)
                {
                    bool isCeviz = comp.PixelCount >= splitThreshold;
                    string code = isCeviz ? $"C{++cevizCount}" : $"F{++findikCount}";
                    string tur = isCeviz ? "Ceviz" : "Fındık";

                    g.DrawRectangle(isCeviz ? penCeviz : penFindik, comp.MinX, comp.MinY, comp.Width, comp.Height);

                    string tag = $"{code} ({comp.PixelCount})";
                    SizeF sz = g.MeasureString(tag, font);
                    float tx = Math.Clamp((float)comp.CenterX - sz.Width / 2F, 2F, Math.Max(2F, annotated.Width - sz.Width - 2F));
                    float ty = Math.Clamp((float)comp.CenterY - sz.Height / 2F, 2F, Math.Max(2F, annotated.Height - sz.Height - 2F));
                    g.FillRectangle(new SolidBrush(Color.FromArgb(180, 15, 23, 42)), tx - 2, ty - 1, sz.Width + 4, sz.Height + 2);
                    g.DrawString(tag, font, Brushes.White, tx, ty);

                    _dgvDetails.Rows.Add(code, tur, comp.PixelCount, $"({comp.CenterX:0},{comp.CenterY:0})");
                }
            }

            _annotatedOutput?.Dispose();
            _annotatedOutput = (Bitmap)annotated.Clone();
            ImageHelper.SetPictureBoxImage(_pbResult, annotated);

            _lblCevizCount.Text = cevizCount.ToString();
            _lblFindikCount.Text = findikCount.ToString();
            _lblNoiseCount.Text = noiseCount.ToString();
            _lblStatus.Text = $"{_gallery[_selectedIndex].Name} → Eşik={threshold}, Ayrım={splitThreshold:0} px → {cevizCount} Ceviz, {findikCount} Fındık tespit edildi ({noiseCount} küçük gürültü elendi).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    /// <summary>
    /// 1 boyutlu K-Means (k=2) ile büyük (Ceviz) ve küçük (Fındık) alan kümeleri arasındaki en uygun ayrım eşiğini bulur.
    /// </summary>
    private static double ComputeTwoClusterSplit(List<double> areas)
    {
        if (areas.Count == 0) return 1500;
        if (areas.Count == 1) return areas[0] * 0.75;

        double c1 = areas.Min();
        double c2 = areas.Max();
        if (c2 - c1 < c1 * 0.35)
        {
            // Tüm nesneler birbirine çok yakın boyutta ise orta-büyük referans döndür
            return (c1 + c2) * 0.5;
        }

        for (int iter = 0; iter < 15; iter++)
        {
            double s1 = 0, s2 = 0;
            int n1 = 0, n2 = 0;
            foreach (double a in areas)
            {
                if (Math.Abs(a - c1) <= Math.Abs(a - c2)) { s1 += a; n1++; }
                else { s2 += a; n2++; }
            }
            if (n1 > 0) c1 = s1 / n1;
            if (n2 > 0) c2 = s2 / n2;
        }

        return (c1 + c2) / 2.0;
    }

    private static Bitmap CreateNutScene(int cevizCount, int findikCount, int seed)
    {
        const int w = 520, h = 360;
        var bmp = new Bitmap(w, h);
        var rng = new Random(seed);
        var placed = new List<(float X, float Y, float R)>();

        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(244, 245, 248)); // Beyaz konveyör bandı

        bool TryPlace(float rx, float ry, out float cx, out float cy)
        {
            float r = Math.Max(rx, ry) + 12F;
            for (int attempt = 0; attempt < 120; attempt++)
            {
                cx = rng.Next((int)r + 12, w - (int)r - 12);
                cy = rng.Next((int)r + 12, h - (int)r - 12);
                bool overlap = false;
                foreach (var p in placed)
                {
                    float dx = cx - p.X, dy = cy - p.Y;
                    if (Math.Sqrt(dx * dx + dy * dy) < r + p.R) { overlap = true; break; }
                }
                if (!overlap) { placed.Add((cx, cy, r)); return true; }
            }
            cx = cy = 0;
            return false;
        }

        // Cevizler (büyük elips, kahverengi kabuk + hafif iç doku)
        for (int i = 0; i < cevizCount; i++)
        {
            float rx = rng.Next(26, 33);
            float ry = rng.Next(21, 27);
            if (!TryPlace(rx, ry, out float cx, out float cy)) continue;

            using var br = new SolidBrush(Color.FromArgb(128, 86, 52));
            g.FillEllipse(br, cx - rx, cy - ry, rx * 2, ry * 2);
            g.DrawEllipse(new Pen(Color.FromArgb(88, 56, 32), 2), cx - rx, cy - ry, rx * 2, ry * 2);
            g.DrawLine(new Pen(Color.FromArgb(95, 62, 36), 2), cx - rx + 4, cy, cx + rx - 4, cy);
        }

        // Fındıklar (küçük yuvarlak/damla, daha koyu kahverengi)
        for (int i = 0; i < findikCount; i++)
        {
            float rx = rng.Next(13, 17);
            float ry = rng.Next(12, 16);
            if (!TryPlace(rx, ry, out float cx, out float cy)) continue;

            using var br = new SolidBrush(Color.FromArgb(105, 62, 34));
            g.FillEllipse(br, cx - rx, cy - ry, rx * 2, ry * 2);
            g.FillEllipse(new SolidBrush(Color.FromArgb(158, 118, 82)), cx - rx * 0.45F, cy + ry * 0.25F, rx * 0.9F, ry * 0.55F);
        }

        // Küçük noktasal toz/gölge gürültüleri (morfolojik açmanın temizleyeceği)
        using var dustBrush = new SolidBrush(Color.FromArgb(95, 95, 102));
        for (int d = 0; d < 18; d++)
        {
            int dx = rng.Next(8, w - 8);
            int dy = rng.Next(8, h - 8);
            g.FillEllipse(dustBrush, dx, dy, rng.Next(2, 5), rng.Next(2, 5));
        }

        return bmp;
    }
}
