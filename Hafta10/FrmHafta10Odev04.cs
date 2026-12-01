using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta10;

/// <summary>
/// Hafta 10 — Ödev 4 (Son Ödev 3): 0. Biti Gizleyip Diğer 7 Biti Yansıtma (& 127 = 01111111).
/// Yan yana: Orijinal, Sadece 0. Bit (& 128) ve 0. Bit Hariç Diğer 7 Bit (& 127) + etkileşimli 8 bit CheckBox kontrolü.
/// </summary>
public sealed class FrmHafta10Odev04 : Form
{
    private FastBitmap? _source;
    private FastBitmap? _maskedOut;
    private bool _suppressEvents;

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbOnlyBit0 = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbSevenBits = ModernTheme.CreateImageBox();

    private readonly CheckBox[] _chkBits = new CheckBox[8];
    private readonly CheckBox _chkGrayscale;
    private readonly Label _lblMaskBinary;
    private readonly Label _lblCustomTitle;
    private readonly Label _lblStatus;

    public FrmHafta10Odev04()
    {
        Text = "Hafta 10 - Ödev 4: 0. Biti Gizleyip Diğer 7 Biti Yansıtma";
        MinimumSize = new Size(1180, 720);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Dosya & Hazır Maske Butonları
        var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Resim Üret", ModernButtonVariant.Secondary);
        var btnDefault7 = ModernTheme.CreateButton("Ödev Varsayılanı: 0. Bit Kapalı (01111111)", ModernButtonVariant.Accent);
        var btnAllOn = ModernTheme.CreateButton("Tümü Açık (255)", ModernButtonVariant.Secondary);
        var btnUpper4 = ModernTheme.CreateButton("Üst 4 Bit (240)", ModernButtonVariant.Secondary);
        var btnSave = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary);
        _chkGrayscale = new CheckBox { Text = "Gri Ton", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(8, 8, 8, 2) };

        row1.Controls.AddRange(new Control[] { btnLoad, btnSample, btnDefault7, btnAllOn, btnUpper4, _chkGrayscale, btnSave });

        // 2. 8 Adet Bit CheckBox Kontrol Şeridi (Bit 0 = MSB/128 kapalı, Bit 1..7 açık!)
        var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        for (int i = 0; i < 8; i++)
        {
            int weight = 1 << (7 - i);
            string tag = i == 0 ? $"Bit 0 (MSB · {weight})" : i == 7 ? $"Bit 7 (LSB · {weight})" : $"Bit {i} ({weight})";
            _chkBits[i] = new CheckBox
            {
                Text = tag,
                Checked = i != 0, // Varsayılan: 0. Bit kapalı, diğer 7 bit açık!
                AutoSize = true,
                Font = i == 0 ? ModernTheme.FontCaption : ModernTheme.FontBody,
                ForeColor = i == 0 ? Color.FromArgb(220, 38, 38) : ModernTheme.TextPrimary,
                Margin = new Padding(6, 7, 8, 2)
            };
            row2.Controls.Add(_chkBits[i]);
        }

        _lblMaskBinary = new Label
        {
            Text = "Maske: 01111111₂ = 127",
            AutoSize = true,
            Font = new Font("Consolas", 10.5F, FontStyle.Bold),
            ForeColor = ModernTheme.Accent,
            Margin = new Padding(12, 7, 6, 2)
        };
        row2.Controls.Add(_lblMaskBinary);

