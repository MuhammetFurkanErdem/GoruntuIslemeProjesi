using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta01;

public sealed class FrmHafta01Odev4 : Form
{
    private Bitmap? _originalImage;
    private Bitmap? _grayImage;
    private Bitmap? _mosaicGridImage;
    private Bitmap? _reducedImage;
    private byte[,]? _blockAverages;
    private int _currentBlockSize = 10;

    private readonly ComboBox _cmbBlockSize;
    private readonly PictureBox _pbMosaicGrid;
    private readonly PictureBox _pbReduced;
    private readonly Label _lblMosaicTitle;
    private readonly Label _lblReducedTitle;
    private readonly Label _lblMouseValue;
    private readonly Label _lblInfo;

    public FrmHafta01Odev4()
    {
        Text = "Hafta 1 — Ödev 4: Gri Mozaik Ortalama ile Küçültme";
        Size = new Size(1200, 760);
        MinimumSize = new Size(900, 580);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbMosaicGrid = ModernTheme.CreateImageBox();
        _pbMosaicGrid.Cursor = Cursors.Cross;
        _pbMosaicGrid.MouseMove += PbMosaicGrid_MouseInteract;
        _pbMosaicGrid.MouseDown += PbMosaicGrid_MouseInteract;

        _pbReduced = ModernTheme.CreateImageBox();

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
        btnYukle.Margin = new Padding(0, 2, 14, 2);
        btnYukle.Click += (_, _) => LoadImage();

        var lblBoyut = ModernTheme.CreateFieldLabel("Mozaik Boyutu (k × k):");

        _cmbBlockSize = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 90,
            Margin = new Padding(0, 5, 16, 4)
        };
        _cmbBlockSize.Items.AddRange(new object[] { 2, 5, 10, 25 });
        _cmbBlockSize.SelectedIndex = 2;

        var btnUygula = ModernTheme.CreateButton("Uygula", ModernButtonVariant.Primary, width: 92);
        btnUygula.Click += (_, _) => ApplyMosaicAverage();

        var btnSifirla = ModernTheme.CreateButton("Sıfırla", ModernButtonVariant.Secondary, width: 84);
        btnSifirla.Click += (_, _) => ResetAll();

        var btnKaydet = ModernTheme.CreateButton("Küçültülmüşü Kaydet", ModernButtonVariant.Secondary, width: 160);
        btnKaydet.Click += (_, _) => ImageHelper.SaveImageDialog(_reducedImage, $"hafta01_odev4_kucultulmus_k{_currentBlockSize}.png", this);

        var btnKaydetMozaik = ModernTheme.CreateButton("Mozaiği Kaydet", ModernButtonVariant.Secondary, width: 126);
        btnKaydetMozaik.Click += (_, _) => ImageHelper.SaveImageDialog(_mosaicGridImage, $"hafta01_odev4_izgarali_mozaik_k{_currentBlockSize}.png", this);

