using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace GoruntuIslemeProjesi.Ortak;

/// <summary>
/// LockBits tabanlı, unsafe kod gerektirmeyen hızlı piksel okuma/yazma tamponu.
/// Tüm piksel işlemleri standart Format32bppArgb (B, G, R, A) byte dizisi üzerinden saf C# döngüleriyle yapılır.
/// </summary>
public sealed class FastBitmap
{
    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public byte[] Pixels { get; }

    public FastBitmap(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;
        Stride = width * 4;
        Pixels = new byte[Stride * height];

        // Varsayılan olarak alfa = 255, renk = siyah (0,0,0)
        for (int i = 3; i < Pixels.Length; i += 4)
        {
            Pixels[i] = 255;
        }
    }

    private FastBitmap(int width, int height, int stride, byte[] pixels)
    {
        Width = width;
        Height = height;
        Stride = stride;
        Pixels = pixels;
    }

    public static FastBitmap FromBitmap(Bitmap source)
    {
        using Bitmap src32 = source.PixelFormat == PixelFormat.Format32bppArgb
            ? (Bitmap)source.Clone()
            : ImageHelper.CloneAs32bppArgb(source);

        int w = src32.Width;
        int h = src32.Height;
        var rect = new Rectangle(0, 0, w, h);
        BitmapData data = src32.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            byte[] buffer = new byte[stride * h];
            Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
            return new FastBitmap(w, h, stride, buffer);
        }
        finally
        {
            src32.UnlockBits(data);
        }
    }

    public Bitmap ToBitmap()
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        var rect = new Rectangle(0, 0, Width, Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            if (data.Stride == Stride)
            {
                Marshal.Copy(Pixels, 0, data.Scan0, Pixels.Length);
            }
            else
            {
                int rowBytes = Width * 4;
                for (int y = 0; y < Height; y++)
                {
                    Marshal.Copy(Pixels, y * Stride, IntPtr.Add(data.Scan0, y * data.Stride), rowBytes);
                }
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }
        return bmp;
    }

    public FastBitmap Clone()
    {
        byte[] copy = new byte[Pixels.Length];
        Buffer.BlockCopy(Pixels, 0, copy, 0, Pixels.Length);
        return new FastBitmap(Width, Height, Stride, copy);
    }

    public void GetPixel(int x, int y, out byte r, out byte g, out byte b)
    {
        int idx = (y * Stride) + (x * 4);
        b = Pixels[idx];
        g = Pixels[idx + 1];
        r = Pixels[idx + 2];
    }

    public void GetPixel(int x, int y, out byte r, out byte g, out byte b, out byte a)
    {
        int idx = (y * Stride) + (x * 4);
        b = Pixels[idx];
        g = Pixels[idx + 1];
        r = Pixels[idx + 2];
        a = Pixels[idx + 3];
    }

    public Color GetColor(int x, int y)
    {
        int idx = (y * Stride) + (x * 4);
        return Color.FromArgb(Pixels[idx + 3], Pixels[idx + 2], Pixels[idx + 1], Pixels[idx]);
    }

    public void SetPixel(int x, int y, byte r, byte g, byte b, byte a = 255)
    {
        int idx = (y * Stride) + (x * 4);
        Pixels[idx] = b;
        Pixels[idx + 1] = g;
        Pixels[idx + 2] = r;
        Pixels[idx + 3] = a;
    }

    public void SetPixel(int x, int y, Color color)
    {
        int idx = (y * Stride) + (x * 4);
        Pixels[idx] = color.B;
        Pixels[idx + 1] = color.G;
        Pixels[idx + 2] = color.R;
        Pixels[idx + 3] = color.A;
    }

    public void Fill(byte r, byte g, byte b, byte a = 255)
    {
        for (int y = 0; y < Height; y++)
        {
            int row = y * Stride;
            for (int x = 0; x < Width; x++)
            {
                int idx = row + (x * 4);
                Pixels[idx] = b;
                Pixels[idx + 1] = g;
                Pixels[idx + 2] = r;
                Pixels[idx + 3] = a;
            }
        }
    }
}
