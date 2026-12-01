using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev5 : Form
{
    private Bitmap? _originalImage;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbRed;
    private readonly PictureBox _pbGreen;
    private readonly PictureBox _pbBlue;
    private readonly ComboBox _cmbSaveTarget;
    private readonly Label _lblInfo;

    public FrmHafta01Odev5()
    {
        Text = "Hafta 1 — Ödev 5: RGB Yapay Renklendirme Bantları (R00, 0G0, 00B)";
        Size = new Size(1160, 760);
        MinimumSize = new Size(880, 600);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbRed = ModernTheme.CreateImageBox();
        _pbGreen = ModernTheme.CreateImageBox();
        _pbBlue = ModernTheme.CreateImageBox();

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
            Width = 175,
            Margin = new Padding(0, 5, 10, 4)
        };
        _cmbSaveTarget.Items.AddRange(new object[]
        {
            "Kırmızı Bant (R00)",
            "Yeşil Bant (0G0)",
            "Mavi Bant (00B)"
        });
        _cmbSaveTarget.SelectedIndex = 0;

        var btnKaydet = ModernTheme.CreateButton("Seçili Bandı Kaydet", ModernButtonVariant.Secondary, width: 150);
        btnKaydet.Click += (_, _) => SaveSelectedBand();

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(lblSave);
        flowControls.Controls.Add(_cmbSaveTarget);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "RGB YAPAY RENKLENDİRME İŞLEMLERİ");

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

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Doğal RGB (R, G, B)", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Kırmızı Yapay Renklendirme (R, 0, 0) — R00", _pbRed), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Yeşil Yapay Renklendirme (0, G, 0) — 0G0", _pbGreen), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Mavi Yapay Renklendirme (0, 0, B) — 00B", _pbBlue), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Doğal renkli bir görüntü yükleyin; R00, 0G0 ve 00B yapay renk bantları otomatik hesaplanacaktır.");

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

        (Bitmap redBmp, Bitmap greenBmp, Bitmap blueBmp) = ExtractArtificialRgbBands(_originalImage);

        ImageHelper.SetPictureBoxImage(_pbOriginal, ImageHelper.CloneAs32bppArgb(_originalImage));
        ImageHelper.SetPictureBoxImage(_pbRed, redBmp);
        ImageHelper.SetPictureBoxImage(_pbGreen, greenBmp);
        ImageHelper.SetPictureBoxImage(_pbBlue, blueBmp);

        _lblInfo.Text = $"Yüklü Görüntü: {_originalImage.Width} × {_originalImage.Height} px  ·  R00 (R,0,0), 0G0 (0,G,0) ve 00B (0,0,B) bantları oluşturuldu.";
    }

    private static (Bitmap Red, Bitmap Green, Bitmap Blue) ExtractArtificialRgbBands(Bitmap source)
    {
        int width = source.Width;
        int height = source.Height;
        var rect = new Rectangle(0, 0, width, height);

        var redBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var greenBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var blueBmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);

        BitmapData srcData = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData rData = redBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        BitmapData gData = greenBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        BitmapData bData = blueBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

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

                    rBytes[idx] = 0;
                    rBytes[idx + 1] = 0;
                    rBytes[idx + 2] = r;
                    rBytes[idx + 3] = a;

                    gBytes[idx] = 0;
                    gBytes[idx + 1] = g;
                    gBytes[idx + 2] = 0;
                    gBytes[idx + 3] = a;

                    bBytes[idx] = b;
                    bBytes[idx + 1] = 0;
                    bBytes[idx + 2] = 0;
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
            redBmp.UnlockBits(rData);
            greenBmp.UnlockBits(gData);
            blueBmp.UnlockBits(bData);
        }

        return (redBmp, greenBmp, blueBmp);
    }

    private void SaveSelectedBand()
    {
        (Image? target, string name) = _cmbSaveTarget.SelectedIndex switch
        {
            0 => (_pbRed.Image, "hafta01_odev5_R00.png"),
            1 => (_pbGreen.Image, "hafta01_odev5_0G0.png"),
            _ => (_pbBlue.Image, "hafta01_odev5_00B.png")
        };

        ImageHelper.SaveImageDialog(target, name, this);
    }

    private void ClearImages()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbRed, null);
        ImageHelper.SetPictureBoxImage(_pbGreen, null);
        ImageHelper.SetPictureBoxImage(_pbBlue, null);
        _lblInfo.Text = "Görüntüler temizlendi. Yeni bir görüntü yükleyebilirsiniz.";
    }
}
