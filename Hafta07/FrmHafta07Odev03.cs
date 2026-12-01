using System.Diagnostics;
using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta07;

/// <summary>
/// Hafta 7 — Ödev 3: 6. ve 7. Hafta Tüm Hazır Algoritmalar Deneme ve Karşılaştırma Merkezi
/// (Unsharp Masking, Konvolüsyon Netleştirme, Sobel Gx/Gy/Gxy, Prewitt, Roberts Cross, Compass).
/// </summary>
public sealed class FrmHafta07Odev03 : Form
{
    private sealed record AlgoSpec(string Name, string BestForNote);

    private static readonly AlgoSpec[] Algorithms =
    [
        new("Unsharp Masking (Mean)", "Ortalama bulanıklaştırma farkıyla genel netleştirme yapar. Hafif bulanık fotoğraflar ve belgelerde etkilidir; gürültülü görüntülerde kenar halosunu artırabilir."),
        new("Unsharp Masking (Gauss)", "Gauss ağırlıklı bulanıklaştırma ile daha doğal kenar geçişi üretir. Portre, doğa ve yüksek çözünürlüklü fotoğraflarda en dengeli netleştirme sonucunu verir."),
        new("Konvolüsyon Netleştirme (0,-2,11)/3", "Doğrudan 3×3 keskinleştirme çekirdeği ve akıllı normalizasyon kullanır. Mimari detay, metin ve ince dokularda tek geçişte güçlü keskinlik sağlar."),
        new("Sobel (Gx — Dikey Kenar)", "Yatay türev (Gx) alarak dikey kenarları vurgular. Bina kolonları, yol şeritleri ve barkod gibi dikey doğrultulu yapılarda en yüksek yanıtı verir."),
        new("Sobel (Gy — Yatay Kenar)", "Dikey türev (Gy) alarak yatay kenarları vurgular. Ufuk çizgisi, kat hizaları ve yatay satır yapılarında belirgin sonuç verir."),
        new("Sobel (Gxy — Birleşik)", "Gx ve Gy gradyanlarını birleştirip orta piksele 2 ağırlık vererek gürültüye karşı dayanıklı kenar çıkarır. Genel amaçlı doğal görüntülerde çok kararlıdır."),
        new("Prewitt", "Eşit ağırlıklı 3×3 türev maskesi kullanır. Düşük gürültülü, yüksek kontrastlı geometrik sahnelerde hızlı ve temiz kenarlar üretir."),
        new("Roberts Cross (2×2)", "2×2 çapraz fark operatörüdür; en hızlı kenar bulucudur. İnce ve keskin 45°/135° geçişlerde duyarlıdır ancak gürültüye diğerlerinden daha hassastır."),
        new("Compass (8 Matris)", "8 farklı yön şablonunun (0°–315°) maksimum yanıtını alır. Çok yönlü çapraz çizgiler, çelik konstrüksiyon ve karmaşık konturlarda güçlü yönlü kenarlar çıkarır.")
    ];

    private FastBitmap? _source;
    private FastBitmap? _resultA;
    private FastBitmap? _resultB;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbA = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbB = ModernTheme.CreateImageBox();

    private readonly Label _lblTitleA;
    private readonly Label _lblTitleB;
    private readonly Label _lblNoteA;
    private readonly Label _lblNoteB;

    private readonly ComboBox _cmbAlgoA;
    private readonly ComboBox _cmbAlgoB;
    private readonly NumericUpDown _nudThreshold;
    private readonly CheckBox _chkUseSqrt;
    private readonly NumericUpDown _nudUnsharpK;
    private readonly ComboBox _cmbKernelSize;
    private readonly Label _lblStatus;

