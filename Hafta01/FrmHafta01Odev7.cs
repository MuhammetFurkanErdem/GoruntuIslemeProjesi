using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev7 : Form
{
    private sealed record BandOrder(string Label, string Code, int OutR, int OutG, int OutB)
    {
        public override string ToString() => Label;
    }

    private static readonly BandOrder[] AllOrders =
    [
        new("Doğal (1-2-3): (R, G, B)", "1-2-3_RGB", 0, 1, 2),
        new("Yapay (2-1-3): (G, R, B)", "2-1-3_GRB", 1, 0, 2),
        new("Yapay (1-3-2): (R, B, G)", "1-3-2_RBG", 0, 2, 1),
        new("Yapay (2-3-1): (G, B, R)", "2-3-1_GBR", 1, 2, 0),
        new("Yapay (3-1-2): (B, R, G)", "3-1-2_BRG", 2, 0, 1),
        new("Yapay (3-2-1): (B, G, R)", "3-2-1_BGR", 2, 1, 0)
    ];

    private Bitmap? _originalImage;
    private readonly PictureBox _pb123;
    private readonly PictureBox _pb213;
    private readonly PictureBox _pb132;
    private readonly PictureBox _pb231;
    private readonly PictureBox _pbCustom;
    private readonly Label _lblCustomTitle;
    private readonly ComboBox _cmbCustomOrder;
    private readonly Label _lblInfo;

    public FrmHafta01Odev7()
    {
        Text = "Hafta 1 — Ödev 7: RGB Bant Sıralaması Değiştirme / Yapay Renklendirme";
        Size = new Size(1260, 780);
        MinimumSize = new Size(960, 620);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pb123 = ModernTheme.CreateImageBox();
        _pb213 = ModernTheme.CreateImageBox();
        _pb132 = ModernTheme.CreateImageBox();
        _pb231 = ModernTheme.CreateImageBox();
        _pbCustom = ModernTheme.CreateImageBox();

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

        var lblPerm = ModernTheme.CreateFieldLabel("Özel Permütasyon / Kayıt Seçimi:");

        _cmbCustomOrder = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 225,
            Margin = new Padding(0, 5, 10, 4)
        };
        foreach (BandOrder order in AllOrders)
        {
            _cmbCustomOrder.Items.Add(order);
        }
        _cmbCustomOrder.SelectedIndex = 4;
        _cmbCustomOrder.SelectedIndexChanged += (_, _) => UpdateCustomPreview();

        var btnKaydet = ModernTheme.CreateButton("Seçili Önizlemeyi Kaydet", ModernButtonVariant.Secondary, width: 180);
        btnKaydet.Click += (_, _) =>
        {
            var selected = (BandOrder)_cmbCustomOrder.SelectedItem!;
            ImageHelper.SaveImageDialog(_pbCustom.Image, $"hafta01_odev7_{selected.Code}.png", this);
        };

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(lblPerm);
        flowControls.Controls.Add(_cmbCustomOrder);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "BANT SIRALAMASI (KANAL PERMÜTASYONU) AYARLARI");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = ModernTheme.Background
        };

        var grid2x2 = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        grid2x2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid2x2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid2x2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid2x2.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid2x2.Controls.Add(ModernTheme.CreateImageCard("Doğal (1-2-3): (R, G, B)", _pb123), 0, 0);
        grid2x2.Controls.Add(ModernTheme.CreateImageCard("Yapay (2-1-3): (G, R, B)", _pb213), 1, 0);
        grid2x2.Controls.Add(ModernTheme.CreateImageCard("Yapay (1-3-2): (R, B, G)", _pb132), 0, 1);
        grid2x2.Controls.Add(ModernTheme.CreateImageCard("Yapay (2-3-1): (G, B, R)", _pb231), 1, 1);

        ModernCard customCard = ModernTheme.CreateImageCard(
            $"Özel Permütasyon — {AllOrders[4].Label}",
            _pbCustom,
            out _lblCustomTitle);

        split.Panel1.Controls.Add(grid2x2);
        split.Panel2.Controls.Add(customCard);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin; 4 temel kanal sıralaması (1-2-3, 2-1-3, 1-3-2, 2-3-1) ve seçili özel permütasyon otomatik üretilecektir.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(split, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Shown += (_, _) => split.SplitterDistance = (int)(split.Width * 0.66);
        FormClosed += (_, _) => ClearImages();
    }

    private void LoadAndProcess()
    {
        Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalImage?.Dispose();
        _originalImage = loaded;

        ImageHelper.SetPictureBoxImage(_pb123, PermuteChannels(_originalImage, AllOrders[0]));
        ImageHelper.SetPictureBoxImage(_pb213, PermuteChannels(_originalImage, AllOrders[1]));
        ImageHelper.SetPictureBoxImage(_pb132, PermuteChannels(_originalImage, AllOrders[2]));
        ImageHelper.SetPictureBoxImage(_pb231, PermuteChannels(_originalImage, AllOrders[3]));

        UpdateCustomPreview();

        _lblInfo.Text = $"Yüklü Görüntü: {_originalImage.Width} × {_originalImage.Height} px  ·  Tüm temel RGB bant sıralamaları oluşturuldu.";
    }

    private void UpdateCustomPreview()
    {
        var selected = (BandOrder)_cmbCustomOrder.SelectedItem!;
        _lblCustomTitle.Text = $"Özel Permütasyon — {selected.Label}";

        if (_originalImage is null) return;
        ImageHelper.SetPictureBoxImage(_pbCustom, PermuteChannels(_originalImage, selected));
    }

    private static Bitmap PermuteChannels(Bitmap source, BandOrder order)
    {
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

            Span<byte> rgb = stackalloc byte[3];

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int idx = row + (x * 4);
                    rgb[2] = srcBytes[idx];
                    rgb[1] = srcBytes[idx + 1];
                    rgb[0] = srcBytes[idx + 2];
                    byte a = srcBytes[idx + 3];

                    dstBytes[idx] = rgb[order.OutB];
                    dstBytes[idx + 1] = rgb[order.OutG];
                    dstBytes[idx + 2] = rgb[order.OutR];
                    dstBytes[idx + 3] = a;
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

    private void ClearImages()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        ImageHelper.SetPictureBoxImage(_pb123, null);
        ImageHelper.SetPictureBoxImage(_pb213, null);
        ImageHelper.SetPictureBoxImage(_pb132, null);
        ImageHelper.SetPictureBoxImage(_pb231, null);
        ImageHelper.SetPictureBoxImage(_pbCustom, null);
        _lblInfo.Text = "Görüntüler temizlendi. Yeni bir görüntü yükleyebilirsiniz.";
    }
}
