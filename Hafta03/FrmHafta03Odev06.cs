using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev06 : Form
{
    private FastBitmap? _sourceFast;
    private readonly TrackBar _trkPercent;
    private readonly NumericUpDown _nudPercent;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbNearest;
    private readonly PictureBox _pbAreaAvg;
    private readonly Label _lblNearestTitle;
    private readonly Label _lblAreaTitle;
    private readonly Label _lblInfo;
    private bool _syncing;

    public FrmHafta03Odev06()
    {
        Text = "Hafta 3 — Ödev 6: İstenen Yüzde Oranında Küçültme (%10 – %99)";
        Size = new Size(1300, 760);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbNearest = ModernTheme.CreateImageBox();
        _pbAreaAvg = ModernTheme.CreateImageBox();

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _trkPercent = new TrackBar { Minimum = 10, Maximum = 99, Value = 50, TickFrequency = 10, Width = 170, AutoSize = false, Height = 30, Margin = new Padding(0, 4, 6, 0) };
        _nudPercent = new NumericUpDown { Minimum = 10, Maximum = 99, Value = 50, Width = 64, Margin = new Padding(0, 5, 10, 4) };

        _trkPercent.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            _nudPercent.Value = _trkPercent.Value;
            _syncing = false;
            ApplyDownscale();
        };
        _nudPercent.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            _trkPercent.Value = (int)_nudPercent.Value;
            _syncing = false;
            ApplyDownscale();
        };

        var btn70 = ModernTheme.CreateButton("%70", ModernButtonVariant.Secondary, width: 58);
        btn70.Click += (_, _) => _nudPercent.Value = 70;
        var btn50 = ModernTheme.CreateButton("%50", ModernButtonVariant.Secondary, width: 58);
        btn50.Click += (_, _) => _nudPercent.Value = 50;
        var btn30 = ModernTheme.CreateButton("%30", ModernButtonVariant.Secondary, width: 58);
        btn30.Click += (_, _) => _nudPercent.Value = 30;

        var btnKaydet = ModernTheme.CreateButton("Alan Ortalamalı Kaydet", ModernButtonVariant.Secondary, width: 165);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbAreaAvg.Image, $"hafta03_odev06_kucultme_yuzde{_nudPercent.Value}.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Küçültme Oranı (%):"));
        flowTop.Controls.Add(_trkPercent);
        flowTop.Controls.Add(_nudPercent);
        flowTop.Controls.Add(btn70);
        flowTop.Controls.Add(btn50);
        flowTop.Controls.Add(btn30);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "YÜZDE ORANLI KÜÇÜLTME (EN YAKIN PİKSEL VS ALAN ORTALAMALI İNTERPOLASYON)");

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("1) En Yakın Piksel (Nearest)", _pbNearest, out _lblNearestTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2) Alan Ortalamalı / Bilinear", _pbAreaAvg, out _lblAreaTitle), 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyip yüzde oranını (%10–%99) seçerek iki küçültme yöntemini karşılaştırın.");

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
        ApplyDownscale();
    }

    private void ApplyDownscale()
    {
        if (_sourceFast is null) return;

        int pct = (int)_nudPercent.Value;
        int srcW = _sourceFast.Width;
        int srcH = _sourceFast.Height;
        int dstW = Math.Max(1, (int)Math.Round(srcW * pct / 100.0));
        int dstH = Math.Max(1, (int)Math.Round(srcH * pct / 100.0));

        double scaleX = srcW / (double)dstW;
        double scaleY = srcH / (double)dstH;

        // 1) En Yakın Piksel (Nearest Neighbor)
        var nearestDst = new FastBitmap(dstW, dstH);
        for (int dy = 0; dy < dstH; dy++)
        {
            int sy = Math.Clamp((int)Math.Floor((dy + 0.5) * scaleY), 0, srcH - 1);
            for (int dx = 0; dx < dstW; dx++)
            {
                int sx = Math.Clamp((int)Math.Floor((dx + 0.5) * scaleX), 0, srcW - 1);
                _sourceFast.GetPixel(sx, sy, out byte r, out byte g, out byte b, out byte a);
                nearestDst.SetPixel(dx, dy, r, g, b, a);
            }
        }

        // 2) Alan Ortalamalı (Box Area Averaging) + Bilinear yumuşatma
        var areaDst = new FastBitmap(dstW, dstH);
        for (int dy = 0; dy < dstH; dy++)
        {
            double y0 = dy * scaleY;
            double y1 = Math.Min(srcH, (dy + 1) * scaleY);
            int syStart = (int)Math.Floor(y0);
            int syEnd = Math.Min(srcH - 1, (int)Math.Ceiling(y1) - 1);

            for (int dx = 0; dx < dstW; dx++)
            {
                double x0 = dx * scaleX;
                double x1 = Math.Min(srcW, (dx + 1) * scaleX);
                int sxStart = (int)Math.Floor(x0);
                int sxEnd = Math.Min(srcW - 1, (int)Math.Ceiling(x1) - 1);

                double sumR = 0, sumG = 0, sumB = 0, weightSum = 0;

                for (int sy = syStart; sy <= syEnd; sy++)
                {
                    double wy = Math.Min(y1, sy + 1.0) - Math.Max(y0, sy);
                    if (wy <= 0) continue;

                    for (int sx = sxStart; sx <= sxEnd; sx++)
                    {
                        double wx = Math.Min(x1, sx + 1.0) - Math.Max(x0, sx);
                        if (wx <= 0) continue;

                        double w = wx * wy;
                        _sourceFast.GetPixel(sx, sy, out byte r, out byte g, out byte b);
                        sumR += r * w;
                        sumG += g * w;
                        sumB += b * w;
                        weightSum += w;
                    }
                }

                if (weightSum > 0)
                {
                    areaDst.SetPixel(
                        dx,
                        dy,
                        (byte)ImageHelper.Clamp((int)Math.Round(sumR / weightSum)),
                        (byte)ImageHelper.Clamp((int)Math.Round(sumG / weightSum)),
                        (byte)ImageHelper.Clamp((int)Math.Round(sumB / weightSum)));
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbNearest, nearestDst.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAreaAvg, areaDst.ToBitmap());

        _lblNearestTitle.Text = $"1) En Yakın Piksel ({dstW} × {dstH})";
        _lblAreaTitle.Text = $"2) Alan Ortalamalı İnterpolasyon ({dstW} × {dstH})";
        _lblInfo.Text = $"Orijinal: {srcW}×{srcH}  →  %{pct} Küçültme: {dstW}×{dstH} piksel";
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbNearest, null);
        ImageHelper.SetPictureBoxImage(_pbAreaAvg, null);
    }
}
