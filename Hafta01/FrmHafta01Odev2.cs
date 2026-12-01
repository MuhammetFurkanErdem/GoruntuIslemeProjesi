using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev2 : Form
{
    private readonly NumericUpDown _nudN;
    private readonly NumericUpDown _nudR;
    private readonly RadioButton _rbOklid;
    private readonly RadioButton _rbKareMesafe;
    private readonly Button _btnOlustur;
    private readonly Button _btnSifirla;
    private readonly Button _btnKaydet;
    private readonly Label _lblBilgi;
    private readonly PictureBox _pbSonuc;

    public FrmHafta01Odev2()
    {
        Text = "Hafta 1 — Ödev 2: Değişken Boyutlu İkili Daire Matrisi";
        Size = new Size(940, 720);
        MinimumSize = new Size(720, 540);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbSonuc = ModernTheme.CreateImageBox();

        _rbOklid = new RadioButton
        {
            Text = "Öklid Mesafesi: √((i - c)² + (j - c)²) < r",
            AutoSize = true,
            Checked = true,
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(4, 6, 24, 2)
        };

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18, 16, 18, 14),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var kontrolLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };

        var rowParams = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var lblN = ModernTheme.CreateFieldLabel("Boyut (N):");
        _nudN = new NumericUpDown
        {
            Minimum = 32,
            Maximum = 2048,
            Value = 512,
            Width = 90,
            Margin = new Padding(0, 5, 16, 4)
        };

        var lblR = ModernTheme.CreateFieldLabel("Yarıçap / Eşik (r):");
        _nudR = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 2000000,
            Value = 100,
            Width = 104,
            Margin = new Padding(0, 5, 16, 4)
        };

        _btnOlustur = ModernTheme.CreateButton("Oluştur", ModernButtonVariant.Primary, width: 100);
        _btnOlustur.Click += (_, _) => GenerateBinaryCircle();

        _btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 90);
        _btnSifirla.Click += (_, _) =>
        {
            _nudN.Value = 512;
            _nudR.Value = 100;
            _rbOklid.Checked = true;
            GenerateBinaryCircle();
        };

        _btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 95);
        _btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbSonuc.Image, $"hafta01_odev2_daire_N{_nudN.Value}_r{_nudR.Value}.png", this);

        rowParams.Controls.Add(lblN);
        rowParams.Controls.Add(_nudN);
        rowParams.Controls.Add(lblR);
        rowParams.Controls.Add(_nudR);
        rowParams.Controls.Add(_btnOlustur);
        rowParams.Controls.Add(_btnSifirla);
        rowParams.Controls.Add(_btnKaydet);

        var rowFormula = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(2, 4, 0, 0),
            BackColor = Color.Transparent
        };

        _rbOklid.CheckedChanged += (_, _) =>
        {
            if (_rbOklid.Checked) GenerateBinaryCircle();
        };

        _rbKareMesafe = new RadioButton
        {
            Text = "Kare Mesafe: (i - c)² + (j - c)² < r",
            AutoSize = true,
            ForeColor = ModernTheme.TextPrimary,
            Margin = new Padding(4, 6, 8, 2)
        };
        _rbKareMesafe.CheckedChanged += (_, _) =>
        {
            if (_rbKareMesafe.Checked) GenerateBinaryCircle();
        };

        rowFormula.Controls.Add(_rbOklid);
        rowFormula.Controls.Add(_rbKareMesafe);

        kontrolLayout.Controls.Add(rowParams, 0, 0);
        kontrolLayout.Controls.Add(rowFormula, 0, 1);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(kontrolLayout, "PARAMETRELER VE MESAFE FORMÜLÜ");
        ModernCard imageCard = ModernTheme.CreateImageCard("İkili Daire Matrisi Önizleme", _pbSonuc);
        imageCard.Margin = new Padding(0, 4, 0, 8);

        _lblBilgi = ModernTheme.CreateStatusLabel();

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(imageCard, 0, 1);
        mainLayout.Controls.Add(_lblBilgi, 0, 2);

        Controls.Add(mainLayout);

        Load += (_, _) => GenerateBinaryCircle();
        FormClosed += (_, _) => ImageHelper.SetPictureBoxImage(_pbSonuc, null);
    }

    private void GenerateBinaryCircle()
    {
        int n = (int)_nudN.Value;
        double r = (double)_nudR.Value;
        bool useEuclidean = _rbOklid.Checked;
        double center = n / 2.0;

        var bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, n, n);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        long whiteCount = 0;

        try
        {
            int stride = data.Stride;
            byte[] buffer = new byte[stride * n];

            for (int i = 1; i <= n; i++)
            {
                double di = i - center;
                double di2 = di * di;
                int rowOffset = (i - 1) * stride;

                for (int j = 1; j <= n; j++)
                {
                    double dj = j - center;
                    double distSq = di2 + (dj * dj);

                    bool isInside = useEuclidean
                        ? Math.Sqrt(distSq) < r
                        : distSq < r;

                    byte val = isInside ? (byte)255 : (byte)0;
                    if (isInside) whiteCount++;

                    int idx = rowOffset + ((j - 1) * 4);
                    buffer[idx] = val;
                    buffer[idx + 1] = val;
                    buffer[idx + 2] = val;
                    buffer[idx + 3] = 255;
                }
            }

            Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        ImageHelper.SetPictureBoxImage(_pbSonuc, bmp);
        long total = (long)n * n;
        string formulaName = useEuclidean ? "Öklid Mesafesi" : "Kare Mesafe";
        _lblBilgi.Text = $"Boyut: {n} × {n}  ·  Merkez: ({center:0.#}, {center:0.#})  ·  r = {r:0}  ·  Formül: {formulaName}  ·  Beyaz Piksel: {whiteCount:N0} / {total:N0}";
    }
}
