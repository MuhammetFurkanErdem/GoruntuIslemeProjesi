using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev04 : Form
{
    private FastBitmap? _sourceFast;
    private readonly ComboBox _cmbPresetScale;
    private readonly NumericUpDown _nudScale;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbForwardAlias;
    private readonly PictureBox _pbBilinearClean;
    private readonly Label _lblInfo;
    private bool _syncing;

    private static readonly decimal[] Presets = [1.25m, 1.50m, 2.00m, 2.50m, 3.00m, 4.00m];

    public FrmHafta03Odev04()
    {
        Text = "Hafta 3 — Ödev 4: İstenen Oranlarda Büyütme ve Alias Çözümü";
        Size = new Size(1300, 760);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbForwardAlias = ModernTheme.CreateImageBox();
        _pbBilinearClean = ModernTheme.CreateImageBox();

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 14, 16, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _cmbPresetScale = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 92, Margin = new Padding(0, 5, 10, 4) };
        foreach (decimal p in Presets) _cmbPresetScale.Items.Add($"{p:0.##}x");
        _cmbPresetScale.SelectedIndex = 2; // 2x

        _nudScale = new NumericUpDown
        {
            DecimalPlaces = 2,
            Increment = 0.25m,
            Minimum = 1.05m,
            Maximum = 6.00m,
            Value = 2.00m,
            Width = 76,
            Margin = new Padding(0, 5, 12, 4)
        };

        _cmbPresetScale.SelectedIndexChanged += (_, _) =>
        {
            if (_syncing || _cmbPresetScale.SelectedIndex < 0) return;
            _syncing = true;
            _nudScale.Value = Presets[_cmbPresetScale.SelectedIndex];
            _syncing = false;
            ApplyZoom();
        };
        _nudScale.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            ApplyZoom();
        };

        var btnUygula = ModernTheme.CreateButton("Büyüt", ModernButtonVariant.Primary, width: 88);
        btnUygula.Click += (_, _) => ApplyZoom();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => { _nudScale.Value = 2.00m; ApplyZoom(); };

        var btnKaydet = ModernTheme.CreateButton("Bilinear Sonucu Kaydet", ModernButtonVariant.Secondary, width: 170);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbBilinearClean.Image, $"hafta03_odev04_buyutme_{_nudScale.Value:0.##}x.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Hazır Oran:"));
        flowTop.Controls.Add(_cmbPresetScale);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Özel Oran:"));
        flowTop.Controls.Add(_nudScale);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "ORANLI BÜYÜTME: İLERİ HARİTALAMA (ALİAS BOŞLUKLARI) VS TERS HARİTALAMA + BİLİNEAR");

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("1) İleri Haritalama (Alias Boşluklu)", _pbForwardAlias), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2) Ters Haritalama + Bilinear İnterpolasyon (Alias Giderilmiş)", _pbBilinearClean), 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Küçük bir resim yükleyip büyütme oranını seçin; ileri haritalamadaki alias boşluklarını ve Bilinear çözümünü karşılaştırın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        if (_sourceFast is null) return;

        double scale = (double)_nudScale.Value;
        int srcW = _sourceFast.Width;
        int srcH = _sourceFast.Height;
        int dstW = Math.Clamp((int)Math.Round(srcW * scale), 1, 4096);
        int dstH = Math.Clamp((int)Math.Round(srcH * scale), 1, 4096);

        // 1) İleri Haritalama: siyah alias boşlukları görünür
        var forwardDst = new FastBitmap(dstW, dstH);
        forwardDst.Fill(0, 0, 0);
        long filledCount = 0;

        for (int sy = 0; sy < srcH; sy++)
        {
            int dy = (int)Math.Round(sy * scale);
            if (dy < 0 || dy >= dstH) continue;

            for (int sx = 0; sx < srcW; sx++)
            {
                int dx = (int)Math.Round(sx * scale);
                if (dx < 0 || dx >= dstW) continue;

                _sourceFast.GetPixel(sx, sy, out byte r, out byte g, out byte b, out byte a);
                forwardDst.SetPixel(dx, dy, r, g, b, a);
                filledCount++;
            }
        }

        // 2) Ters Haritalama + Bilinear İnterpolasyon
        var cleanDst = new FastBitmap(dstW, dstH);
        double invScaleX = (srcW - 1.0) / Math.Max(1.0, dstW - 1.0);
        double invScaleY = (srcH - 1.0) / Math.Max(1.0, dstH - 1.0);

        for (int dy = 0; dy < dstH; dy++)
        {
            double sy = dy * invScaleY;
            for (int dx = 0; dx < dstW; dx++)
            {
                double sx = dx * invScaleX;
                if (GeometryHelper.SampleBilinear(_sourceFast, sx, sy, out byte r, out byte g, out byte b))
                {
                    cleanDst.SetPixel(dx, dy, r, g, b);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbForwardAlias, forwardDst.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbBilinearClean, cleanDst.ToBitmap());

        long totalDst = (long)dstW * dstH;
        long holes = Math.Max(0, totalDst - filledCount);
        _lblInfo.Text = $"Orijinal: {srcW}×{srcH}  →  Yeni: {dstW}×{dstH} ({scale:0.##}x)  ·  İleri Haritalama Boş Piksel: ~{holes:N0}  ·  Bilinear: 0 boşluk";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbForwardAlias, null);
        ImageHelper.SetPictureBoxImage(_pbBilinearClean, null);
    }
}
