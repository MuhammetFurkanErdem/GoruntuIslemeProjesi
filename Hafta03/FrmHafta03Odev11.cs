using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev11 : Form
{
    private FastBitmap? _originalFast;
    private FastBitmap? _currentFast;
    private int _stepCounter;

    private readonly NumericUpDown _nudShiftPixels;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbRotated;
    private readonly Label _lblInfo;

    public FrmHafta03Odev11()
    {
        Text = "Hafta 3 — Ödev 11: Açı Olmadan 3 Adımlı Kaydırma (Shear) ile Döndürme";
        Size = new Size(1220, 740);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbRotated = ModernTheme.CreateImageBox();

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18, 14, 18, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _nudShiftPixels = new NumericUpDown
        {
            Minimum = 5,
            Maximum = 400,
            Value = 50,
            Increment = 10,
            Width = 76,
            Font = ModernTheme.FontMono,
            Margin = new Padding(0, 5, 14, 4)
        };

        var btnCw = ModernTheme.CreateButton("↻ Saat Yönünde Döndür", ModernButtonVariant.Primary, width: 180);
        btnCw.Click += (_, _) => ApplyTrigonometricFreeShearRotation(clockwise: true);

        var btnCcw = ModernTheme.CreateButton("↺ Saat Yönü Tersinde Döndür", ModernButtonVariant.Accent, width: 215);
        btnCcw.Click += (_, _) => ApplyTrigonometricFreeShearRotation(clockwise: false);

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetImage();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 86);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbRotated.Image, "hafta03_odev11_shear_dondurme.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Kaydırma Piksel Miktarı:"));
        flowTop.Controls.Add(_nudShiftPixels);
        flowTop.Controls.Add(btnCw);
        flowTop.Controls.Add(btnCcw);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "SİN / COS / TAN OLMADAN 3 ADIMLI KAYDIRMA (SHEAR) İLE DÖNDÜRME — t = ±Δpx/H, β = 2t/(1+t²)");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("3 Adımlı Kaydırma ile Döndürülmüş Sonuç", _pbRotated));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, kaydırma piksel miktarını belirleyin (varsayılan 50 px) ve Saat Yönü / Tersi butonlarıyla döndürün.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(split, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        Shown += (_, _) => { if (split.Width > 100) split.SplitterDistance = split.Width / 2; };
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _originalFast.ToBitmap());
        ResetImage();
    }

    private void ResetImage()
    {
        if (_originalFast is null) return;
        _currentFast = _originalFast.Clone();
        _stepCounter = 0;
        ImageHelper.SetPictureBoxImage(_pbRotated, _currentFast.ToBitmap());
        _lblInfo.Text = $"Orijinal görüntü yüklendi ({_originalFast.Width}×{_originalFast.Height}). Sin/Cos/Tan olmadan kaydırmaya hazır.";
    }

    /// <summary>
    /// Hiçbir trigonometrik fonksiyon (Sin, Cos, Tan) kullanmadan rasyonel 3 adımlı kaydırma (X-Shear → Y-Shear → X-Shear) ile döndürme.
    /// t = ±shiftPx / H  =>  α = -t,  β = 2t / (1 + t²),  α = -t  (determinant = 1, tam dikey dönüşüm).
    /// </summary>
    private void ApplyTrigonometricFreeShearRotation(bool clockwise)
    {
        if (_currentFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        double shiftPx = (double)_nudShiftPixels.Value;
        double refDim = Math.Max(64.0, Math.Min(_currentFast.Width, _currentFast.Height));
        double t = shiftPx / refDim;
        if (!clockwise) t = -t;

        // Saf cebirsel 3-shear katsayıları (Sin/Cos/Tan KULLANILMAZ)
        double alpha = -t;
        double beta = (2.0 * t) / (1.0 + t * t);

        // 3 ardışık kaydırma adımı (X → Y → X)
        FastBitmap step1 = ShearHorizontal(_currentFast, alpha);
        FastBitmap step2 = ShearVertical(step1, beta);
        FastBitmap step3 = ShearHorizontal(step2, alpha);

        _currentFast = step3;
        _stepCounter += clockwise ? 1 : -1;

        ImageHelper.SetPictureBoxImage(_pbRotated, _currentFast.ToBitmap());
        string dir = clockwise ? "Saat Yönü (CW)" : "Saat Yönü Tersi (CCW)";
        _lblInfo.Text = $"{dir} · Kaydırma: {shiftPx:0} px (α={alpha:0.###}, β={beta:0.###}) · Toplam Adım: {_stepCounter} · Boyut: {_currentFast.Width}×{_currentFast.Height}";
    }

    private static FastBitmap ShearHorizontal(FastBitmap src, double shearX)
    {
        int w = src.Width;
        int h = src.Height;
        double cy = (h - 1) / 2.0;

        int pad = (int)Math.Ceiling(Math.Abs(shearX) * cy);
        int dstW = Math.Clamp(w + pad * 2, 1, 3200);
        int dstH = h;
        double srcCx = (w - 1) / 2.0;
        double dstCx = (dstW - 1) / 2.0;

        var dst = new FastBitmap(dstW, dstH);
        dst.Fill(18, 22, 32);

        for (int y = 0; y < dstH; y++)
        {
            double dy = y - cy;
            double shift = shearX * dy;
            for (int x = 0; x < dstW; x++)
            {
                double sx = (x - dstCx) - shift + srcCx;
                if (GeometryHelper.SampleBilinear(src, sx, y, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(x, y, r, g, b);
                }
            }
        }
        return dst;
    }

    private static FastBitmap ShearVertical(FastBitmap src, double shearY)
    {
        int w = src.Width;
        int h = src.Height;
        double cx = (w - 1) / 2.0;

        int pad = (int)Math.Ceiling(Math.Abs(shearY) * cx);
        int dstW = w;
        int dstH = Math.Clamp(h + pad * 2, 1, 3200);
        double srcCy = (h - 1) / 2.0;
        double dstCy = (dstH - 1) / 2.0;

        var dst = new FastBitmap(dstW, dstH);
        dst.Fill(18, 22, 32);

        for (int y = 0; y < dstH; y++)
        {
            for (int x = 0; x < dstW; x++)
            {
                double dx = x - cx;
                double sy = (y - dstCy) - (shearY * dx) + srcCy;
                if (GeometryHelper.SampleBilinear(src, x, sy, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(x, y, r, g, b);
                }
            }
        }
        return dst;
    }

    private void DisposeImages()
    {
        _originalFast = null;
        _currentFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbRotated, null);
    }
}
