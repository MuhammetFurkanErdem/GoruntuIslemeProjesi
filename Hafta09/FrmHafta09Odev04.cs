using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 4: Değişken Işıkta Bant Üzerindeki Ürünleri 2 Renkli (Siyah-Beyaz) Ayırma (W9 Slayt 61).
/// Boş gölgeli bant + ürünlü sahne → Arka plan çıkarma + Morfolojik temizleme + Otsu/Manuel eşikleme → YSA'ya hazır 0/255 çıktı.
/// </summary>
public sealed class FrmHafta09Odev04 : Form
{
    private FastBitmap? _emptyBelt;
    private FastBitmap? _productBelt;
    private FastBitmap? _binaryOut;

    private readonly PictureBox _pbEmpty = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbProduct = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbDiff = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbBinary = ModernTheme.CreateImageBox();

    private readonly CheckBox _chkOtsu;
    private readonly TrackBar _tbThreshold;
    private readonly Label _lblThreshold;
    private readonly NumericUpDown _nudMorphIter;
    private readonly Label _lblBinaryTitle;
    private readonly Label _lblStatus;

    public FrmHafta09Odev04()
    {
        Text = "Hafta 9 - Ödev 4: Gölgeli Bant Üzerindeki Ürünü 2 Renkli (YSA) Ayırma";
        MinimumSize = new Size(1160, 720);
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
        var btnLoadEmpty = ModernTheme.CreateButton("1. Boş Gölgeli Bant", ModernButtonVariant.Primary);
        var btnLoadProd = ModernTheme.CreateButton("2. Ürünlü Bant (Kaşık vb.)", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Gölgeli Kaşık Sahnesi Üret", ModernButtonVariant.Secondary);
        var btnRun = ModernTheme.CreateButton("Ürünü 2 Renkli Ayır", ModernButtonVariant.Accent);
        var btnSave = ModernTheme.CreateButton("YSA Çıktısını Kaydet", ModernButtonVariant.Secondary);

        _chkOtsu = new CheckBox { Text = "Otsu Otomatik Eşik", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 6, 2) };
        _tbThreshold = new TrackBar { Minimum = 5, Maximum = 180, Value = 28, TickFrequency = 15, Width = 135, Enabled = false, Margin = new Padding(0, 2, 4, 0) };
        _lblThreshold = new Label { Text = "Eşik: Oto", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 8, 2) };
        _nudMorphIter = new NumericUpDown { Minimum = 0, Maximum = 5, Value = 2, Width = 48, Margin = new Padding(0, 6, 8, 2) };

