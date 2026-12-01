using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta02;

public sealed class FrmHafta02Odev05 : Form
{
    private FastBitmap? _sourceFast;
    private int[] _rHist = new int[256];
    private int[] _gHist = new int[256];
    private int[] _bHist = new int[256];

    private int _rX1 = 20, _rX2 = 235;
    private int _gX1 = 20, _gX2 = 235;
    private int _bX1 = 20, _bX2 = 235;

    private readonly PictureBox _pbOriginal;
    private readonly PictureBox _pbHistContrast;
    private readonly PictureBox _pbFormulaContrast;
    private readonly PictureBox _pbHistR;
    private readonly PictureBox _pbHistG;
    private readonly PictureBox _pbHistB;

    private readonly TextBox _txtRX1, _txtRX2;
    private readonly TextBox _txtGX1, _txtGX2;
    private readonly TextBox _txtBX1, _txtBX2;

    private readonly TrackBar _trkC;
    private readonly NumericUpDown _nudC;
    private readonly Label _lblInfo;
    private bool _syncingC;

    public FrmHafta02Odev05()
    {
        Text = "Hafta 2 — Ödev 5: Renkli Resimde Kanal Bazlı Histogram Kontrastı vs Hazır Formül";
        Size = new Size(1320, 820);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbOriginal = ModernTheme.CreateImageBox();
        _pbHistContrast = ModernTheme.CreateImageBox();
        _pbFormulaContrast = ModernTheme.CreateImageBox();

        _pbHistR = ModernTheme.CreateImageBox();
        _pbHistG = ModernTheme.CreateImageBox();
        _pbHistB = ModernTheme.CreateImageBox();
        _pbHistR.Cursor = Cursors.Cross;
        _pbHistG.Cursor = Cursors.Cross;
        _pbHistB.Cursor = Cursors.Cross;

        _pbHistR.MouseDown += (_, e) => OnChannelHistClick(0, e);
        _pbHistG.MouseDown += (_, e) => OnChannelHistClick(1, e);
        _pbHistB.MouseDown += (_, e) => OnChannelHistClick(2, e);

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

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Primary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnApplyHist = ModernTheme.CreateButton("a) Kanal Kontrastı Uygula", ModernButtonVariant.Accent, width: 185);
        btnApplyHist.Click += (_, _) => ApplyChannelHistogramContrast();

        var lblC = ModernTheme.CreateFieldLabel("b) Formül Kontrast (C):");
        _trkC = new TrackBar { Minimum = -255, Maximum = 255, Value = 50, TickFrequency = 51, Width = 150, AutoSize = false, Height = 30, Margin = new Padding(0, 4, 6, 0) };
        _nudC = new NumericUpDown { Minimum = -255, Maximum = 255, Value = 50, Width = 68, Margin = new Padding(0, 5, 10, 4) };

        _trkC.ValueChanged += (_, _) =>
        {
            if (_syncingC) return;
            _syncingC = true;
            _nudC.Value = _trkC.Value;
            _syncingC = false;
            ApplyFormulaContrast();
        };
        _nudC.ValueChanged += (_, _) =>
        {
            if (_syncingC) return;
            _syncingC = true;
            _trkC.Value = (int)_nudC.Value;
            _syncingC = false;
            ApplyFormulaContrast();
        };

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 82);
        btnSifirla.Click += (_, _) => ResetAll();

        var btnSaveHist = ModernTheme.CreateButton("a) Kaydet", ModernButtonVariant.Secondary, width: 92);
        btnSaveHist.Click += (_, _) => ImageHelper.SaveImageDialog(_pbHistContrast.Image, "hafta02_odev05_kanal_kontrast.png", this);

