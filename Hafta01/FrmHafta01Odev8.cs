using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev8 : Form
{
    private static readonly int[] BitDepths = [8, 7, 6, 5, 4, 3, 2, 1];
    private static readonly int[] Slide71Sizes = [256, 64, 16, 4, 2];

    private Bitmap? _originalImage;
    private Bitmap? _grayImage;

    private readonly TabControl _tabControl;
    private readonly PictureBox[] _grayBoxes = new PictureBox[8];
    private readonly PictureBox[] _rgbBoxes = new PictureBox[8];
    private readonly PictureBox _pbSlide71Original;
    private readonly PictureBox _pbSlide71Result;
    private readonly Label _lblSlide71ResultTitle;
    private readonly ComboBox _cmbSaveBit;
    private readonly Label _lblInfo;
    private int _currentSlide71Size = 64;

    public FrmHafta01Odev8()
    {
        Text = "Hafta 1 — Ödev 8: Bit Derinliği (8–1 Bit) Gri & Renkli RGB ve Çözünürlük Denemesi";
        Size = new Size(1280, 800);
        MinimumSize = new Size(980, 640);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbSlide71Original = ModernTheme.CreateImageBox();
        _pbSlide71Result = ModernTheme.CreateImageBox();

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
        btnYukle.Click += (_, _) => LoadAndProcessAll();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 86);
        btnSifirla.Margin = new Padding(0, 2, 16, 2);
        btnSifirla.Click += (_, _) => ClearAll();

        var lblSaveBit = ModernTheme.CreateFieldLabel("Kaydedilecek Bit Derinliği (Sekme 1/2):");

        _cmbSaveBit = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 155,
            Margin = new Padding(0, 5, 10, 4)
        };
        foreach (int bits in BitDepths)
        {
            int levels = 1 << bits;
            _cmbSaveBit.Items.Add($"m={bits} bit (G={levels})");
        }
        _cmbSaveBit.SelectedIndex = 4;

        var btnKaydet = ModernTheme.CreateButton("Aktif Sekme Çıktısını Kaydet", ModernButtonVariant.Secondary, width: 200);
        btnKaydet.Click += (_, _) => SaveActiveOutput();

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(lblSaveBit);
        flowControls.Controls.Add(_cmbSaveBit);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "GÖRÜNTÜ VE KAYIT KONTROLLERİ");

        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 8)
        };

        // Sekme 1: Gri-Ton Bit Derinliği
        var tabGray = new TabPage("1) Gri-Ton Bit Derinliği (8 Bit → 1 Bit)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };
        tabGray.Controls.Add(Build2x4Grid(_grayBoxes, isRgb: false));

        // Sekme 2: Renkli RGB Bit Derinliği
        var tabRgb = new TabPage("2) Renkli RGB Bit Derinliği (8 Bit → 1 Bit)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };
        tabRgb.Controls.Add(Build2x4Grid(_rgbBoxes, isRgb: true));

        // Sekme 3: Slayt Sayfa 71 Kod Denemesi
        var tabSlide71 = new TabPage("3) Slayt Sayfa 71 Kod Denemesi (256, 64, 16, 4, 2)")
        {
            Padding = new Padding(10),
            BackColor = ModernTheme.Background
        };

        var slideLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        slideLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        slideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var pnlSizeButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(2, 2, 2, 10),
            BackColor = Color.Transparent
        };

        var lblSlideDesc = ModernTheme.CreateFieldLabel("new Bitmap(resim, boyut, boyut) Boyut Seçimi:");
        lblSlideDesc.Font = ModernTheme.FontCaption;
        lblSlideDesc.ForeColor = ModernTheme.TextPrimary;
        pnlSizeButtons.Controls.Add(lblSlideDesc);

        foreach (int sz in Slide71Sizes)
        {
            int targetSize = sz;
            var btnSize = ModernTheme.CreateButton($"{targetSize} × {targetSize}", ModernButtonVariant.Secondary, width: 92, height: 32);
            btnSize.Click += (_, _) => ApplySlide71Resize(targetSize);
            pnlSizeButtons.Controls.Add(btnSize);
        }

        var splitSlide = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            BackColor = ModernTheme.Background
        };

        splitSlide.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbSlide71Original));
        splitSlide.Panel2.Controls.Add(ModernTheme.CreateImageCard(
            "new Bitmap(resim, 64, 64) Sonucu",
            _pbSlide71Result,
            out _lblSlide71ResultTitle));

        slideLayout.Controls.Add(pnlSizeButtons, 0, 0);
        slideLayout.Controls.Add(splitSlide, 0, 1);
        tabSlide71.Controls.Add(slideLayout);

        _tabControl.TabPages.Add(tabGray);
        _tabControl.TabPages.Add(tabRgb);
        _tabControl.TabPages.Add(tabSlide71);

        _lblInfo = ModernTheme.CreateStatusLabel("Lütfen 'Resim Yükle' butonuna tıklayın; 8 bit → 1 bit gri/renkli ızgaralar ve Sayfa 71 çözünürlük denemesi hazırlanacaktır.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Shown += (_, _) => splitSlide.SplitterDistance = splitSlide.Width / 2;
        FormClosed += (_, _) => ClearAll();
    }

    private static TableLayoutPanel Build2x4Grid(PictureBox[] boxes, bool isRgb)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            BackColor = Color.Transparent
        };

        for (int c = 0; c < 4; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        for (int r = 0; r < 2; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        for (int i = 0; i < BitDepths.Length; i++)
        {
            int bits = BitDepths[i];
            int levels = 1 << bits;
            string caption = isRgb
                ? $"m={bits} bit · G={levels}/kanal (RGB)"
                : $"m={bits} bit · G={levels} renk";

            var pb = ModernTheme.CreateImageBox();
            boxes[i] = pb;

            ModernCard card = ModernTheme.CreateImageCard(caption, pb);
            card.Padding = new Padding(8);
            card.Margin = new Padding(4);

            grid.Controls.Add(card, i % 4, i / 4);
        }

        return grid;
    }

    private void LoadAndProcessAll()
    {
        Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        Cursor = Cursors.WaitCursor;
        try
        {
            _originalImage?.Dispose();
            _grayImage?.Dispose();

            _originalImage = loaded;
            _grayImage = ImageHelper.ToGrayscale(_originalImage);

            for (int i = 0; i < BitDepths.Length; i++)
            {
                int levels = 1 << BitDepths[i];
                ImageHelper.SetPictureBoxImage(_grayBoxes[i], QuantizeImageChannels(_grayImage, levels));
                ImageHelper.SetPictureBoxImage(_rgbBoxes[i], QuantizeImageChannels(_originalImage, levels));
            }

            ImageHelper.SetPictureBoxImage(_pbSlide71Original, ImageHelper.CloneAs32bppArgb(_originalImage));
            ApplySlide71Resize(_currentSlide71Size);

            _lblInfo.Text = $"Yüklü Görüntü: {_originalImage.Width} × {_originalImage.Height} px  ·  Gri-Ton (8–1 bit), Renkli RGB (8–1 bit) ve Sayfa 71 görünümü oluşturuldu.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void ApplySlide71Resize(int targetSize)
    {
        _currentSlide71Size = targetSize;
        _lblSlide71ResultTitle.Text = $"new Bitmap(resim, {targetSize}, {targetSize}) Sonucu";

        if (_originalImage is null) return;

        var resized = new Bitmap(_originalImage, targetSize, targetSize);
        ImageHelper.SetPictureBoxImage(_pbSlide71Result, resized);
    }

    private static Bitmap QuantizeImageChannels(Bitmap source, int levels)
    {
        if (levels >= 256)
        {
            return ImageHelper.CloneAs32bppArgb(source);
        }

        byte[] lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            int levelIndex = (v * levels) / 256;
            int mapped = (int)Math.Round(levelIndex * 255.0 / (levels - 1));
            lut[v] = (byte)ImageHelper.Clamp(mapped);
        }

        int width = source.Width;
        int height = source.Height;
        var rect = new Rectangle(0, 0, width, height);
        var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);

        BitmapData srcData = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData dstData = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            int stride = srcData.Stride;
            int totalBytes = stride * height;
            byte[] srcBytes = new byte[totalBytes];
            byte[] dstBytes = new byte[totalBytes];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, totalBytes);

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int idx = row + (x * 4);
                    dstBytes[idx] = lut[srcBytes[idx]];
                    dstBytes[idx + 1] = lut[srcBytes[idx + 1]];
                    dstBytes[idx + 2] = lut[srcBytes[idx + 2]];
                    dstBytes[idx + 3] = srcBytes[idx + 3];
                }
            }

            Marshal.Copy(dstBytes, 0, dstData.Scan0, totalBytes);
        }
        finally
        {
            source.UnlockBits(srcData);
            result.UnlockBits(dstData);
        }

        return result;
    }

    private void SaveActiveOutput()
    {
        if (_tabControl.SelectedIndex == 2)
        {
            ImageHelper.SaveImageDialog(_pbSlide71Result.Image, $"hafta01_odev8_boyut_{_currentSlide71Size}x{_currentSlide71Size}.png", this);
            return;
        }

        int idx = _cmbSaveBit.SelectedIndex;
        int bits = BitDepths[idx];
        if (_tabControl.SelectedIndex == 0)
        {
            ImageHelper.SaveImageDialog(_grayBoxes[idx].Image, $"hafta01_odev8_gri_{bits}bit.png", this);
        }
        else
        {
            ImageHelper.SaveImageDialog(_rgbBoxes[idx].Image, $"hafta01_odev8_rgb_{bits}bit.png", this);
        }
    }

    private void ClearAll()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        _grayImage?.Dispose();
        _grayImage = null;

        for (int i = 0; i < BitDepths.Length; i++)
        {
            ImageHelper.SetPictureBoxImage(_grayBoxes[i], null);
            ImageHelper.SetPictureBoxImage(_rgbBoxes[i], null);
        }

        ImageHelper.SetPictureBoxImage(_pbSlide71Original, null);
        ImageHelper.SetPictureBoxImage(_pbSlide71Result, null);
        _lblInfo.Text = "Görüntüler temizlendi. Yeni bir görüntü yükleyebilirsiniz.";
    }
}
