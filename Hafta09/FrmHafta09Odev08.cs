using System.Drawing.Drawing2D;
using System.Drawing.Text;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta09;

/// <summary>
/// Hafta 9 — Ödev 8: Ayarlanabilir Çapraz ve Saydam Filigran (Watermark) Yazdırma (W9 Slayt 64).
/// Metin, font, boyut, renk, açı (-90°..+90°), saydamlık/alpha (0..255) ve Merkez / Çapraz Döşeme modları.
/// </summary>
public sealed class FrmHafta09Odev08 : Form
{
    private Bitmap? _originalBmp;
    private Bitmap? _watermarkedBmp;
    private Color _textColor = Color.FromArgb(255, 255, 255);

    private readonly PictureBox _pbOriginal = ModernTheme.CreateImageBox();
    private readonly PictureBox _pbResult = ModernTheme.CreateImageBox();

    private readonly TextBox _txtWatermark;
    private readonly ComboBox _cmbFont;
    private readonly NumericUpDown _nudFontSize;
    private readonly CheckBox _chkBold;
    private readonly Panel _colorSwatch;
    private readonly TrackBar _tbAngle;
    private readonly Label _lblAngle;
    private readonly TrackBar _tbAlpha;
    private readonly Label _lblAlpha;
    private readonly RadioButton _rbCenter;
    private readonly RadioButton _rbTile;
    private readonly Label _lblStatus;

    public FrmHafta09Odev08()
    {
        Text = "Hafta 9 - Ödev 8: Ayarlanabilir Çapraz ve Saydam Filigran (Watermark)";
        MinimumSize = new Size(1160, 720);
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

        // 1. Satır: Dosya & Metin Ayarları
        var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        var btnLoad = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary);
        var btnSample = ModernTheme.CreateButton("Örnek Fotoğraf Üret", ModernButtonVariant.Secondary);
        var btnSave = ModernTheme.CreateButton("Filigranlı Kaydet", ModernButtonVariant.Accent);