        var btnSaveFormula = ModernTheme.CreateButton("b) Kaydet", ModernButtonVariant.Secondary, width: 92);
        btnSaveFormula.Click += (_, _) => ImageHelper.SaveImageDialog(_pbFormulaContrast.Image, "hafta02_odev05_formul_kontrast.png", this);

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnApplyHist);
        flowTop.Controls.Add(lblC);
        flowTop.Controls.Add(_trkC);
        flowTop.Controls.Add(_nudC);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnSaveHist);
        flowTop.Controls.Add(btnSaveFormula);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "KANAL BAZLI HİSTOGRAM KONTRASTI (a)  VS  HAZIR FORMÜL F = 259(C+255)/(255(259-C)) (b)");

        // İçerik: Üst 3 karşılaştırmalı resim, Alt 3 kanal histogram + X1/X2 girişleri
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        bodyGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

        var imgRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        imgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        imgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        imgRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        imgRow.Controls.Add(ModernTheme.CreateImageCard("Orijinal Görüntü", _pbOriginal), 0, 0);
        imgRow.Controls.Add(ModernTheme.CreateImageCard("a) Kanal Bazlı Histogram Kontrastı", _pbHistContrast), 1, 0);
        imgRow.Controls.Add(ModernTheme.CreateImageCard("b) Hazır Kontrast Formülü (C)", _pbFormulaContrast), 2, 0);

        var histRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        histRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        histRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        histRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));

        histRow.Controls.Add(BuildChannelHistPanel("Kırmızı (R) — Sol:X1, Sağ:X2", _pbHistR, "20", "235", out _txtRX1, out _txtRX2), 0, 0);
        histRow.Controls.Add(BuildChannelHistPanel("Yeşil (G) — Sol:X1, Sağ:X2", _pbHistG, "20", "235", out _txtGX1, out _txtGX2), 1, 0);
        histRow.Controls.Add(BuildChannelHistPanel("Mavi (B) — Sol:X1, Sağ:X2", _pbHistB, "20", "235", out _txtBX1, out _txtBX2), 2, 0);

        bodyGrid.Controls.Add(imgRow, 0, 0);
        bodyGrid.Controls.Add(histRow, 0, 1);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin. R/G/B histogramlarına Sol Tık (X1) ve Sağ Tık (X2) yaparak sınır seçin veya C sürgüsüyle formül kontrastını karşılaştırın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodyGrid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static Panel BuildChannelHistPanel(string title, PictureBox pb, string x1Init, string x2Init, out TextBox txtX1, out TextBox txtX2)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var inputs = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(6, 2, 6, 0),
            BackColor = Color.Transparent
        };
        txtX1 = new TextBox { Text = x1Init, Width = 54, Font = ModernTheme.FontMono, TextAlign = HorizontalAlignment.Center };
        txtX2 = new TextBox { Text = x2Init, Width = 54, Font = ModernTheme.FontMono, TextAlign = HorizontalAlignment.Center };

        inputs.Controls.Add(ModernTheme.CreateFieldLabel("X1:"));
        inputs.Controls.Add(txtX1);
        inputs.Controls.Add(ModernTheme.CreateFieldLabel("X2:"));
        inputs.Controls.Add(txtX2);

        panel.Controls.Add(ModernTheme.CreateImageCard(title, pb), 0, 0);
        panel.Controls.Add(inputs, 0, 1);
        return panel;
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        _rHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Red);
        _gHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Green);
        _bHist = HistogramHelper.ComputeHistogram(_sourceFast, HistogramChannel.Blue);

        var rStats = HistogramHelper.ComputeStats(_rHist);
        var gStats = HistogramHelper.ComputeStats(_gHist);
        var bStats = HistogramHelper.ComputeStats(_bHist);

        _rX1 = rStats.Min; _rX2 = Math.Max(rStats.Min + 1, rStats.Max);
        _gX1 = gStats.Min; _gX2 = Math.Max(gStats.Min + 1, gStats.Max);
        _bX1 = bStats.Min; _bX2 = Math.Max(bStats.Min + 1, bStats.Max);

        SyncTextBoxes();
        ImageHelper.SetPictureBoxImage(_pbOriginal, _sourceFast.ToBitmap());
        RedrawAllHistograms();
        ApplyChannelHistogramContrast();
        ApplyFormulaContrast();
    }

    private void SyncTextBoxes()
    {
        _txtRX1.Text = _rX1.ToString(); _txtRX2.Text = _rX2.ToString();
        _txtGX1.Text = _gX1.ToString(); _txtGX2.Text = _gX2.ToString();
        _txtBX1.Text = _bX1.ToString(); _txtBX2.Text = _bX2.ToString();
    }

    private void OnChannelHistClick(int channelIdx, MouseEventArgs e)
    {
        if (_sourceFast is null) return;
        PictureBox pb = channelIdx == 0 ? _pbHistR : channelIdx == 1 ? _pbHistG : _pbHistB;
        int tone = HistogramHelper.PictureBoxXToTone(pb, e.X);

        if (e.Button == MouseButtons.Left)
        {
            if (channelIdx == 0) _rX1 = tone;
            else if (channelIdx == 1) _gX1 = tone;
            else _bX1 = tone;
        }
        else if (e.Button == MouseButtons.Right)
        {
            if (channelIdx == 0) _rX2 = tone;
            else if (channelIdx == 1) _gX2 = tone;
            else _bX2 = tone;
        }
        else return;

        SyncTextBoxes();
        RedrawAllHistograms();
    }

    private void RedrawAllHistograms()
    {
        ImageHelper.SetPictureBoxImage(_pbHistR, HistogramHelper.DrawHistogram(_rHist, 340, 170, HistogramChannel.Red,
            [new(_rX1, Color.White, $"X1:{_rX1}"), new(_rX2, Color.Yellow, $"X2:{_rX2}")], (_rX1, _rX2)));
        ImageHelper.SetPictureBoxImage(_pbHistG, HistogramHelper.DrawHistogram(_gHist, 340, 170, HistogramChannel.Green,
            [new(_gX1, Color.White, $"X1:{_gX1}"), new(_gX2, Color.Yellow, $"X2:{_gX2}")], (_gX1, _gX2)));
        ImageHelper.SetPictureBoxImage(_pbHistB, HistogramHelper.DrawHistogram(_bHist, 340, 170, HistogramChannel.Blue,
            [new(_bX1, Color.White, $"X1:{_bX1}"), new(_bX2, Color.Yellow, $"X2:{_bX2}")], (_bX1, _bX2)));
    }

    private void ApplyChannelHistogramContrast()
    {
        if (_sourceFast is null) return;

        if (!int.TryParse(_txtRX1.Text, out _rX1) || !int.TryParse(_txtRX2.Text, out _rX2) ||
            !int.TryParse(_txtGX1.Text, out _gX1) || !int.TryParse(_txtGX2.Text, out _gX2) ||
            !int.TryParse(_txtBX1.Text, out _bX1) || !int.TryParse(_txtBX2.Text, out _bX2))
        {
            MessageBox.Show(this, "Tüm X1/X2 alanları geçerli tamsayı olmalıdır.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _rX1 = ImageHelper.Clamp(_rX1); _rX2 = ImageHelper.Clamp(_rX2);
        _gX1 = ImageHelper.Clamp(_gX1); _gX2 = ImageHelper.Clamp(_gX2);
        _bX1 = ImageHelper.Clamp(_bX1); _bX2 = ImageHelper.Clamp(_bX2);

        RedrawAllHistograms();

        byte[] lutR = BuildStretchLut(_rX1, _rX2);
        byte[] lutG = BuildStretchLut(_gX1, _gX2);
        byte[] lutB = BuildStretchLut(_bX1, _bX2);

        var dst = new FastBitmap(_sourceFast.Width, _sourceFast.Height);
        byte[] srcPx = _sourceFast.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            dstPx[i] = lutB[srcPx[i]];
            dstPx[i + 1] = lutG[srcPx[i + 1]];
            dstPx[i + 2] = lutR[srcPx[i + 2]];
            dstPx[i + 3] = srcPx[i + 3];
        }

        ImageHelper.SetPictureBoxImage(_pbHistContrast, dst.ToBitmap());
        _lblInfo.Text = $"Kanal Kontrastı: R[{_rX1},{_rX2}] G[{_gX1},{_gX2}] B[{_bX1},{_bX2}] → [0,255]  ·  Formül C = {_trkC.Value}";
    }

    private void ApplyFormulaContrast()
    {
        if (_sourceFast is null) return;

        double c = _trkC.Value;
        double f = (259.0 * (c + 255.0)) / (255.0 * (259.0 - c));

        byte[] lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            lut[v] = (byte)ImageHelper.Clamp((int)Math.Round(f * (v - 128) + 128));
        }

        var dst = new FastBitmap(_sourceFast.Width, _sourceFast.Height);
        byte[] srcPx = _sourceFast.Pixels;
        byte[] dstPx = dst.Pixels;

        for (int i = 0; i < srcPx.Length; i += 4)
        {
            dstPx[i] = lut[srcPx[i]];
            dstPx[i + 1] = lut[srcPx[i + 1]];
            dstPx[i + 2] = lut[srcPx[i + 2]];
            dstPx[i + 3] = srcPx[i + 3];
        }

        ImageHelper.SetPictureBoxImage(_pbFormulaContrast, dst.ToBitmap());
        _lblInfo.Text = $"Hazır Formül: C = {c:0}, F = {f:0.###}  ·  Kanal Sınırları: R[{_rX1},{_rX2}] G[{_gX1},{_gX2}] B[{_bX1},{_bX2}]";
    }

    private static byte[] BuildStretchLut(int x1, int x2)
    {
        byte[] lut = new byte[256];
        if (x1 == x2)
        {
            for (int i = 0; i < 256; i++) lut[i] = (byte)i;
            return lut;
        }

        double scale = 255.0 / (x2 - x1);
        for (int i = 0; i < 256; i++)
        {
            lut[i] = (byte)ImageHelper.Clamp((int)Math.Round((i - x1) * scale));
        }
        return lut;
    }

    private void ResetAll()
    {
        _rX1 = _gX1 = _bX1 = 0;
        _rX2 = _gX2 = _bX2 = 255;
        SyncTextBoxes();
        _syncingC = true;
        _trkC.Value = 0;
        _nudC.Value = 0;
        _syncingC = false;
        if (_sourceFast is not null)
        {
            RedrawAllHistograms();
            ApplyChannelHistogramContrast();
            ApplyFormulaContrast();
        }
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbOriginal, null);
        ImageHelper.SetPictureBoxImage(_pbHistContrast, null);
        ImageHelper.SetPictureBoxImage(_pbFormulaContrast, null);
        ImageHelper.SetPictureBoxImage(_pbHistR, null);
        ImageHelper.SetPictureBoxImage(_pbHistG, null);
        ImageHelper.SetPictureBoxImage(_pbHistB, null);
    }
}
