using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev1 : Form
{
    private readonly NumericUpDown _nudN;
    private readonly Button _btnOlustur;
    private readonly Button _btnSifirla;
    private readonly Button _btnKaydet;
    private readonly Label _lblBilgi;
    private readonly PictureBox _pbSonuc;

    public FrmHafta01Odev1()
    {
        Text = "Hafta 1 — Ödev 1: Değişken Boyutlu Matris Gradyan Görüntüsü";
        Size = new Size(920, 700);
        MinimumSize = new Size(660, 520);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbSonuc = ModernTheme.CreateImageBox();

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

        var flowControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent
        };

        var lblN = ModernTheme.CreateFieldLabel("N Değeri (16 – 1024):");

        _nudN = new NumericUpDown
        {
            Minimum = 16,
            Maximum = 1024,
            Value = 255,
            Width = 92,
            Margin = new Padding(0, 5, 16, 4)
        };

        _btnOlustur = ModernTheme.CreateButton("Oluştur", ModernButtonVariant.Primary, width: 100);
        _btnOlustur.Click += (_, _) => GenerateGradient();

        _btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 90);
        _btnSifirla.Click += (_, _) =>
        {
            _nudN.Value = 255;
            GenerateGradient();
        };

        _btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 95);
        _btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbSonuc.Image, $"hafta01_odev1_gradyan_N{_nudN.Value}.png", this);

        flowControls.Controls.Add(lblN);
        flowControls.Controls.Add(_nudN);
        flowControls.Controls.Add(_btnOlustur);
        flowControls.Controls.Add(_btnSifirla);
        flowControls.Controls.Add(_btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "PARAMETRELER");
        ModernCard imageCard = ModernTheme.CreateImageCard("Gradyan Matris Önizleme", _pbSonuc);
        imageCard.Margin = new Padding(0, 4, 0, 8);

        _lblBilgi = ModernTheme.CreateStatusLabel();

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(imageCard, 0, 1);
        mainLayout.Controls.Add(_lblBilgi, 0, 2);

        Controls.Add(mainLayout);

        Load += (_, _) => GenerateGradient();
        FormClosed += (_, _) => ImageHelper.SetPictureBoxImage(_pbSonuc, null);
    }

    private void GenerateGradient()
    {
        int n = (int)_nudN.Value;
        int size = n + 1;

        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, size, size);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            int stride = data.Stride;
            byte[] buffer = new byte[stride * size];

            byte[] rowGray = new byte[size];
            for (int x = 0; x <= n; x++)
            {
                int gray = ImageHelper.Clamp((int)Math.Round(x * 255.0 / n));
                rowGray[x] = (byte)gray;
            }

            for (int y = 0; y < size; y++)
            {
                int rowOffset = y * stride;
                for (int x = 0; x < size; x++)
                {
                    byte g = rowGray[x];
                    int idx = rowOffset + (x * 4);
                    buffer[idx] = g;
                    buffer[idx + 1] = g;
                    buffer[idx + 2] = g;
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
        _lblBilgi.Text = $"Matris Boyutu: {size} × {size} piksel  ·  N = {n}  ·  Ölçekleme: Round(x × 255.0 / {n}) → [0..255]";
    }
}