        _txtWatermark = new TextBox
        {
            Text = "ÇOMÜ BİLGİSAYAR MÜHENDİSLİĞİ", Width = 235,
            Font = ModernTheme.FontBody, Margin = new Padding(0, 6, 8, 2)
        };
        _cmbFont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135, Margin = new Padding(0, 6, 8, 2) };
        _cmbFont.Items.AddRange(["Segoe UI", "Arial", "Georgia", "Times New Roman", "Consolas", "Impact"]);
        _cmbFont.SelectedIndex = 0;

        _nudFontSize = new NumericUpDown { Minimum = 10, Maximum = 140, Value = 28, Width = 54, Margin = new Padding(0, 6, 8, 2) };
        _chkBold = new CheckBox { Text = "Kalın", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(2, 8, 8, 2) };

        _colorSwatch = new Panel { Size = new Size(26, 26), BackColor = _textColor, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(4, 5, 4, 2) };
        var btnColor = ModernTheme.CreateButton("Renk Seç", ModernButtonVariant.Secondary, height: 30);

        row1.Controls.AddRange(new Control[]
        {
            btnLoad, btnSample,
            ModernTheme.CreateFieldLabel("Metin:"), _txtWatermark,
            ModernTheme.CreateFieldLabel("Font:"), _cmbFont,
            ModernTheme.CreateFieldLabel("Boyut:"), _nudFontSize, _chkBold,
            _colorSwatch, btnColor, btnSave
        });

        // 2. Satır: Açı, Saydamlık (Alpha) ve Konum Modu
        var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        _tbAngle = new TrackBar { Minimum = -90, Maximum = 90, Value = -45, TickFrequency = 15, Width = 170, Margin = new Padding(0, 2, 4, 0) };
        _lblAngle = new Label { Text = "Açı: -45°", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 14, 2) };

        _tbAlpha = new TrackBar { Minimum = 0, Maximum = 255, Value = 100, TickFrequency = 25, Width = 170, Margin = new Padding(0, 2, 4, 0) };
        _lblAlpha = new Label { Text = "Alpha: 100 (%39)", AutoSize = true, Font = ModernTheme.FontMono, ForeColor = ModernTheme.Accent, Margin = new Padding(0, 9, 14, 2) };

        _rbCenter = new RadioButton { Text = "Merkezde Tek Filigran", Checked = false, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 10, 2) };
        _rbTile = new RadioButton { Text = "Tüm Resme Çapraz Döşe", Checked = true, AutoSize = true, ForeColor = ModernTheme.TextPrimary, Margin = new Padding(4, 8, 8, 2) };

        row2.Controls.AddRange(new Control[]
        {
            ModernTheme.CreateFieldLabel("Dönme Açısı:"), _tbAngle, _lblAngle,
            ModernTheme.CreateFieldLabel("Saydamlık (Alpha):"), _tbAlpha, _lblAlpha,
            _rbCenter, _rbTile
        });

        // 3. Yan Yana Orijinal & Filigranlı
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Çapraz & Saydam Filigranlı Sonuç", _pbResult), 1, 0);

        _lblStatus = ModernTheme.CreateStatusLabel("Metin, açı, saydamlık (Alpha) ve döşeme ayarlarını değiştirerek filigranı canlı önizleyip kaydedebilirsiniz.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(row1, "Hafta 9 · Ödev 8 — Filigran Metni, Tipografi ve Renk"), 0, 0);
        root.Controls.Add(ModernTheme.CreateToolbarCard(row2, "Açı (-90°..+90°), Saydamlık (Alpha 0..255) ve Yerleşim"), 0, 1);
        root.Controls.Add(grid, 0, 2);
        root.Controls.Add(_lblStatus, 0, 3);
        Controls.Add(root);

        btnLoad.Click += (_, _) =>
        {
            Bitmap? bmp = ImageHelper.OpenImageDialog(this);
            if (bmp is null) return;
            _originalBmp?.Dispose();
            _originalBmp = bmp;
            ImageHelper.SetPictureBoxImage(_pbOriginal, (Bitmap)_originalBmp.Clone());
            RenderWatermark();
        };
        btnSample.Click += (_, _) => GenerateSamplePhoto();
        btnColor.Click += (_, _) =>
        {
            using var dlg = new ColorDialog { Color = _textColor, FullOpen = true };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _textColor = dlg.Color;
                _colorSwatch.BackColor = _textColor;
                RenderWatermark();
            }
        };
        btnSave.Click += (_, _) =>
        {
            if (_watermarkedBmp is null) return;
            ImageHelper.SaveImageDialog(_watermarkedBmp, "hafta9_odev8_filigranli.png", this);
        };

        _txtWatermark.TextChanged += (_, _) => RenderWatermark();
        _cmbFont.SelectedIndexChanged += (_, _) => RenderWatermark();
        _nudFontSize.ValueChanged += (_, _) => RenderWatermark();
        _chkBold.CheckedChanged += (_, _) => RenderWatermark();
        _rbCenter.CheckedChanged += (_, _) => RenderWatermark();
        _tbAngle.Scroll += (_, _) =>
        {
            _lblAngle.Text = $"Açı: {_tbAngle.Value}°";
            RenderWatermark();
        };
        _tbAlpha.Scroll += (_, _) =>
        {
            _lblAlpha.Text = $"Alpha: {_tbAlpha.Value} (%{_tbAlpha.Value * 100 / 255})";
            RenderWatermark();
        };

        GenerateSamplePhoto();

        FormClosed += (_, _) =>
        {
            _pbOriginal.Image?.Dispose();
            _pbResult.Image?.Dispose();
            _originalBmp?.Dispose();
            _watermarkedBmp?.Dispose();
        };
    }

    private void GenerateSamplePhoto()
    {
        const int w = 560, h = 380;
        _originalBmp?.Dispose();
        _originalBmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(_originalBmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var sky = new LinearGradientBrush(new Rectangle(0, 0, w, 240), Color.FromArgb(30, 82, 152), Color.FromArgb(140, 198, 242), 90F);
            g.FillRectangle(sky, 0, 0, w, 240);
            g.FillEllipse(new SolidBrush(Color.FromArgb(255, 244, 180)), 430, 36, 72, 72);
            g.FillPolygon(new SolidBrush(Color.FromArgb(52, 86, 108)), new[] { new Point(0, 240), new Point(155, 105), new Point(315, 240) });
            g.FillPolygon(new SolidBrush(Color.FromArgb(38, 66, 90)), new[] { new Point(210, 240), new Point(385, 88), new Point(560, 240) });
            using var lake = new LinearGradientBrush(new Rectangle(0, 238, w, 142), Color.FromArgb(24, 96, 146), Color.FromArgb(14, 48, 86), 90F);
            g.FillRectangle(lake, 0, 238, w, 142);
        }

        ImageHelper.SetPictureBoxImage(_pbOriginal, (Bitmap)_originalBmp.Clone());
        RenderWatermark();
    }

    private void RenderWatermark()
    {
        if (_originalBmp is null) return;

        var result = (Bitmap)_originalBmp.Clone();
        string text = string.IsNullOrWhiteSpace(_txtWatermark.Text) ? "FİLİGRAN" : _txtWatermark.Text;
        string fontFamily = _cmbFont.SelectedItem?.ToString() ?? "Segoe UI";
        float fontSize = (float)_nudFontSize.Value;
        FontStyle style = _chkBold.Checked ? FontStyle.Bold : FontStyle.Regular;
        float angle = _tbAngle.Value;
        int alpha = _tbAlpha.Value;

        using (var g = Graphics.FromImage(result))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            using var font = new Font(fontFamily, fontSize, style);
            using var brush = new SolidBrush(Color.FromArgb(alpha, _textColor));
            SizeF textSize = g.MeasureString(text, font);

            if (_rbCenter.Checked)
            {
                g.TranslateTransform(result.Width / 2F, result.Height / 2F);
                g.RotateTransform(angle);
                g.DrawString(text, font, brush, -textSize.Width / 2F, -textSize.Height / 2F);
            }
            else
            {
                // Tüm resmi kaplayacak şekilde çapraz döşeme
                float diag = (float)Math.Sqrt(result.Width * result.Width + result.Height * result.Height);
                float stepX = Math.Max(textSize.Width + 55F, 120F);
                float stepY = Math.Max(textSize.Height + 55F, 75F);

                g.TranslateTransform(result.Width / 2F, result.Height / 2F);
                g.RotateTransform(angle);

                for (float y = -diag * 0.75F; y <= diag * 0.75F; y += stepY)
                {
                    for (float x = -diag * 0.75F; x <= diag * 0.75F; x += stepX)
                    {
                        g.DrawString(text, font, brush, x - textSize.Width / 2F, y - textSize.Height / 2F);
                    }
                }
            }
        }

        _watermarkedBmp?.Dispose();
        _watermarkedBmp = (Bitmap)result.Clone();
        ImageHelper.SetPictureBoxImage(_pbResult, result);
        _lblStatus.Text = $"Filigran uygulandı: '{text}' · Açı={angle}° · Alpha={alpha}/255 · Mod={(_rbTile.Checked ? "Çapraz Döşeme" : "Merkez")}.";
    }
}
