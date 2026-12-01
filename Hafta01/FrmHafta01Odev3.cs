using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev3 : Form
{
    private sealed record StepOption(string Label, int Value)
    {
        public override string ToString() => Label;
    }

    private Bitmap? _originalImage;
    private readonly ComboBox _cmbSampling;
    private readonly ComboBox _cmbQuantization;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbProcessed;
    private readonly Label _lblInfo;
    private readonly PictureBox[] _compareBoxes = new PictureBox[6];
    private readonly Label[] _compareLabels = new Label[6];
    private readonly TabControl _tabControl;

    private static readonly int[] CompareSamplingSteps = [1, 2, 5, 10, 25, 50];

    public FrmHafta01Odev3()
    {
        Text = "Hafta 1 — Ödev 3: Uzamsal Örnekleme ve Renk Nicemleme";
        Size = new Size(1220, 780);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbProcessed = ModernTheme.CreateImageBox();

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 112);
        btnYukle.Click += (_, _) => LoadFromFile();

        var btnTestResmi = ModernTheme.CreateButton("1000×1000 Test Resmi", ModernButtonVariant.Secondary, width: 175);
        btnTestResmi.Margin = new Padding(0, 2, 16, 2);
        btnTestResmi.Click += (_, _) => CreateAndLoadSample1000x1000();

        var lblSamp = ModernTheme.CreateFieldLabel("Örnekleme (k):");
        _cmbSampling = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 105,
            Margin = new Padding(0, 5, 14, 4)
        };
        _cmbSampling.Items.AddRange(new object[]
        {
            new StepOption("Yok (1)", 1),
            new StepOption("2 px", 2),
            new StepOption("5 px", 5),
            new StepOption("10 px", 10),
            new StepOption("25 px", 25),
            new StepOption("50 px", 50)
        });
        _cmbSampling.SelectedIndex = 3;

        var lblQuant = ModernTheme.CreateFieldLabel("Renk Nicemleme:");
        _cmbQuantization = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 115,
            Margin = new Padding(0, 5, 16, 4)
        };
        _cmbQuantization.Items.AddRange(new object[]
        {
            new StepOption("Yok", 0),
            new StepOption("10'un katı", 10),
            new StepOption("50'nin katı", 50),
            new StepOption("100'ün katı", 100)
        });
        _cmbQuantization.SelectedIndex = 0;

        var btnUygula = ModernTheme.CreateButton("Uygula", ModernButtonVariant.Primary, width: 92);
        btnUygula.Click += (_, _) => ApplySingleProcessing();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetProcessing();

        var btnKaydet = ModernTheme.CreateButton("Kaydet", ModernButtonVariant.Secondary, width: 88);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbProcessed.Image, "hafta01_odev3_sonuc.png", this);

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(btnTestResmi);
        flowControls.Controls.Add(lblSamp);
        flowControls.Controls.Add(_cmbSampling);
        flowControls.Controls.Add(lblQuant);
        flowControls.Controls.Add(_cmbQuantization);
        flowControls.Controls.Add(btnUygula);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "GÖRÜNTÜ VE İŞLEM AYARLARI");

        // Sekmeli içerik alanı
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 8)
        };

        var tabSingle = new TabPage("Tekli İşlem (Örnekleme & Nicemleme)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            BackColor = ModernTheme.Background
        };

        split.Panel1.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal));
        split.Panel2.Controls.Add(ModernTheme.CreateImageCard("İşlenmiş Görüntü", _pbProcessed));
        tabSingle.Controls.Add(split);

        var tabCompare = new TabPage("Tüm Örnekleme Adımlarını Karşılaştır (2, 5, 10, 25, 50)")
        {
            Padding = new Padding(8),
            BackColor = ModernTheme.Background
        };

        var compareRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        compareRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        compareRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var pnlCompareTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(2, 2, 2, 8),
            BackColor = Color.Transparent
        };
        var btnCompareBuild = ModernTheme.CreateButton("Tüm Adımları Oluştur (Orijinal, 2, 5, 10, 25, 50)", ModernButtonVariant.Accent, width: 320);
        btnCompareBuild.Click += (_, _) => BuildComparisonGrid();

        var lblCompareNote = ModernTheme.CreateFieldLabel("Not: Üstte seçili olan Renk Nicemleme adımı varsa karşılaştırma kartlarına da uygulanır.");
        pnlCompareTop.Controls.Add(btnCompareBuild);
        pnlCompareTop.Controls.Add(lblCompareNote);

        var compareGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        for (int c = 0; c < 3; c++) compareGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        for (int r = 0; r < 2; r++) compareGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        for (int i = 0; i < CompareSamplingSteps.Length; i++)
        {
            int k = CompareSamplingSteps[i];
            string title = k == 1 ? "Orijinal (k = 1)" : $"Örnekleme k = {k}";

            var box = ModernTheme.CreateImageBox();
            ModernCard card = ModernTheme.CreateImageCard(title, box, out Label captionLabel);

            _compareBoxes[i] = box;
            _compareLabels[i] = captionLabel;

            compareGrid.Controls.Add(card, i % 3, i / 3);
        }

        compareRoot.Controls.Add(pnlCompareTop, 0, 0);
        compareRoot.Controls.Add(compareGrid, 0, 1);
        tabCompare.Controls.Add(compareRoot);

        _tabControl.TabPages.Add(tabSingle);
        _tabControl.TabPages.Add(tabCompare);
        _tabControl.SelectedIndexChanged += (_, _) =>
        {
            if (_tabControl.SelectedIndex == 1 && _originalImage is not null && _compareBoxes[0].Image is null)
            {
                BuildComparisonGrid();
            }
        };

        _lblInfo = ModernTheme.CreateStatusLabel("Bir resim yükleyin veya '1000×1000 Test Resmi' butonuna tıklayın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(_tabControl, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);

        Shown += (_, _) =>
        {
            split.SplitterDistance = split.Width / 2;
            CreateAndLoadSample1000x1000();
        };

        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadFromFile()
    {
        Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        SetOriginalImage(loaded);
        ApplySingleProcessing();
    }

    private void CreateAndLoadSample1000x1000()
    {
        Bitmap sample = GenerateSynthetic1000x1000();
        SetOriginalImage(sample);
        ApplySingleProcessing();
    }

    private void SetOriginalImage(Bitmap newOriginal)
    {
        _originalImage?.Dispose();
        _originalImage = newOriginal;
        ImageHelper.SetPictureBoxImage(_pbOriginal, ImageHelper.CloneAs32bppArgb(_originalImage));

        for (int i = 0; i < _compareBoxes.Length; i++)
        {
            ImageHelper.SetPictureBoxImage(_compareBoxes[i], null);
        }
    }

    private void ResetProcessing()
    {
        _cmbSampling.SelectedIndex = 0;
        _cmbQuantization.SelectedIndex = 0;
        if (_originalImage is not null)
        {
            ImageHelper.SetPictureBoxImage(_pbProcessed, ImageHelper.CloneAs32bppArgb(_originalImage));
            _lblInfo.Text = $"Sıfırlandı  ·  Orijinal Boyut: {_originalImage.Width} × {_originalImage.Height} piksel";
        }
    }

    private void ApplySingleProcessing()
    {
        if (_originalImage is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin veya örnek test resmi oluşturun.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int samplingStep = ((StepOption)_cmbSampling.SelectedItem!).Value;
        int quantStep = ((StepOption)_cmbQuantization.SelectedItem!).Value;

        Bitmap result = ProcessSamplingAndQuantization(_originalImage, samplingStep, quantStep);
        ImageHelper.SetPictureBoxImage(_pbProcessed, result);

        int sampledW = (int)Math.Ceiling(_originalImage.Width / (double)samplingStep);
        int sampledH = (int)Math.Ceiling(_originalImage.Height / (double)samplingStep);

        string sampText = samplingStep > 1
            ? $"Örnekleme k={samplingStep} (Gerçek Örnek Boyutu: {sampledW} × {sampledH})"
            : "Örnekleme: Yok";
        string quantText = quantStep > 0
            ? $"Renk Nicemleme: {quantStep}'in katları"
            : "Renk Nicemleme: Yok";

        _lblInfo.Text = $"Orijinal: {_originalImage.Width} × {_originalImage.Height}  ·  {sampText}  ·  {quantText}";

        if (_tabControl.SelectedIndex == 1)
        {
            BuildComparisonGrid();
        }
    }

    private void BuildComparisonGrid()
    {
        if (_originalImage is null) return;

        int quantStep = ((StepOption)_cmbQuantization.SelectedItem!).Value;
        Cursor = Cursors.WaitCursor;
        try
        {
            for (int i = 0; i < CompareSamplingSteps.Length; i++)
            {
                int k = CompareSamplingSteps[i];
                Bitmap processed = ProcessSamplingAndQuantization(_originalImage, k, quantStep);
                ImageHelper.SetPictureBoxImage(_compareBoxes[i], processed);

                int sw = (int)Math.Ceiling(_originalImage.Width / (double)k);
                int sh = (int)Math.Ceiling(_originalImage.Height / (double)k);
                string qSuffix = quantStep > 0 ? $" · Q={quantStep}" : "";
                _compareLabels[i].Text = k == 1
                    ? $"Orijinal ({_originalImage.Width}×{_originalImage.Height}){qSuffix}"
                    : $"k = {k} (Örnek: {sw}×{sh}){qSuffix}";
            }
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static Bitmap ProcessSamplingAndQuantization(Bitmap source, int samplingStep, int quantStep)
    {
        int width = source.Width;
        int height = source.Height;

        using Bitmap src32 = source.PixelFormat == PixelFormat.Format32bppArgb
            ? (Bitmap)source.Clone()
            : ImageHelper.CloneAs32bppArgb(source);

        var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, width, height);

        BitmapData srcData = src32.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData dstData = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            int srcStride = srcData.Stride;
            int dstStride = dstData.Stride;
            byte[] srcBytes = new byte[srcStride * height];
            byte[] dstBytes = new byte[dstStride * height];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, srcBytes.Length);

            int step = Math.Max(1, samplingStep);

            for (int by = 0; by < height; by += step)
            {
                int blockEndY = Math.Min(by + step, height);

                for (int bx = 0; bx < width; bx += step)
                {
                    int blockEndX = Math.Min(bx + step, width);

                    int sampleIdx = (by * srcStride) + (bx * 4);
                    byte b = srcBytes[sampleIdx];
                    byte g = srcBytes[sampleIdx + 1];
                    byte r = srcBytes[sampleIdx + 2];
                    byte a = srcBytes[sampleIdx + 3];

                    if (quantStep > 0)
                    {
                        r = QuantizeChannel(r, quantStep);
                        g = QuantizeChannel(g, quantStep);
                        b = QuantizeChannel(b, quantStep);
                    }

                    for (int y = by; y < blockEndY; y++)
                    {
                        int dstRow = y * dstStride;
                        for (int x = bx; x < blockEndX; x++)
                        {
                            int dstIdx = dstRow + (x * 4);
                            dstBytes[dstIdx] = b;
                            dstBytes[dstIdx + 1] = g;
                            dstBytes[dstIdx + 2] = r;
                            dstBytes[dstIdx + 3] = a;
                        }
                    }
                }
            }

            Marshal.Copy(dstBytes, 0, dstData.Scan0, dstBytes.Length);
        }
        finally
        {
            src32.UnlockBits(srcData);
            result.UnlockBits(dstData);
        }

        return result;
    }

    private static byte QuantizeChannel(byte value, int step)
    {
        int rounded = (int)Math.Round(value / (double)step, MidpointRounding.AwayFromZero) * step;
        return (byte)ImageHelper.Clamp(rounded);
    }

    private static Bitmap GenerateSynthetic1000x1000()
    {
        const int size = 1000;
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, size, size);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            int stride = data.Stride;
            byte[] buffer = new byte[stride * size];

            for (int y = 0; y < size; y++)
            {
                int rowOffset = y * stride;
                for (int x = 0; x < size; x++)
                {
                    int r = (int)(x * 255.0 / (size - 1));
                    int g = (int)(y * 255.0 / (size - 1));
                    int b = (int)((Math.Sin(x * 0.025) * 0.5 + 0.5) * 255.0);

                    double dx = x - 500.0;
                    double dy = y - 500.0;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist < 280)
                    {
                        double wave = Math.Sin(dist * 0.25);
                        if (wave > 0)
                        {
                            r = ImageHelper.Clamp(r + 70);
                            g = ImageHelper.Clamp(255 - g);
                            b = ImageHelper.Clamp(b + 80);
                        }
                        else
                        {
                            r = ImageHelper.Clamp(r / 2);
                            g = ImageHelper.Clamp(g / 2 + 40);
                            b = ImageHelper.Clamp(255 - b);
                        }
                    }

                    if (x >= 40 && x < 240 && y >= 40 && y < 240)
                    {
                        bool checker = ((x / 10) + (y / 10)) % 2 == 0;
                        r = checker ? 245 : 20;
                        g = checker ? 245 : 20;
                        b = checker ? 245 : 20;
                    }

                    if (x >= 720 && x < 960 && y >= 720 && y < 960)
                    {
                        int band = (y - 720) / 40;
                        (r, g, b) = band switch
                        {
                            0 => (235, 64, 52),
                            1 => (245, 166, 35),
                            2 => (248, 231, 28),
                            3 => (46, 204, 113),
                            4 => (52, 152, 219),
                            _ => (155, 89, 182)
                        };
                    }

                    int idx = rowOffset + (x * 4);
                    buffer[idx] = (byte)ImageHelper.Clamp(b);
                    buffer[idx + 1] = (byte)ImageHelper.Clamp(g);
                    buffer[idx + 2] = (byte)ImageHelper.Clamp(r);
                    buffer[idx + 3] = 255;
                }
            }

            Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        return bmp;
    }

    private void DisposeImages()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbProcessed, null);
        for (int i = 0; i < _compareBoxes.Length; i++)
        {
            ImageHelper.SetPictureBoxImage(_compareBoxes[i], null);
        }
    }
}
