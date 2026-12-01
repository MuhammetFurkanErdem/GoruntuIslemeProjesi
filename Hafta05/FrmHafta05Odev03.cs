using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev03 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _corners = new();
    private bool _isClosed;

    private readonly ComboBox _cmbAlgo;
    private readonly ComboBox _cmbKernel;
    private readonly NumericUpDown _nudPasses;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbResult;
    private readonly Label _lblInfo;

    public FrmHafta05Odev03()
    {
        Text = "Hafta 5 — Ödev 3: Mouse ile Seçilen Reklam Alanını Buzlu Cam Sansürleme";
        Size = new Size(1220, 750);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbOriginal.Cursor = Cursors.Cross;
        _pbOriginal.MouseDown += PbOriginal_MouseDown;
        _pbOriginal.Paint += PbOriginal_Paint;

        _pbResult = ModernTheme.CreateImageBox();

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

        _cmbAlgo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100, Margin = new Padding(0, 5, 10, 4) };
        _cmbAlgo.Items.AddRange(new object[] { "Mean", "Gauss" });
        _cmbAlgo.SelectedIndex = 0;

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 78, Margin = new Padding(0, 5, 10, 4) };
        _cmbKernel.Items.AddRange(new object[] { "5×5", "7×7", "9×9", "11×11", "15×15" });
        _cmbKernel.SelectedIndex = 2; // 9x9

        _nudPasses = new NumericUpDown { Minimum = 1, Maximum = 6, Value = 3, Width = 54, Font = ModernTheme.FontMono, Margin = new Padding(0, 5, 12, 4) };

        var btnSansur = ModernTheme.CreateButton("Buzlu Cam Uygula", ModernButtonVariant.Primary, width: 145);
        btnSansur.Click += (_, _) => ApplyFrostedGlass();

        var btnTemizle = ModernTheme.CreateButton("Köşeleri Temizle", ModernButtonVariant.Secondary, width: 126);
        btnTemizle.Click += (_, _) => ClearCorners();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 84);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbResult.Image, "hafta05_odev03_buzlu_cam_sansur.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Algoritma:"));
        flowTop.Controls.Add(_cmbAlgo);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Matris:"));
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Tekrar:"));
        flowTop.Controls.Add(_nudPasses);
        flowTop.Controls.Add(btnSansur);
        flowTop.Controls.Add(btnTemizle);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "REKLAM / YAZI SANSÜRÜ — SOL TIK: KÖŞE EKLE (4+ KÖŞE) · SAĞ TIK: KAPAT & SANSÜRLE");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = ModernTheme.Background
        };
        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü (Reklam Köşelerini Tıklayın)", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("Buzlu Cam Sansürlü Sonuç", _pbResult));

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin, reklam/yazı alanının köşelerine mouse sol tıkla tıklayın ve sağ tıkla (veya 'Buzlu Cam Uygula' ile) sansürleyin.");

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
        ClearCorners();
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
    }

    private void ClearCorners()
    {
        _corners.Clear();
        _isClosed = false;
        _pbOriginal.Invalidate();
        if (_sourceFast is not null) ImageHelper.SetPictureBoxImage(_pbResult, _sourceFast.ToBitmap());
    }

    private void PbOriginal_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null) return;

        if (e.Button == MouseButtons.Right)
        {
            ApplyFrostedGlass();
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (_isClosed)
        {
            _corners.Clear();
            _isClosed = false;
        }

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbOriginal, e.Location);
        if (pt is null) return;

        _corners.Add(pt.Value);
        _pbOriginal.Invalidate();
        _lblInfo.Text = $"Seçilen köşe sayısı: {_corners.Count} (Sağ tık veya 'Buzlu Cam Uygula' ile sansürleyin).";
    }

    private void PbOriginal_Paint(object? sender, PaintEventArgs e)
    {
        if (_corners.Count == 0 || _pbOriginal.Image is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        PointF[] pts = _corners.Select(p => ImageHelper.ImageToPictureBoxPoint(_pbOriginal, p)).ToArray();

        if (pts.Length >= 2)
        {
            using var linePen = new Pen(Color.FromArgb(239, 68, 68), 2F);
            if (_isClosed && pts.Length >= 3)
            {
                using var fill = new SolidBrush(Color.FromArgb(45, 239, 68, 68));
                g.FillPolygon(fill, pts);
                g.DrawPolygon(linePen, pts);
            }
            else
            {
                g.DrawLines(linePen, pts);
            }
        }

        using var dotBrush = new SolidBrush(Color.FromArgb(239, 68, 68));
        using var dotBorder = new Pen(Color.White, 1.5F);
        foreach (PointF p in pts)
        {
            g.FillEllipse(dotBrush, p.X - 4, p.Y - 4, 8, 8);
            g.DrawEllipse(dotBorder, p.X - 4, p.Y - 4, 8, 8);
        }
    }

    private void ApplyFrostedGlass()
    {
        if (_sourceFast is null) return;
        if (_corners.Count < 3)
        {
            MessageBox.Show(this, "Sansürlenecek kapalı alan için en az 3 köşe seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _isClosed = true;
        _pbOriginal.Invalidate();

        Cursor = Cursors.WaitCursor;
        try
        {
            int k = _cmbKernel.SelectedIndex switch { 0 => 5, 1 => 7, 2 => 9, 3 => 11, _ => 15 };
            int passes = (int)_nudPasses.Value;
            BlurAlgorithm algo = _cmbAlgo.SelectedIndex == 0 ? BlurAlgorithm.Mean : BlurAlgorithm.Gaussian;

            bool[,] mask = GeometryHelper.BuildPolygonMask(_sourceFast.Width, _sourceFast.Height, _corners);

            // Çoklu geçişli yoğun buzlu cam bulanıklığı
            FastBitmap blurred = _sourceFast;
            for (int p = 0; p < passes; p++)
            {
                blurred = FilterHelper.ApplyBlur(blurred, algo, k, k / 3.0);
            }

            // Yalnızca kapalı bölge içini buzlu cam ile değiştir, dışarısını aynen koru
            FastBitmap result = _sourceFast.Clone();
            int inside = 0;
            for (int y = 0; y < result.Height; y++)
            {
                for (int x = 0; x < result.Width; x++)
                {
                    if (!mask[y, x]) continue;
                    inside++;
                    blurred.GetPixel(x, y, out byte r, out byte g, out byte b);
                    result.SetPixel(x, y, r, g, b);
                }
            }

            ImageHelper.SetPictureBoxImage(_pbResult, result.ToBitmap());
            _lblInfo.Text = $"Buzlu cam sansürü uygulandı ({algo} {k}×{k}, {passes} geçiş · Sansürlenen piksel: {inside:N0}).";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbResult, null);
    }
}
