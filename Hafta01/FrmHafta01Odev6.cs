using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev6 : Form
{
    private Bitmap? _originalImage;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbRedGray;
    private readonly PictureBox _pbGreenGray;
    private readonly PictureBox _pbBlueGray;
    private readonly ComboBox _cmbSaveTarget;
    private readonly Label _lblInfo;

    public FrmHafta01Odev6()
    {
        Text = "Hafta 1 — Ödev 6: RGB Bantlarının Gri Ton Gösterimi (RRR, GGG, BBB)";
        Size = new Size(1160, 760);
        MinimumSize = new Size(880, 600);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbRedGray = ModernTheme.CreateImageBox();
        _pbGreenGray = ModernTheme.CreateImageBox();
        _pbBlueGray = ModernTheme.CreateImageBox();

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
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadAndProcess();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 86);
        btnSifirla.Margin = new Padding(0, 2, 16, 2);
        btnSifirla.Click += (_, _) => ClearImages();

        var lblSave = ModernTheme.CreateFieldLabel("Kaydedilecek Bant:");

        _cmbSaveTarget = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 205,
            Margin = new Padding(0, 5, 10, 4)
        };
        _cmbSaveTarget.Items.AddRange(new object[]
        {
            "Kırmızı Bandın Gri-Tonu (R,R,R)",
            "Yeşil Bandın Gri-Tonu (G,G,G)",
            "Mavi Bandın Gri-Tonu (B,B,B)"
        });
        _cmbSaveTarget.SelectedIndex = 0;

        var btnKaydet = ModernTheme.CreateButton("Seçili Bandı Kaydet", ModernButtonVariant.Secondary, width: 150);
        btnKaydet.Click += (_, _) => SaveSelectedBand();

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(lblSave);
        flowControls.Controls.Add(_cmbSaveTarget);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "RGB BANTLARI GRİ-TON İŞLEMLERİ");

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Doğal RGB Görüntü (R, G, B)", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Kırmızı Bandın Gri-Ton Görüntüsü (R, R, R)", _pbRedGray), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Yeşil Bandın Gri-Ton Görüntüsü (G, G, G)", _pbGreenGray), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Mavi Bandın Gri-Ton Görüntüsü (B, B, B)", _pbBlueGray), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Doğal renkli bir görüntü yükleyin; R, G ve B kanallarının gri-ton gösterimleri otomatik oluşturulacaktır.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => ClearImages();
    }

    private void LoadAndProcess()
    {
        Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalImage?.Dispose();
        _originalImage = loaded;

        (Bitmap redGray, Bitmap greenGray, Bitmap blueGray) = ExtractGrayscaleRgbBands(_originalImage);

        ImageHelper.SetPictureBoxImage(_pbOriginal, ImageHelper.CloneAs32bppArgb(_originalImage));
        ImageHelper.SetPictureBoxImage(_pbRedGray, redGray);
        ImageHelper.SetPictureBoxImage(_pbGreenGray, greenGray);
        ImageHelper.SetPictureBoxImage(_pbBlueGray, blueGray);

        _lblInfo.Text = $"Yüklü Görüntü: {_originalImage.Width} × {_originalImage.Height} px  ·  (R,R,R), (G,G,G) ve (B,B,B) gri-ton bantları oluşturuldu.";
    }

    private static (Bitmap RedGray, Bitmap GreenGray, Bitmap BlueGray) ExtractGrayscaleRgbBands(Bitmap source)
    {
        int width = source.Width;
        int height = source.Height;
        var rect = new Rectangle(0, 0, width, height);

        var rGrayBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var gGrayBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var bGrayBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);

        BitmapData srcData = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData rData = rGrayBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        BitmapData gData = gGrayBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        BitmapData bData = bGrayBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            int stride = srcData.Stride;
            int totalBytes = stride * height;
            byte[] srcBytes = new byte[totalBytes];
            byte[] rBytes = new byte[totalBytes];
            byte[] gBytes = new byte[totalBytes];
            byte[] bBytes = new byte[totalBytes];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, totalBytes);

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int idx = row + (x * 4);
                    byte b = srcBytes[idx];
                    byte g = srcBytes[idx + 1];
                    byte r = srcBytes[idx + 2];
                    byte a = srcBytes[idx + 3];

                    rBytes[idx] = r;
                    rBytes[idx + 1] = r;
                    rBytes[idx + 2] = r;
                    rBytes[idx + 3] = a;

                    gBytes[idx] = g;
                    gBytes[idx + 1] = g;
                    gBytes[idx + 2] = g;
                    gBytes[idx + 3] = a;

                    bBytes[idx] = b;
                    bBytes[idx + 1] = b;
                    bBytes[idx + 2] = b;
                    bBytes[idx + 3] = a;
                }
            }

            Marshal.Copy(rBytes, 0, rData.Scan0, totalBytes);
            Marshal.Copy(gBytes, 0, gData.Scan0, totalBytes);
            Marshal.Copy(bBytes, 0, bData.Scan0, totalBytes);
        }
        finally
        {
            source.UnlockBits(srcData);
            rGrayBmp.UnlockBits(rData);
            gGrayBmp.UnlockBits(gData);
            bGrayBmp.UnlockBits(bData);
        }

        return (rGrayBmp, gGrayBmp, bGrayBmp);
    }

    private void SaveSelectedBand()
    {
        (Image? target, string name) = _cmbSaveTarget.SelectedIndex switch
        {
            0 => (_pbRedGray.Image, "hafta01_odev6_R_gri.png"),
            1 => (_pbGreenGray.Image, "hafta01_odev6_G_gri.png"),
            _ => (_pbBlueGray.Image, "hafta01_odev6_B_gri.png")
        };

        ImageHelper.SaveImageDialog(target, name, this);
    }

    private void ClearImages()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbRedGray, null);
        ImageHelper.SetPictureBoxImage(_pbGreenGray, null);
        ImageHelper.SetPictureBoxImage(_pbBlueGray, null);
        _lblInfo.Text = "Görüntüler temizlendi. Yeni bir görüntü yükleyebilirsiniz.";
    }
}
