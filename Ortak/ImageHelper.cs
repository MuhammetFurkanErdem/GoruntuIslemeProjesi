using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace GoruntuIslemeProjesi.Ortak;

public static class ImageHelper
{
    /// <summary>
    /// OpenFileDialog ile seçilen görüntüyü dosyayı kilitlemeden belleğe Bitmap (32bppArgb) olarak yükler.
    /// </summary>
    public static Bitmap? OpenImageDialog(IWin32Window? owner = null)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Görüntü Seç",
            Filter = "Görüntü Dosyaları|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|PNG (*.png)|*.png|JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|Bitmap (*.bmp)|*.bmp|Tüm Dosyalar (*.*)|*.*"
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return null;
        }

        try
        {
            byte[] fileBytes = File.ReadAllBytes(dialog.FileName);
            using var ms = new MemoryStream(fileBytes);
            using var loaded = new Bitmap(ms);
            return CloneAs32bppArgb(loaded);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                owner,
                $"Görüntü yüklenirken hata oluştu:\n{ex.Message}",
                "Yükleme Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return null;
        }
    }

    /// <summary>
    /// Verilen görüntüyü SaveFileDialog aracılığıyla PNG, JPG veya BMP formatında kaydeder.
    /// </summary>
    public static bool SaveImageDialog(Image? img, string defaultFileName = "cikti.png", IWin32Window? owner = null)
    {
        if (img is null)
        {
            MessageBox.Show(
                owner,
                "Kaydedilecek bir görüntü bulunamadı.",
                "Uyarı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Görüntüyü Kaydet",
            Filter = "PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg|Bitmap (*.bmp)|*.bmp",
            DefaultExt = "png",
            FileName = defaultFileName,
            AddExtension = true
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return false;
        }

        try
        {
            string ext = Path.GetExtension(dialog.FileName).ToLowerInvariant();
            ImageFormat format = ext switch
            {
                ".jpg" or ".jpeg" => ImageFormat.Jpeg,
                ".bmp" => ImageFormat.Bmp,
                _ => ImageFormat.Png
            };

            using var copy = new Bitmap(img);
            copy.Save(dialog.FileName, format);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                owner,
                $"Görüntü kaydedilirken hata oluştu:\n{ex.Message}",
                "Kaydetme Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }
    }

    /// <summary>
    /// Verilen tamsayı değerini [0, 255] aralığına sınırlar.
    /// </summary>
    public static int Clamp(int value)
    {
        if (value < 0) return 0;
        if (value > 255) return 255;
        return value;
    }

    /// <summary>
    /// Görüntünün bağımsız 32bppArgb kopyasını oluşturur (dosya kilidi ve indeksli piksel sorunlarını önler).
    /// </summary>
    public static Bitmap CloneAs32bppArgb(Bitmap source)
    {
        var copy = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(copy))
        {
            g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
        }
        return copy;
    }

    /// <summary>
    /// 0.299*R + 0.587*G + 0.114*B formülüyle manuel piksel döngüsü kullanarak gri tonlama yapar.
    /// </summary>
    public static Bitmap ToGrayscale(Bitmap source)
    {
        int width = source.Width;
        int height = source.Height;

        using Bitmap src32 = source.PixelFormat == PixelFormat.Format32bppArgb
            ? (Bitmap)source.Clone()
            : CloneAs32bppArgb(source);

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

            for (int y = 0; y < height; y++)
            {
                int srcRow = y * srcStride;
                int dstRow = y * dstStride;
                for (int x = 0; x < width; x++)
                {
                    int srcIdx = srcRow + (x * 4);
                    int dstIdx = dstRow + (x * 4);

                    byte b = srcBytes[srcIdx];
                    byte g = srcBytes[srcIdx + 1];
                    byte r = srcBytes[srcIdx + 2];
                    byte a = srcBytes[srcIdx + 3];

                    byte gray = (byte)Clamp((int)Math.Round(0.299 * r + 0.587 * g + 0.114 * b));

                    dstBytes[dstIdx] = gray;
                    dstBytes[dstIdx + 1] = gray;
                    dstBytes[dstIdx + 2] = gray;
                    dstBytes[dstIdx + 3] = a;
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

    /// <summary>
    /// PictureBox içindeki önceki görüntüyü güvenli şekilde Dispose edip yeni görüntüyü atar.
    /// </summary>
    public static void SetPictureBoxImage(PictureBox pictureBox, Image? newImage)
    {
        Image? oldImage = pictureBox.Image;
        pictureBox.Image = newImage;
        if (oldImage is not null && !ReferenceEquals(oldImage, newImage))
        {
            oldImage.Dispose();
        }
    }

    /// <summary>
    /// Zoom veya Stretch modundaki PictureBox içinde görüntünün gerçek çizim dikdörtgenini hesaplar.
    /// </summary>
    public static RectangleF GetImageDisplayRectangle(PictureBox pb)
    {
        if (pb.Image is null || pb.ClientSize.Width <= 0 || pb.ClientSize.Height <= 0)
        {
            return RectangleF.Empty;
        }

        int imgW = pb.Image.Width;
        int imgH = pb.Image.Height;
        int boxW = pb.ClientSize.Width;
        int boxH = pb.ClientSize.Height;

        if (pb.SizeMode == PictureBoxSizeMode.StretchImage)
        {
            return new RectangleF(0, 0, boxW, boxH);
        }

        if (pb.SizeMode == PictureBoxSizeMode.Normal || pb.SizeMode == PictureBoxSizeMode.AutoSize)
        {
            return new RectangleF(0, 0, imgW, imgH);
        }

        if (pb.SizeMode == PictureBoxSizeMode.CenterImage)
        {
            return new RectangleF((boxW - imgW) / 2f, (boxH - imgH) / 2f, imgW, imgH);
        }

        // PictureBoxSizeMode.Zoom
        float scale = Math.Min((float)boxW / imgW, (float)boxH / imgH);
        float dispW = imgW * scale;
        float dispH = imgH * scale;
        float offsetX = (boxW - dispW) / 2f;
        float offsetY = (boxH - dispH) / 2f;
        return new RectangleF(offsetX, offsetY, dispW, dispH);
    }

    /// <summary>
    /// Zoom/Stretch PictureBox üzerindeki ekran fare koordinatını (e.X, e.Y) gerçek Bitmap piksel koordinatına çevirir.
    /// Fare görüntü alanı dışındaysa null (veya clampToBounds=true ise en yakın kenar pikseli) döner.
    /// </summary>
    public static Point? TranslateZoomMousePosition(PictureBox pb, Point mousePos, bool clampToBounds = false)
    {
        if (pb.Image is null) return null;

        RectangleF disp = GetImageDisplayRectangle(pb);
        if (disp.Width <= 0 || disp.Height <= 0) return null;

        if (!clampToBounds &&
            (mousePos.X < disp.Left || mousePos.X >= disp.Right ||
             mousePos.Y < disp.Top || mousePos.Y >= disp.Bottom))
        {
            return null;
        }

        float normX = (mousePos.X - disp.Left) / disp.Width;
        float normY = (mousePos.Y - disp.Top) / disp.Height;

        int imgX = (int)Math.Floor(normX * pb.Image.Width);
        int imgY = (int)Math.Floor(normY * pb.Image.Height);

        imgX = Math.Clamp(imgX, 0, pb.Image.Width - 1);
        imgY = Math.Clamp(imgY, 0, pb.Image.Height - 1);

        return new Point(imgX, imgY);
    }

    /// <summary>
    /// Gerçek Bitmap piksel koordinatını PictureBox ekran koordinatına çevirir (overlay çizimleri için).
    /// </summary>
    public static PointF ImageToPictureBoxPoint(PictureBox pb, PointF imagePoint)
    {
        if (pb.Image is null) return PointF.Empty;

        RectangleF disp = GetImageDisplayRectangle(pb);
        if (disp.Width <= 0 || disp.Height <= 0) return PointF.Empty;

        float sx = disp.Left + (imagePoint.X / pb.Image.Width) * disp.Width;
        float sy = disp.Top + (imagePoint.Y / pb.Image.Height) * disp.Height;
        return new PointF(sx, sy);
    }
}