        flowControls.Controls.Add(btnYukle);
        flowControls.Controls.Add(lblBoyut);
        flowControls.Controls.Add(_cmbBlockSize);
        flowControls.Controls.Add(btnUygula);
        flowControls.Controls.Add(btnSifirla);
        flowControls.Controls.Add(btnKaydet);
        flowControls.Controls.Add(btnKaydetMozaik);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowControls, "GRİ MOZAİK PARAMETRELERİ");

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = ModernTheme.Background
        };

        ModernCard mosaicCard = ModernTheme.CreateImageCard(
            "Izgaralı Gri Mozaik Görünümü (Mouse ile blok üzerinde gezinin veya tıklayın)",
            _pbMosaicGrid,
            out _lblMosaicTitle);

        ModernCard reducedCard = ModernTheme.CreateImageCard(
            "Küçültülmüş Yeni Resim (Genişlik / k × Yükseklik / k)",
            _pbReduced,
            out _lblReducedTitle);

        split.Panel1.Controls.Add(mosaicCard);
        split.Panel2.Controls.Add(reducedCard);

        var footerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

        _lblInfo = ModernTheme.CreateStatusLabel("Lütfen 'Resim Yükle' butonuna tıklayarak bir görüntü seçin.");

        _lblMouseValue = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(4, 6, 4, 2),
            Text = "f_gray(i, j) = -"
        };

        footerPanel.Controls.Add(_lblInfo, 0, 0);
        footerPanel.Controls.Add(_lblMouseValue, 1, 0);

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(split, 0, 1);
        mainLayout.Controls.Add(footerPanel, 0, 2);

        Controls.Add(mainLayout);

        Shown += (_, _) => split.SplitterDistance = split.Width / 2;
        FormClosed += (_, _) => DisposeImages();
    }

    private void LoadImage()
    {
        Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _originalImage?.Dispose();
        _grayImage?.Dispose();

        _originalImage = loaded;
        _grayImage = ImageHelper.ToGrayscale(_originalImage);

        ApplyMosaicAverage();
    }

    private void ResetAll()
    {
        _cmbBlockSize.SelectedIndex = 2;
        if (_grayImage is not null)
        {
            ApplyMosaicAverage();
        }
        else
        {
            _lblMouseValue.Text = "f_gray(i, j) = -";
        }
    }

    private void ApplyMosaicAverage()
    {
        if (_grayImage is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int k = (int)_cmbBlockSize.SelectedItem!;
        int blocksW = _grayImage.Width / k;
        int blocksH = _grayImage.Height / k;

        if (blocksW < 1 || blocksH < 1)
        {
            MessageBox.Show(this, $"Görüntü boyutu ({_grayImage.Width}×{_grayImage.Height}), seçilen k={k} mozaik bloğundan küçük.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _currentBlockSize = k;
        (Bitmap mosaicGrid, Bitmap reduced, byte[,] averages) = BuildMosaicAndReduced(_grayImage, k);

        _blockAverages = averages;
        _mosaicGridImage = mosaicGrid;
        _reducedImage = reduced;

        ImageHelper.SetPictureBoxImage(_pbMosaicGrid, _mosaicGridImage);
        ImageHelper.SetPictureBoxImage(_pbReduced, _reducedImage);

        _lblMosaicTitle.Text = $"Izgaralı Gri Mozaik Görünümü ({blocksW * k} × {blocksH * k} px · {blocksH}×{blocksW} blok)";
        _lblReducedTitle.Text = $"Küçültülmüş Yeni Resim ({blocksW} × {blocksH} px)";
        _lblInfo.Text = $"Orijinal: {_grayImage.Width} × {_grayImage.Height}  ·  Blok: {k}×{k}  ·  Küçültülmüş Boyut: {blocksW} × {blocksH} px";
        _lblMouseValue.Text = "f_gray(i, j) = (Mozaik üzerinde gezinin)";
    }

    private static (Bitmap MosaicGrid, Bitmap Reduced, byte[,] Averages) BuildMosaicAndReduced(Bitmap graySource, int k)
    {
        int srcW = graySource.Width;
        int srcH = graySource.Height;
        int blocksW = srcW / k;
        int blocksH = srcH / k;
        int mosaicW = blocksW * k;
        int mosaicH = blocksH * k;

        var averages = new byte[blocksH, blocksW];
        var reducedBmp = new Bitmap(blocksW, blocksH, PixelFormat.Format32bppArgb);
        var mosaicBmp = new Bitmap(mosaicW, mosaicH, PixelFormat.Format32bppArgb);

        BitmapData srcData = graySource.LockBits(new Rectangle(0, 0, srcW, srcH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData redData = reducedBmp.LockBits(new Rectangle(0, 0, blocksW, blocksH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        BitmapData mosData = mosaicBmp.LockBits(new Rectangle(0, 0, mosaicW, mosaicH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            byte[] srcBytes = new byte[srcData.Stride * srcH];
            byte[] redBytes = new byte[redData.Stride * blocksH];
            byte[] mosBytes = new byte[mosData.Stride * mosaicH];

            Marshal.Copy(srcData.Scan0, srcBytes, 0, srcBytes.Length);

            int blockPixelCount = k * k;

            for (int bi = 0; bi < blocksH; bi++)
            {
                int startY = bi * k;
                int redRowOffset = bi * redData.Stride;

                for (int bj = 0; bj < blocksW; bj++)
                {
                    int startX = bj * k;

                    long sum = 0;
                    for (int y = startY; y < startY + k; y++)
                    {
                        int srcRow = y * srcData.Stride;
                        for (int x = startX; x < startX + k; x++)
                        {
                            sum += srcBytes[srcRow + (x * 4)];
                        }
                    }

                    byte avg = (byte)ImageHelper.Clamp((int)Math.Round(sum / (double)blockPixelCount));
                    averages[bi, bj] = avg;

                    int rIdx = redRowOffset + (bj * 4);
                    redBytes[rIdx] = avg;
                    redBytes[rIdx + 1] = avg;
                    redBytes[rIdx + 2] = avg;
                    redBytes[rIdx + 3] = 255;

                    for (int dy = 0; dy < k; dy++)
                    {
                        int mosRow = (startY + dy) * mosData.Stride;
                        for (int dx = 0; dx < k; dx++)
                        {
                            int mIdx = mosRow + ((startX + dx) * 4);
                            bool isGridLine = k >= 5 && (dx == 0 || dy == 0);

                            if (isGridLine)
                            {
                                mosBytes[mIdx] = 190;
                                mosBytes[mIdx + 1] = 150;
                                mosBytes[mIdx + 2] = 90;
                                mosBytes[mIdx + 3] = 255;
                            }
                            else
                            {
                                mosBytes[mIdx] = avg;
                                mosBytes[mIdx + 1] = avg;
                                mosBytes[mIdx + 2] = avg;
                                mosBytes[mIdx + 3] = 255;
                            }
                        }
                    }
                }
            }

            Marshal.Copy(redBytes, 0, redData.Scan0, redBytes.Length);
            Marshal.Copy(mosBytes, 0, mosData.Scan0, mosBytes.Length);
        }
        finally
        {
            graySource.UnlockBits(srcData);
            reducedBmp.UnlockBits(redData);
            mosaicBmp.UnlockBits(mosData);
        }

        return (mosaicBmp, reducedBmp, averages);
    }

    private void PbMosaicGrid_MouseInteract(object? sender, MouseEventArgs e)
    {
        if (_blockAverages is null || _pbMosaicGrid.Image is null) return;

        Point? imgPt = TranslateZoomMousePosition(_pbMosaicGrid, e.Location);
        if (imgPt is null) return;

        int blockRow = imgPt.Value.Y / _currentBlockSize;
        int blockCol = imgPt.Value.X / _currentBlockSize;

        int maxRows = _blockAverages.GetLength(0);
        int maxCols = _blockAverages.GetLength(1);

        if (blockRow >= 0 && blockRow < maxRows && blockCol >= 0 && blockCol < maxCols)
        {
            byte avgVal = _blockAverages[blockRow, blockCol];
            _lblMouseValue.Text = $"f_gray({blockRow}, {blockCol}) = {avgVal}";
        }
    }

    private static Point? TranslateZoomMousePosition(PictureBox pb, Point mouseLocation)
    {
        if (pb.Image is null || pb.ClientSize.Width <= 0 || pb.ClientSize.Height <= 0)
        {
            return null;
        }

        int imgW = pb.Image.Width;
        int imgH = pb.Image.Height;
        int boxW = pb.ClientSize.Width;
        int boxH = pb.ClientSize.Height;

        float scale = Math.Min((float)boxW / imgW, (float)boxH / imgH);
        float dispW = imgW * scale;
        float dispH = imgH * scale;
        float offsetX = (boxW - dispW) / 2f;
        float offsetY = (boxH - dispH) / 2f;

        if (mouseLocation.X < offsetX || mouseLocation.X >= offsetX + dispW ||
            mouseLocation.Y < offsetY || mouseLocation.Y >= offsetY + dispH)
        {
            return null;
        }

        int imgX = (int)((mouseLocation.X - offsetX) / scale);
        int imgY = (int)((mouseLocation.Y - offsetY) / scale);

        imgX = Math.Clamp(imgX, 0, imgW - 1);
        imgY = Math.Clamp(imgY, 0, imgH - 1);

        return new Point(imgX, imgY);
    }

    private void DisposeImages()
    {
        _originalImage?.Dispose();
        _originalImage = null;
        _grayImage?.Dispose();
        _grayImage = null;
        _mosaicGridImage = null;
        _reducedImage = null;
        ImageHelper.SetPictureBoxImage(_pbMosaicGrid, null);
        ImageHelper.SetPictureBoxImage(_pbReduced, null);
    }
}