        topFlow.Controls.AddRange(new Control[]
        {
            btnLoadEmpty, btnLoadProd, btnSample,
            _chkOtsu, _tbThreshold, _lblThreshold,
            ModernTheme.CreateFieldLabel("Morfoloji:"), _nudMorphIter,
            btnRun, btnSave
        });

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Boş Gölgeli Bant / Kağıt (Referans Arka Plan)", _pbEmpty), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Ürünlü Bant Görüntüsü (Aynı Gölge Altında)", _pbProduct), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. Arka Plan Çıkarma |Ürünlü - Boş|", _pbDiff), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4. YSA İçin Saf 2 Renkli Çıktı (0 Siyah / 255 Beyaz)", _pbBinary, out _lblBinaryTitle), 1, 1);

        _lblStatus = ModernTheme.CreateStatusLabel("Boş gölgeli bant ve ürünlü bant görüntüsü yükleyin veya 'Örnek Gölgeli Kaşık Sahnesi Üret' ile YSA'ya hazır 2 renkli çıktıyı görün.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 9 · Ödev 4 — Değişken Işıkta Bant Üzerindeki Ürünü 2 Renkli Ayırma"), 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        _chkOtsu.CheckedChanged += (_, _) =>
        {
            _tbThreshold.Enabled = !_chkOtsu.Checked;
            if (_emptyBelt is not null && _productBelt is not null) ProcessBelt();
        };
        _tbThreshold.Scroll += (_, _) =>
        {
            _lblThreshold.Text = $"Eşik: {_tbThreshold.Value}";
            if (!_chkOtsu.Checked && _emptyBelt is not null && _productBelt is not null) ProcessBelt();
        };

        btnLoadEmpty.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _emptyBelt = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbEmpty, _emptyBelt.ToBitmap());
            if (_productBelt is not null) ProcessBelt();
        };
        btnLoadProd.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _productBelt = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbProduct, _productBelt.ToBitmap());
            if (_emptyBelt is not null) ProcessBelt();
        };
        btnSample.Click += (_, _) => GenerateShadowedSpoonSample();
        btnRun.Click += (_, _) => ProcessBelt();
        btnSave.Click += (_, _) =>
        {
            if (_binaryOut is null) return;
            using Bitmap bmp = _binaryOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta9_odev4_ysa_2renk.png", this);
        };

        FormClosed += (_, _) =>
        {
            _pbEmpty.Image?.Dispose();
            _pbProduct.Image?.Dispose();
            _pbDiff.Image?.Dispose();
            _pbBinary.Image?.Dispose();
        };
    }

    private void GenerateShadowedSpoonSample()
    {
        const int w = 440, h = 290;
        var emptyFb = new FastBitmap(w, h);
        // Yan mum ışığı altında soldan sağa güçlü gölge geçişli kağıt/bant
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double distLight = Math.Sqrt(Math.Pow(x - 420.0, 2) + Math.Pow(y - 60.0, 2)) / 500.0;
                double lum = 232.0 * Math.Exp(-1.35 * distLight) + 28.0;
                byte r = (byte)ImageHelper.Clamp((int)(lum * 1.04));
                byte g = (byte)ImageHelper.Clamp((int)(lum * 0.96));
                byte b = (byte)ImageHelper.Clamp((int)(lum * 0.84));
                emptyFb.SetPixel(x, y, r, g, b);
            }
        }

        // Aynı gölgeli zemin üzerine metalik kaşık ekle
        using Bitmap prodBmp = emptyFb.ToBitmap();
        using (var g = Graphics.FromImage(prodBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Kaşık sapı ve haznesi (hafif açılı, metalik parlak-koyu geçişli)
            g.TranslateTransform(225, 150);
            g.RotateTransform(-24F);
            using var metalBrush = new LinearGradientBrush(new Rectangle(-130, -32, 260, 64), Color.FromArgb(62, 68, 76), Color.FromArgb(148, 156, 168), 35F);
            g.FillRectangle(metalBrush, -115, -8, 150, 16);
            g.FillEllipse(metalBrush, 25, -28, 92, 56);
            g.DrawEllipse(new Pen(Color.FromArgb(35, 40, 48), 2), 25, -28, 92, 56);
        }

        _emptyBelt = emptyFb;
        _productBelt = FastBitmap.FromBitmap(prodBmp);
        ImageHelper.SetPictureBoxImage(_pbEmpty, _emptyBelt.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbProduct, _productBelt.ToBitmap());
        ProcessBelt();
    }

    private void ProcessBelt()
    {
        if (_emptyBelt is null || _productBelt is null)
        {
            MessageBox.Show("Lütfen boş bant ve ürünlü bant görüntülerini yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _productBelt.Width, h = _productBelt.Height;
        FastBitmap bgAligned = MorphologyHelper.ResizeBilinear(_emptyBelt, w, h);

        var diff = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                _productBelt.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                bgAligned.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                // Kanal farklarının maksimumu + ortalama ile renk/parlaklık değişimini yakala
                int d = Math.Max(Math.Abs(r1 - r2), Math.Max(Math.Abs(g1 - g2), Math.Abs(b1 - b2)));
                byte v = (byte)ImageHelper.Clamp(d);
                diff.SetPixel(x, y, v, v, v);
            }
        }

        ImageHelper.SetPictureBoxImage(_pbDiff, diff.ToBitmap());

        int thresh = _chkOtsu.Checked ? Math.Max(14, MorphologyHelper.ComputeOtsuThreshold(diff)) : _tbThreshold.Value;
        _tbThreshold.Value = Math.Clamp(thresh, _tbThreshold.Minimum, _tbThreshold.Maximum);
        _lblThreshold.Text = _chkOtsu.Checked ? $"Eşik: {thresh} (Otsu)" : $"Eşik: {thresh}";

        FastBitmap bin = MorphologyHelper.Binarize(diff, thresh, invert: false);
        int iter = (int)_nudMorphIter.Value;
        if (iter > 0)
        {
            bin = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Opening, StructuringElement.Square3x3, 128, iter);
            bin = MorphologyHelper.ApplyMorphology(bin, MorphOperation.Closing, StructuringElement.Square3x3, 128, iter);
        }

        _binaryOut = bin;
        ImageHelper.SetPictureBoxImage(_pbBinary, bin.ToBitmap());

        int fgCount = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bin.GetPixel(x, y, out byte v, out _, out _);
                if (v >= 128) fgCount++;
            }

        _lblBinaryTitle.Text = $"4. YSA İçin Saf 2 Renkli Çıktı (0/255) · Eşik={thresh}";
        _lblStatus.Text = $"Gölge tamamen elendi. Ürün alanı: {fgCount:N0} beyaz piksel (%{fgCount * 100.0 / (w * h):0.1}), geri kalanı saf siyah (0).";
    }
}