        // 3. Yan Yana 3 Görünüm
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        for (int c = 0; c < 3; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        grid.Controls.Add(ModernTheme.CreateImageCard("1. Orijinal Resim (8 Bit: 11111111 = 255)", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("2. Sadece 0. Bit Yansıtılan (& 128 = 10000000)", _pbOnlyBit0), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("3. 0. Bit Gizli, Diğer 7 Bit Yansıtılan (& 127 = 01111111)", _pbSevenBits, out _lblCustomTitle), 2, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("0. Bit (128) kapatıldığında 128–255 arası parlak pikseller 128 azalarak 0–127 aralığına katlanır; 8 CheckBox ile her kombinasyonu anlık deneyebilirsiniz.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(row1, "Hafta 10 · Ödev 4 — 0. Biti Gizleyip Diğer 7 Biti Yansıtma"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(row2, "Aktif Bit Düzlemleri (Bit 0 = MSB/128 .. Bit 7 = LSB/1)"), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        for (int i = 0; i < 8; i++)
        {
            _chkBits[i].CheckedChanged += (_, _) =>
            {
                if (!_suppressEvents) ApplyBitSelection();
            };
        }

        btnLoad.Click += (_, _) =>
        {
            using Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _source = FastBitmap.FromBitmap(bmp);
            ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
            ApplyBitSelection();
        };
        btnSample.Click += (_, _) => GenerateSample();
        btnDefault7.Click += (_, _) => SetMaskBits(0b0111_1111);
        btnAllOn.Click += (_, _) => SetMaskBits(0b1111_1111);
        btnUpper4.Click += (_, _) => SetMaskBits(0b1111_0000);
        btnSave.Click += (_, _) =>
        {
            if (_maskedOut is null) return;
            using Bitmap bmp = _maskedOut.ToBitmap();
            ImageHelper.SaveImageDialog(bmp, "hafta10_odev4_7bit_yansitma.png", this);
        };
        _chkGrayscale.CheckedChanged += (_, _) => ApplyBitSelection();

        GenerateSample();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbOnlyBit0.Image?.Dispose();
            _pbSevenBits.Image?.Dispose();
        };
    }

    private void SetMaskBits(byte mask)
    {
        _suppressEvents = true;
        for (int i = 0; i < 8; i++)
        {
            _chkBits[i].Checked = (mask & (1 << (7 - i))) != 0;
        }
        _suppressEvents = false;
        ApplyBitSelection();
    }

    private void GenerateSample()
    {
        const int w = 440, h = 300;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(45, 115, 210), Color.FromArgb(242, 200, 130), 35F);
            g.FillRectangle(bg, 0, 0, w, h);
            g.FillEllipse(new SolidBrush(Color.FromArgb(238, 86, 72)), 52, 55, 130, 130);
            g.FillRectangle(new SolidBrush(Color.FromArgb(46, 178, 126)), 215, 65, 170, 115);
            g.FillPolygon(new SolidBrush(Color.FromArgb(245, 238, 195)), new[] { new Point(90, 268), new Point(220, 155), new Point(350, 268) });
            g.DrawString("BIT MASKELEME", new Font("Segoe UI", 16F, FontStyle.Bold), Brushes.White, 132, 232);
        }

        _source = FastBitmap.FromBitmap(bmp);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _source.ToBitmap());
        ApplyBitSelection();
    }

    private void ApplyBitSelection()
    {
        byte mask = 0;
        for (int i = 0; i < 8; i++)
        {
            if (_chkBits[i].Checked) mask |= (byte)(1 << (7 - i));
        }

        string binStr = BitwiseHelper.ToBinary8(mask);
        _lblMaskBinary.Text = $"Maske: {binStr}₂ = {mask}";
        if (_source is null) return;

        bool gray = _chkGrayscale.Checked;
        FastBitmap onlyBit0 = BitwiseHelper.ExtractBitPlane(_source, 0, scale: 1, grayscale: gray);
        _maskedOut = BitwiseHelper.ApplyBitMask(_source, mask, scale: 1, grayscale: gray);

        ImageHelper.SetPictureBoxImage(_pbOnlyBit0, onlyBit0.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbSevenBits, _maskedOut.ToBitmap());

        _lblCustomTitle.Text = mask == 127
            ? "3. 0. Bit Gizli, Diğer 7 Bit Yansıtılan (& 127 = 01111111)"
            : $"3. Özel Bit Maskesi (& {mask} = {binStr}₂)";
        _lblStatus.Text = $"Aktif maske {binStr}₂ ({mask}) uygulandı. Sadece 0. bit (& 128) ile seçili bitlerin katkısını yan yana kıyaslayabilirsiniz.";
    }
}
