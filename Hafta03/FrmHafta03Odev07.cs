using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta03;

public sealed class FrmHafta03Odev07 : Form
{
    private FastBitmap? _sourceFast;
    private Point? _pivotPoint;
    private bool _showPivotCross;

    private readonly TextBox _txtAngle;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbRotated;
    private readonly Label _lblPivot;
    private readonly Label _lblInfo;

    public FrmHafta03Odev07()
    {
        Text = "Hafta 3 — Ödev 7: Tıklanan Nokta Etrafında Açı ile Döndürme";
        Size = new Size(1200, 740);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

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

        _txtAngle = new TextBox
        {
            Text = "45",
            Width = 68,
            Font = ModernTheme.FontMono,
            TextAlign = HorizontalAlignment.Center,
            Margin = new Padding(0, 5, 10, 4)
        };

        var btnDondur = ModernTheme.CreateButton("Döndür", ModernButtonVariant.Primary, width: 96);
        btnDondur.Click += (_, _) => ApplyRotation();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetAll();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 86);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbRotated.Image, "hafta03_odev07_dondurme.png", this);

        _lblPivot = new Label
        {
            Text = "Döndürme Merkezi (x0, y0): -",
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            AutoSize = true,
            Padding = new Padding(12, 9, 4, 4)
        };

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Açı (Derece):"));
        flowTop.Controls.Add(_txtAngle);
        flowTop.Controls.Add(btnDondur);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);
        flowTop.Controls.Add(_lblPivot);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "TIKLANAN NOKTA ETRAFINDA AÇI İLE DÖNDÜRME (+ İŞARETİ DÖNDÜRME SONRASI KALKAR)");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Döndürme Merkezini Tıklayın)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Döndürülmüş Sonuç", _pbRotated));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, soldaki resim üzerinde döndürme merkezine (x0, y0) tıklayın, açıyı girip 'Döndür'e basın.");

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

        _sourceFast = FastBitmap.FromBitmap(loaded);
        _pivotPoint = new Point(_sourceFast.Width / 2, _sourceFast.Height / 2);
        _showPivotCross = true;
        _lblPivot.Text = $"Merkez: ({_pivotPoint.Value.X}, {_pivotPoint.Value.Y})";

        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbRotated, _sourceFast.ToBitmap());
        _pbOriginal.Invalidate();
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        _pivotPoint = pt.Value;
        _showPivotCross = true;
        _lblPivot.Text = $"Merkez: ({pt.Value.X}, {pt.Value.Y})";
        _pbOriginal.Invalidate();
        _lblInfo.Text = $"Döndürme merkezi ({pt.Value.X}, {pt.Value.Y}) olarak işaretlendi. Açıyı girip 'Döndür'e basın.";
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (!_showPivotCross || _pivotPoint is null || _pbOriginal.Image is null) return;

        PointF sp = ImageHelper.ImageToPictureBoxPoint(_pbOriginal, _pivotPoint.Value);
        using var outerPen = new Pen(Color.Black, 3.5F);
        using var innerPen = new Pen(Color.FromArgb(239, 68, 68), 2F);

        e.Graphics.DrawLine(outerPen, sp.X - 9, sp.Y, sp.X + 9, sp.Y);
        e.Graphics.DrawLine(outerPen, sp.X, sp.Y - 9, sp.X, sp.Y + 9);
        e.Graphics.DrawLine(innerPen, sp.X - 9, sp.Y, sp.X + 9, sp.Y);
        e.Graphics.DrawLine(innerPen, sp.X, sp.Y - 9, sp.X, sp.Y + 9);
    }

    private void ApplyRotation()
    {
        if (_sourceFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!double.TryParse(_txtAngle.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double angleDeg))
        {
            MessageBox.Show(this, "Lütfen geçerli bir açı değeri girin.", "Hatalı Açı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Point pivot = _pivotPoint ?? new Point(_sourceFast.Width / 2, _sourceFast.Height / 2);
        double rad = angleDeg * Math.PI / 180.0;
        double cosA = Math.Cos(rad);
        double sinA = Math.Sin(rad);

        int w = _sourceFast.Width;
        int h = _sourceFast.Height;
        var dst = new FastBitmap(w, h);
        dst.Fill(18, 22, 32);

        // Ters haritalama ile döndürme (boşluksuz + Bilinear)
        for (int y = 0; y < h; y++)
        {
            double dy = y - pivot.Y;
            for (int x = 0; x < w; x++)
            {
                double dx = x - pivot.X;
                double srcX = dx * cosA + dy * sinA + pivot.X;
                double srcY = -dx * sinA + dy * cosA + pivot.Y;

                if (GeometryHelper.SampleBilinear(_sourceFast, srcX, srcY, out byte r, out byte g, out byte b))
                {
                    dst.SetPixel(x, y, r, g, b);
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbRotated, dst.ToBitmap());

        // İster gereği döndürme gerçekleştikten sonra '+' işareti ekrandan kalkar
        _showPivotCross = false;
        _pbOriginal.Invalidate();

        _lblInfo.Text = $"({pivot.X}, {pivot.Y}) merkezi etrafında {angleDeg:0.##}° döndürme uygulandı (+ işareti kaldırıldı).";
    }

    private void ResetAll()
    {
        _txtAngle.Text = "0";
        _showPivotCross = false;
        _pbOriginal.Invalidate();
        if (_sourceFast is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbRotated, _sourceFast.ToBitmap());
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbRotated, null);
    }
}
