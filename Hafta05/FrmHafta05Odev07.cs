using System.Diagnostics;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta05;

public sealed class FrmHafta05Odev07 : Form
{
    private FastBitmap? _sourceFast;
    private readonly ComboBox _cmbKernel;
    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbMode;
    private readonly PictureBox _pbMean;
    private readonly PictureBox _pbMedian;
    private readonly Label _lblModeTitle;
    private readonly Label _lblMeanTitle;
    private readonly Label _lblMedianTitle;
    private readonly Label _lblInfo;

    public FrmHafta05Odev07()
    {
        Text = "Hafta 5 — Ödev 7: En Sık Tekrarlanan Renk (Mod Filtresi) ve Karşılaştırma";
        Size = new Size(1240, 780);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbMode = ModernTheme.CreateImageBox();
        _pbMean = ModernTheme.CreateImageBox();
        _pbMedian = ModernTheme.CreateImageBox();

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

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 112);
        btnYukle.Click += (_, _) => LoadImage();

        _cmbKernel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 84, Margin = new Padding(0, 5, 12, 4) };
        _cmbKernel.Items.AddRange(new object[] { "3×3", "5×5", "7×7", "9×9" });
        _cmbKernel.SelectedIndex = 1; // 5x5
        _cmbKernel.SelectedIndexChanged += (_, _) => RunCompare();

        var btnUygula = ModernTheme.CreateButton("Karşılaştır", ModernButtonVariant.Accent, width: 105);
        btnUygula.Click += (_, _) => RunCompare();

        var btnKaydet = ModernTheme.CreateButton("Mod Sonucunu Kaydet", ModernButtonVariant.Secondary, width: 162);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_pbMode.Image, $"hafta05_odev07_mod_{GetKernelSize()}x{GetKernelSize()}.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(ModernTheme.CreateFieldLabel("Matris Boyutu:"));
        flowTop.Controls.Add(_cmbKernel);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "MOD FİLTRESİ (EN SIK TEKRARLANAN GRİ TON) VS MEAN & MEDIAN");

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        grid.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Mod Filtresi (En Sık Renk)", _pbMode, out _lblModeTitle), 1, 0);
        grid.Controls.Add(ModernTheme.CreateImageCard("Ortalama (Mean) Filtresi", _pbMean, out _lblMeanTitle), 0, 1);
        grid.Controls.Add(ModernTheme.CreateImageCard("Orta Değer (Median) Filtresi", _pbMedian, out _lblMedianTitle), 1, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Bir görüntü yükleyin; şablon içinde en sık tekrarlanan gri tona göre çalışan Mod Filtresini Mean ve Median ile karşılaştırın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(grid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private int GetKernelSize() => (_cmbKernel.SelectedIndex * 2) + 3;

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        RunCompare();
    }

    private void RunCompare()
    {
        if (_sourceFast is null) return;
        int k = GetKernelSize();

        Cursor = Cursors.WaitCursor;
        try
        {
            var sw = Stopwatch.StartNew();
            FastBitmap modeImg = FilterHelper.ApplyModeFilter(_sourceFast, k);
            long tMode = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap meanImg = FilterHelper.ApplyMean(_sourceFast, k);
            long tMean = sw.ElapsedMilliseconds;

            sw.Restart();
            FastBitmap medianImg = FilterHelper.ApplyMedian(_sourceFast, k);
            long tMedian = sw.ElapsedMilliseconds;

            ImageHelper.SetPictureBoxImage(_pbMode, modeImg.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbMean, meanImg.ToBitmap());
            ImageHelper.SetPictureBoxImage(_pbMedian, medianImg.ToBitmap());

            _lblModeTitle.Text = $"Mod Filtresi ({k}×{k}) — {tMode} ms";
            _lblMeanTitle.Text = $"Ortalama Mean ({k}×{k}) — {tMean} ms";
            _lblMedianTitle.Text = $"Orta Değer Median ({k}×{k}) — {tMedian} ms";
            _lblInfo.Text = $"Boyut: {_sourceFast.Width}×{_sourceFast.Height}  ·  Mod: {tMode} ms · Mean: {tMean} ms · Median: {tMedian} ms";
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
        ImageHelper.SetPictureBoxImage(_pbMode, null);
        ImageHelper.SetPictureBoxImage(_pbMean, null);
        ImageHelper.SetPictureBoxImage(_pbMedian, null);
    }
}
