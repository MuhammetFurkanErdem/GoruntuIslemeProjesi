using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev12 : Form
{
    private FastBitmap? _sourceFast;
    private readonly TabControl _tabControl;
    private readonly NumericUpDown _nudAngle;

    // Sekme A: İleri döndürme alias vs 8/9 komşu doldurma
    private readonly PictureBox _pbAliasRaw;
    private readonly PictureBox _pbAliasFilled;

    // Sekme B: Köşeden (0,0) açılı 3-shear dışa taşmadan döndürme
    private readonly PictureBox _pbCornerOrig;
    private readonly PictureBox _pbCornerStep1;
    private readonly PictureBox _pbCornerStep2;
    private readonly PictureBox _pbCornerFinal;

    private readonly Label _lblInfo;

    public FrmHafta03Odev12()
    {
        Text = "Hafta 3 — Ödev 12: Alias Boşluk Doldurma & Köşeden Açılı Kayıpsız Döndürme";
        Size = new Size(1280, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbAliasRaw = ModernTheme.CreateImageBox();
        _pbAliasFilled = ModernTheme.CreateImageBox();
        _pbCornerOrig = ModernTheme.CreateImageBox();
        _pbCornerStep1 = ModernTheme.CreateImageBox();
        _pbCornerStep2 = ModernTheme.CreateImageBox();
        _pbCornerFinal = ModernTheme.CreateImageBox();
        _tabControl = new TabControl { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 6) };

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

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _nudAngle = new NumericUpDown
        {
            Minimum = -180,
            Maximum = 180,
            Value = 35,
            Increment = 5,
            Width = 76,
            Font = ModernTheme.FontMono,
            Margin = new Padding(0, 5, 12, 4)
        };

        var btnUygula = ModernTheme.CreateButton("Döndür & İşle", ModernButtonVariant.Primary, width: 120);
        btnUygula.Click += (_, _) => RunBothTabs();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => { _nudAngle.Value = 35; RunBothTabs(); };

        var btnKaydet = ModernTheme.CreateButton("Aktif Sonucu Kaydet", ModernButtonVariant.Secondary, width: 155);
        btnKaydet.Click += (_, _) =>
        {
            Image? img = _tabControl.SelectedIndex == 0 ? _pbAliasFilled.Image : _pbCornerFinal.Image;
            string name = _tabControl.SelectedIndex == 0 ? "hafta03_odev12a_alias_doldurulmus.png" : "hafta03_odev12b_koseden_dondurme.png";
            ImageHelper.SaveImageDialog(img, name, this);
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Döndürme Açısı (θ°):"));
        flowTop.Controls.Add(_nudAngle);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "ALİAS KOMŞU DOLDURMA (SEKME A)  &  KÖŞEDEN (0,0) 3-SHEAR KAYIPSIZ DÖNDÜRME (SEKME B)");

        // Sekme A
        var tabA = new TabPage("Sekme A: Alias Boşluklarını 8/9 Komşu Ortalamasıyla Doldurma")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };
        var gridA = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridA.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridA.Controls.Add(ModernTheme.CreateImageCard("1) Ham İleri Geometrik Döndürme (Alias Boşluklu)", _pbAliasRaw), 0, 0);
        gridA.Controls.Add(ModernTheme.CreateImageCard("2) 3×3 (8/9 Komşu) Ortalamasıyla Doldurulmuş Sonuç", _pbAliasFilled), 1, 0);
        tabA.Controls.Add(gridA);

        // Sekme B
        var tabB = new TabPage("Sekme B: Köşeden (0,0) Açılı 3-Shear Kayıpsız Döndürme")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };
        var gridB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        gridB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridB.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        gridB.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        gridB.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        gridB.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbCornerOrig), 0, 0);
        gridB.Controls.Add(ModernTheme.CreateImageCard("Adım 1: Köşeden (0,0) Yatay Kaydırma (α = -tan(θ/2))", _pbCornerStep1), 1, 0);
        gridB.Controls.Add(ModernTheme.CreateImageCard("Adım 2: Köşeden (0,0) Dikey Kaydırma (β = sin(θ))", _pbCornerStep2), 0, 1);
        gridB.Controls.Add(ModernTheme.CreateImageCard("Adım 3 (Final): Yatay Kaydırma — Köşe Kaybı Sıfır", _pbCornerFinal), 1, 1);
        tabB.Controls.Add(gridB);

        _tabControl.TabPages.Add(tabA);
        _tabControl.TabPages.Add(tabB);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin, açıyı seçip 'Döndür & İşle' butonuna tıklayın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbCornerOrig, _sourceFast.ToBitmap());
        RunBothTabs();
    }

    private void RunBothTabs()
    {
        if (_sourceFast is null) return;

        double angleDeg = (double)_nudAngle.Value;

        // --- SEKME A: İleri döndürme + bool[h, w] maskesi ile 3x3 alias doldurma ---
        (FastBitmap rawAlias, FastBitmap filledAlias, int holeCount) = RunForwardRotationAndAliasFill(_sourceFast, angleDeg);
        ImageHelper.SetPictureBoxImage(_pbAliasRaw, rawAlias.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAliasFilled, filledAlias.ToBitmap());

        // --- SEKME B: Köşeden (0,0) başlayan 3 adımlı shear (genişletilmiş ofsetli tuval) ---
        (FastBitmap s1, FastBitmap s2, FastBitmap s3) = RunCornerThreeShearLossless(_sourceFast, angleDeg);
        ImageHelper.SetPictureBoxImage(_pbCornerStep1, s1.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbCornerStep2, s2.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbCornerFinal, s3.ToBitmap());

        _lblInfo.Text = $"θ = {angleDeg:0}°  ·  Sekme A Tespit Edilen Boş Piksel (Doldurulan): {holeCount:N0}  ·  Sekme B Final Boyutu: {s3.Width}×{s3.Height} px";
    }

    private static (FastBitmap Raw, FastBitmap Filled, int Holes) RunForwardRotationAndAliasFill(FastBitmap src, double angleDeg)
    {
        int w = src.Width;
        int h = src.Height;
        double cx = (w - 1) / 2.0;
        double cy = (h - 1) / 2.0;
        double rad = angleDeg * Math.PI / 180.0;
        double cosA = Math.Cos(rad);
        double sinA = Math.Sin(rad);

        var raw = new FastBitmap(w, h);
        raw.Fill(0, 0, 0);
        var filledMask = new bool[h, w];

        for (int y = 0; y < h; y++)
        {
            double dy = y - cy;
            for (int x = 0; x < w; x++)
            {
                double dx = x - cx;
                int dstX = (int)Math.Round(dx * cosA - dy * sinA + cx);
                int dstY = (int)Math.Round(dx * sinA + dy * cosA + cy);

                if (dstX >= 0 && dstX < w && dstY >= 0 && dstY < h)
                {
                    src.GetPixel(x, y, out byte r, out byte g, out byte b);
                    raw.SetPixel(dstX, dstY, r, g, b);
                    filledMask[dstY, dstX] = true;
                }
            }
        }

        // Dolu bölge içindeki boş pikselleri 3x3 (8/9 komşu) ortalamasıyla doldur
        int holes = 0;
        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                if (!filledMask[y, x] &&
                    (filledMask[y - 1, x] || filledMask[y + 1, x] || filledMask[y, x - 1] || filledMask[y, x + 1]))
                {
                    holes++;
                }
            }
        }

        FastBitmap filled = GeometryHelper.FillAliasHoles3x3(raw, filledMask);
        return (raw, filled, holes);
    }

    /// <summary>
    /// Köşeden (0,0) başlayan 3 adımlı kaydırma (shear) döndürme:
    /// Her adımda 4 köşenin minX/maxX/minY/maxY sınırları hesaplanıp ofsetlenir; köşe kaybı oluşmaz.
    /// |θ| > 90° açılar için önce kayıpsız 90°/180° dikey çevirme uygulanır.
    /// </summary>
    private static (FastBitmap Step1, FastBitmap Step2, FastBitmap Step3) RunCornerThreeShearLossless(FastBitmap src, double angleDeg)
    {
        FastBitmap work = src;
        double normAngle = angleDeg % 360.0;
        if (normAngle > 180.0) normAngle -= 360.0;
        if (normAngle < -180.0) normAngle += 360.0;

        // tan(θ/2) tekilliğini önlemek için 90° tam dönüşleri tam piksel kopyalamayla ayır
        while (normAngle > 90.0)
        {
            work = Rotate90Cw(work);
            normAngle -= 90.0;
        }
        while (normAngle < -90.0)
        {
            work = Rotate90Ccw(work);
            normAngle += 90.0;
        }

        double rad = normAngle * Math.PI / 180.0;
        double alpha = -Math.Tan(rad / 2.0);
        double beta = Math.Sin(rad);

        FastBitmap step1 = CornerShearX(work, alpha);
        FastBitmap step2 = CornerShearY(step1, beta);
        FastBitmap step3 = CornerShearX(step2, alpha);
        return (step1, step2, step3);
    }

    private static FastBitmap CornerShearX(FastBitmap src, double alpha)
    {
        int w = src.Width;
        int h = src.Height;

        // Köşeden (0,0) formülü: x' = x + alpha * y, y' = y
        double[] xs = [0, w - 1, alpha * (h - 1), (w - 1) + alpha * (h - 1)];
        double minX = xs.Min();
        double maxX = xs.Max();

        int dstW = Math.Clamp((int)Math.Ceiling(maxX - minX) + 1, 1, 3600);
        int dstH = h;

        var dst = new FastBitmap(dstW, dstH);
        dst.Fill(18, 22, 32);

        for (int y = 0; y < dstH; y++)
        {
            double shift = alpha * y;
            for (int dx = 0; dx < dstW; dx++)
            {
                double sx = (dx + minX) - shift;
                if (GeometryHelper.SampleBilinear(src, sx, y, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(dx, y, r, g, b);
                }
            }
        }
        return dst;
    }

    private static FastBitmap CornerShearY(FastBitmap src, double beta)
    {
        int w = src.Width;
        int h = src.Height;

        // Köşeden (0,0) formülü: x' = x, y' = y + beta * x
        double[] ys = [0, h - 1, beta * (w - 1), (h - 1) + beta * (w - 1)];
        double minY = ys.Min();
        double maxY = ys.Max();

        int dstW = w;
        int dstH = Math.Clamp((int)Math.Ceiling(maxY - minY) + 1, 1, 3600);

        var dst = new FastBitmap(dstW, dstH);
        dst.Fill(18, 22, 32);

        for (int dy = 0; dy < dstH; dy++)
        {
            double wy = dy + minY;
            for (int x = 0; x < dstW; x++)
            {
                double sy = wy - (beta * x);
                if (GeometryHelper.SampleBilinear(src, x, sy, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(x, dy, r, g, b);
                }
            }
        }
        return dst;
    }

    private static FastBitmap Rotate90Cw(FastBitmap src)
    {
        var dst = new FastBitmap(src.Height, src.Width);
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                dst.SetPixel(src.Height - 1 - y, x, r, g, b);
            }
        }
        return dst;
    }

    private static FastBitmap Rotate90Ccw(FastBitmap src)
    {
        var dst = new FastBitmap(src.Height, src.Width);
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                dst.SetPixel(y, src.Width - 1 - x, r, g, b);
            }
        }
        return dst;
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbAliasRaw, null);
        ImageHelper.SetPictureBoxImage(_pbAliasFilled, null);
        ImageHelper.SetPictureBoxImage(_pbCornerOrig, null);
        ImageHelper.SetPictureBoxImage(_pbCornerStep1, null);
        ImageHelper.SetPictureBoxImage(_pbCornerStep2, null);
        ImageHelper.SetPictureBoxImage(_pbCornerFinal, null);
    }
}