    public FrmHafta07Odev03()
    {
        Text = "Hafta 7 - Ödev 3: 6. ve 7. Hafta Algoritmaları Karşılaştırma Merkezi";
        MinimumSize = new Size(1180, 720);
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

        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Resim Üret", ModernButtonVariant.Secondary);
        var btnCompare = ModernTheme.CreateButton("Karşılaştır", ModernButtonVariant.Accent);
        var btnSaveA = ModernTheme.CreateButton("A'yı Kaydet", ModernButtonVariant.Secondary);
        var btnSaveB = ModernTheme.CreateButton("B'yi Kaydet", ModernButtonVariant.Secondary);

        _cmbAlgoA = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205, Margin = new Padding(0, 6, 8, 2) };
        _cmbAlgoB = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205, Margin = new Padding(0, 6, 10, 2) };
        foreach (AlgoSpec a in Algorithms)
        {
            _cmbAlgoA.Items.Add(a.Name);
            _cmbAlgoB.Items.Add(a.Name);
        }
        _cmbAlgoA.SelectedIndex = 5; // Sobel (Gxy)
        _cmbAlgoB.SelectedIndex = 7; // Roberts Cross

        _nudThreshold = new NumericUpDown
        {
            Minimum = 0, Maximum = 220, Value = 0, Width = 54, Margin = new Padding(0, 6, 8, 2)
        };
        _chkUseSqrt = new CheckBox
        {
            Text = "√(Gx²+Gy²)", Checked = true, AutoSize = true,
            ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2)
        };
        _nudUnsharpK = new NumericUpDown
        {
            Minimum = 0.2M, Maximum = 3.0M, Increment = 0.2M, DecimalPlaces = 1, Value = 1.2M,
            Width = 54, Margin = new Padding(0, 6, 8, 2)
        };
        _cmbKernelSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 64, Margin = new Padding(0, 6, 10, 2) };
        _cmbKernelSize.Items.AddRange(["3×3", "5×5", "7×7"]);
        _cmbKernelSize.SelectedIndex = 0;

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample,
            ModernTheme.CreateFieldLabel("Algoritma A:"), _cmbAlgoA,
            ModernTheme.CreateFieldLabel("Algoritma B:"), _cmbAlgoB,
            ModernTheme.CreateFieldLabel("Kenar Eşiği (0=Gri):"), _nudThreshold,
            _chkUseSqrt,
            ModernTheme.CreateFieldLabel("Unsharp k:"), _nudUnsharpK,
            ModernTheme.CreateFieldLabel("Matris:"), _cmbKernelSize,
            btnCompare, btnSaveA, btnSaveB
        });

        // 2. 3 Sütunlu Karşılaştırma Alanı (Orijinal + Algoritma A + Algoritma B + Alt Bilgi Notları)
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Algoritma A Sonucu", _pbA, out _lblTitleA), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Algoritma B Sonucu", _pbB, out _lblTitleB), 2, 0);

        var origNoteCard = CreateNoteCard("Karşılaştırma Rehberi",
            "6. Hafta netleştirme (Unsharp, Konvolüsyon) ve 7. Hafta kenar bulma (Sobel, Prewitt, Roberts, Compass) algoritmalarını aynı görüntü üzerinde yan yana deneyip gözlemleyebilirsiniz.",
            out _);
        var noteCardA = CreateNoteCard("Algoritma A — En İyi Çalıştığı Resimler", Algorithms[_cmbAlgoA.SelectedIndex].BestForNote, out _lblNoteA);
        var noteCardB = CreateNoteCard("Algoritma B — En İyi Çalıştığı Resimler", Algorithms[_cmbAlgoB.SelectedIndex].BestForNote, out _lblNoteB);

        grid.Controls.Add(origNoteCard, 0, 1);
        grid.Controls.Add(noteCardA, 1, 1);
        grid.Controls.Add(noteCardB, 2, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin veya örnek sahne üretin; ardından iki algoritma seçerek karşılaştırın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 7 · Ödev 3 — 6. ve 7. Hafta Hazır Algoritmalar Laboratuvarı"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Eventler
        btnLoad.Click += (_, _) => LoadImage();
        btnSample.Click += (_, _) => GenerateSampleImage();
        btnCompare.Click += (_, _) => RunComparison();
        btnSaveA.Click += (_, _) => SaveOutput(_resultA, "A");
        btnSaveB.Click += (_, _) => SaveOutput(_resultB, "B");
        _cmbAlgoA.SelectedIndexChanged += (_, _) =>
        {
            _lblNoteA.Text = Algorithms[_cmbAlgoA.SelectedIndex].BestForNote;
            if (_source is not null) RunComparison();
        };
        _cmbAlgoB.SelectedIndexChanged += (_, _) =>
        {
            _lblNoteB.Text = Algorithms[_cmbAlgoB.SelectedIndex].BestForNote;
            if (_source is not null) RunComparison();
        };

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbA.Image?.Dispose();
            _pbB.Image?.Dispose();
        };
    }

    private static ModernCard CreateNoteCard(string title, string body, out Label bodyLabel)
    {
        var card = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(6, 4, 6, 4),
            BorderRadius = 10
        };
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var lblTitle = new Label
        {
            Text = title,
            AutoSize = true,
            Font = ModernTheme.FontCaption,
            ForeColor = ModernTheme.Accent,
            BackColor = Color.Transparent
        };
        bodyLabel = new Label
        {
            Text = body,
            Dock = DockStyle.Fill,
            Font = ModernTheme.FontMuted,
            ForeColor = ModernTheme.TextPrimary,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };
        panel.Controls.Add(lblTitle, 0, 0);
        panel.Controls.Add(bodyLabel, 0, 1);
        card.Controls.Add(panel);
        return card;
    }

    private void LoadImage()
    {
        using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
        if (bmp is null) return;
        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        RunComparison();
    }

    private void GenerateSampleImage()
    {
        const int w = 440, h = 320;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(220, 232, 245), Color.FromArgb(245, 248, 252), 90F);
            g.FillRectangle(sky, 0, 0, w, h);

            // Bina blokları, pencereler, çapraz köprü kabloları ve yumuşak daire
            g.FillRectangle(new SolidBrush(Color.FromArgb(145, 160, 178)), 35, 70, 130, 220);
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                    g.FillRectangle(new SolidBrush(Color.FromArgb(40, 58, 82)), 50 + c * 36, 86 + r * 38, 22, 24);

            g.FillEllipse(new SolidBrush(Color.FromArgb(212, 92, 72)), 215, 55, 110, 110);
            g.DrawEllipse(new Pen(Color.FromArgb(30, 41, 59), 3), 215, 55, 110, 110);

            using var cablePen = new Pen(Color.FromArgb(30, 41, 59), 2.5F);
            for (int i = 0; i <= 6; i++)
                g.DrawLine(cablePen, 165, 260, 220 + i * 32, 185);
            g.DrawLine(new Pen(Color.FromArgb(20, 30, 48), 5), 165, 260, 420, 260);
            g.DrawString("GÖRÜNTÜ İŞLEME", new Font("Segoe UI", 16F, FontStyle.Bold), new SolidBrush(Color.FromArgb(25, 35, 55)), 185, 272);
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        RunComparison();
    }

    private void RunComparison()
    {
        if (_source is null)
        {
            MessageBox.Show("Lütfen önce bir görüntü yükleyin veya örnek resim üretin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            int idxA = _cmbAlgoA.SelectedIndex;
            int idxB = _cmbAlgoB.SelectedIndex;

            var sw = Stopwatch.StartNew();
            _resultA = ExecuteAlgorithm(_source, idxA);
            long msA = sw.ElapsedMilliseconds;

            sw.Restart();
            _resultB = ExecuteAlgorithm(_source, idxB);
            long msB = sw.ElapsedMilliseconds;

            ImageHelper.SetPictureBoxImage(_pbA, _resultA.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbB, _resultB.ToBitmap());

            _lblTitleA.Text = $"A: {Algorithms[idxA].Name} ({msA} ms)";
            _lblTitleB.Text = $"B: {Algorithms[idxB].Name} ({msB} ms)";
            _lblNoteA.Text = Algorithms[idxA].BestForNote;
            _lblNoteB.Text = Algorithms[idxB].BestForNote;

            _lblStatus.Text = $"Karşılaştırma tamamlandı: A ({msA} ms) vs B ({msB} ms).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private FastBitmap ExecuteAlgorithm(FastBitmap src, int index)
    {
        int threshold = (int)_nudThreshold.Value;
        bool useSqrt = _chkUseSqrt.Checked;
        double k = (double)_nudUnsharpK.Value;
        int kernelSize = _cmbKernelSize.SelectedIndex switch { 1 => 5, 2 => 7, _ => 3 };

        return index switch
        {
            0 => FilterHelper.ApplyUnsharpMask(src, BlurAlgorithm.Mean, kernelSize, k, 1.4, NormalizationMode.SmartEndpointPreserve).Sharpened,
            1 => FilterHelper.ApplyUnsharpMask(src, BlurAlgorithm.Gaussian, kernelSize, k, 1.4, NormalizationMode.SmartEndpointPreserve).Sharpened,
            2 => FilterHelper.ApplySharpenConvolution(src, NormalizationMode.SmartEndpointPreserve).Result,
            3 => FilterHelper.ApplySobel(src, useSqrt, threshold).GxImage,
            4 => FilterHelper.ApplySobel(src, useSqrt, threshold).GyImage,
            5 => FilterHelper.ApplySobel(src, useSqrt, threshold).GxyImage,
            6 => FilterHelper.ApplyPrewitt(src, useSqrt, threshold),
            7 => FilterHelper.ApplyRobertsCross(src, useSqrt, threshold),
            _ => FilterHelper.ApplyCompass(src, CompassMatrixType.Compass, threshold).EdgeImage
        };
    }

    private void SaveOutput(FastBitmap? fb, string tag)
    {
        if (fb is null)
        {
            MessageBox.Show($"Kaydedilecek Algoritma {tag} sonucu bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using Bitmap bmp = fb.ToBitmap();
        ImageHelper.SaveImageDialog(bmp, $"hafta7_odev3_algoritma_{tag.ToLowerInvariant()}.png");
    }
}
