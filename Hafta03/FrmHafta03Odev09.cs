using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev09 : Form
{
    private FastBitmap? _sourceFast;
    private FastBitmap? _nearestFast;
    private FastBitmap? _bilinearFast;
    private Point? _inspectCenter;

    private readonly ComboBox _cmbFactor;
    private readonly PictureBox _pbNearest;
    private readonly PictureBox _pbBilinear;
    private readonly PictureBox _pbZoomNearest;
    private readonly PictureBox _pbZoomBilinear;
    private readonly Label _lblInfo;

    public FrmHafta03Odev09()
    {
        Text = "Hafta 3 — Ödev 9: Büyütme Karşılaştırması (Piksel Değiştirme vs Piksel İnterpolasyonu)";
        Size = new Size(1260, 800);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbNearest = ModernTheme.CreateImageBox();
        _pbBilinear = ModernTheme.CreateImageBox();
        _pbZoomNearest = ModernTheme.CreateImageBox();
        _pbZoomBilinear = ModernTheme.CreateImageBox();

        _pbNearest.Cursor = Cursors.Cross;
        _pbBilinear.Cursor = Cursors.Cross;
        _pbNearest.MouseDown += (s, e) => OnInspectClick((PictureBox)s!, e);
        _pbBilinear.MouseDown += (s, e) => OnInspectClick((PictureBox)s!, e);
        _pbNearest.Paint += PbMain_Paint;
        _pbBilinear.Paint += PbMain_Paint;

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        _cmbFactor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 84, Margin = new Padding(0, 5, 12, 4) };
        _cmbFactor.Items.AddRange(new object[] { "2x", "3x", "4x", "5x" });
        _cmbFactor.SelectedIndex = 1; // 3x
        _cmbFactor.SelectedIndexChanged += (_, _) => RunComparison();

        var btnSaveNearest = ModernTheme.CreateButton("Nearest Kaydet", ModernButtonVariant.Secondary, width: 125);
        btnSaveNearest.Click += (_, _) => ImageHelper.SaveImageDialog(_pbNearest.Image, "hafta03_odev09_nearest.png", this);

        var btnSaveBilinear = ModernTheme.CreateButton("Bilinear Kaydet", ModernButtonVariant.Secondary, width: 125);
        btnSaveBilinear.Click += (_, _) => ImageHelper.SaveImageDialog(_pbBilinear.Image, "hafta03_odev09_bilinear.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Büyütme Katsayısı:"));
        flowTop.Controls.Add(_cmbFactor);
        flowTop.Controls.Add(btnSaveNearest);
        flowTop.Controls.Add(btnSaveBilinear);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "PİKSEL DEĞİŞTİRME (NEAREST) VS PİKSEL İNTERPOLASYONU (BİLİNEAR) — 4× KENAR YAKINLAŞTIRMA İÇİN RESME TIKLAYIN");

        // Üst: iki büyük karşılaştırma, Alt: 4x yakınlaştırılmış detay kutucukları
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1) Piksel Değiştirme (Nearest Neighbor) — Detay için tıklayın", _pbNearest), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2) Piksel İnterpolasyonu (Bilinear) — Detay için tıklayın", _pbBilinear), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("4× Yakınlaştırılmış Kenar Bölgesi (Nearest Neighbor)", _pbZoomNearest), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("4× Yakınlaştırılmış Kenar Bölgesi (Bilinear)", _pbZoomBilinear), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin, büyütme katsayısını seçin ve herhangi bir kenar bölgesine tıklayarak 4× yakınlaştırılmış farkı inceleyin.");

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
        RunComparison();
    }

    private void RunComparison()
    {
        if (_sourceFast is null) return;

        int factor = _cmbFactor.SelectedIndex + 2; // 2, 3, 4, 5
        int srcW = _sourceFast.Width;
        int srcH = _sourceFast.Height;
        int dstW = Math.Min(3600, srcW * factor);
        int dstH = Math.Min(3600, srcH * factor);

        double invX = (srcW - 1.0) / Math.Max(1.0, dstW - 1.0);
        double invY = (srcH - 1.0) / Math.Max(1.0, dstH - 1.0);

        var nearest = new FastBitmap(dstW, dstH);
        var bilinear = new FastBitmap(dstW, dstH);

        for (int dy = 0; dy < dstH; dy++)
        {
            double sy = dy * invY;
            int nsy = Math.Clamp((int)Math.Round(sy), 0, srcH - 1);

            for (int dx = 0; dx < dstW; dx++)
            {
                double sx = dx * invX;
                int nsx = Math.Clamp((int)Math.Round(sx), 0, srcW - 1);

                // Nearest Neighbor
                _sourceFast.GetPixel(nsx, nsy, out byte nr, out byte ng, out byte nb);
                nearest.SetPixel(dx, dy, nr, ng, nb);

                // Bilinear İnterpolasyon
                if (GeometryHelper.SampleBilinear(_sourceFast, sx, sy, out byte br, out byte bg, out byte bb))
                {
                    bilinear.SetPixel(dx, dy, br, bg, bb);
                }
            }
        }

        _nearestFast = nearest;
        _bilinearFast = bilinear;
        _inspectCenter = new Point(dstW / 2, dstH / 2);

        ImageHelper.SetPictureBoxImage(_pbNearest, _nearestFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbBilinear, _bilinearFast.ToBitmap());
        UpdateZoomPatches();

        _lblInfo.Text = $"Orijinal: {srcW}×{srcH}  →  {factor}× Büyütme: {dstW}×{dstH}  ·  4× yakınlaştırma merkezi: ({_inspectCenter.Value.X}, {_inspectCenter.Value.Y})";
    }

    private void OnInspectClick(PictureBox pb, MouseEventArgs e)
    {
        if (_nearestFast is null || _bilinearFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(pb, e.Location);
        if (pt is null) return;

        _inspectCenter = pt.Value;
        UpdateZoomPatches();
        _pbNearest.Invalidate();
        _pbBilinear.Invalidate();
        _lblInfo.Text = $"4× Yakınlaştırma Bölgesi Güncellendi: Merkez ({pt.Value.X}, {pt.Value.Y})";
    }

    private void PbMain_Paint(object? sender, PaintEventArgs e)
    {
        var pb = (PictureBox)sender!;
        if (_inspectCenter is null || pb.Image is null) return;

        const int halfPatch = 32;
        Point c = _inspectCenter.Value;
        PointF tl = ImageHelper.ImageToPictureBoxPoint(pb, new PointF(c.X - halfPatch, c.Y - halfPatch));
        PointF br = ImageHelper.ImageToPictureBoxPoint(pb, new PointF(c.X + halfPatch, c.Y + halfPatch));

        using var pen = new Pen(Color.FromArgb(250, 204, 21), 2F) { DashStyle = DashStyle.Dash };
        e.Graphics.DrawRectangle(pen, tl.X, tl.Y, Math.Max(4, br.X - tl.X), Math.Max(4, br.Y - tl.Y));
    }

    private void UpdateZoomPatches()
    {
        if (_nearestFast is null || _bilinearFast is null || _inspectCenter is null) return;

        ImageHelper.SetPictureBoxImage(_pbZoomNearest, Extract4xZoomPatch(_nearestFast, _inspectCenter.Value));
        ImageHelper.SetPictureBoxImage(_pbZoomBilinear, Extract4xZoomPatch(_bilinearFast, _inspectCenter.Value));
    }

    private static Bitmap Extract4xZoomPatch(FastBitmap src, Point center)
    {
        const int patchSize = 64;
        const int zoom = 4;
        int startX = Math.Clamp(center.X - patchSize / 2, 0, Math.Max(0, src.Width - patchSize));
        int startY = Math.Clamp(center.Y - patchSize / 2, 0, Math.Max(0, src.Height - patchSize));
        int pw = Math.Min(patchSize, src.Width - startX);
        int ph = Math.Min(patchSize, src.Height - startY);

        var zoomed = new FastBitmap(Math.Max(1, pw * zoom), Math.Max(1, ph * zoom));
        for (int y = 0; y < ph; y++)
        {
            for (int x = 0; x < pw; x++)
            {
                src.GetPixel(startX + x, startY + y, out byte r, out byte g, out byte b);
                for (int zy = 0; zy < zoom; zy++)
                {
                    for (int zx = 0; zx < zoom; zx++)
                    {
                        zoomed.SetPixel(x * zoom + zx, y * zoom + zy, r, g, b);
                    }
                }
            }
        }
        return zoomed.ToBitmap();
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        _nearestFast = null;
        _bilinearFast = null;
        ImageHelper.SetPictureBoxImage(_pbNearest, null);
        ImageHelper.SetPictureBoxImage(_pbBilinear, null);
        ImageHelper.SetPictureBoxImage(_pbZoomNearest, null);
        ImageHelper.SetPictureBoxImage(_pbZoomBilinear, null);
    }
}
