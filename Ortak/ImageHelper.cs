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
}
