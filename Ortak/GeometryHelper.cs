namespace GoruntuIslemeProjesi.Ortak;

/// <summary>
/// Saf analitik geometri yardımcıları: Ray-Casting Point-in-Polygon testi ve Bilinear İnterpolasyon.
/// </summary>
public static class GeometryHelper
{
    /// <summary>
    /// Ray-Casting (Işın Kesişimi) algoritması ile (px, py) noktasının kapalı çokgen içinde olup olmadığını kontrol eder.
    /// GraphicsPath.IsVisible kullanılmaz; tamamen saf analitik geometri ile hesaplanır.
    /// </summary>
    public static bool IsPointInPolygon(double px, double py, IReadOnlyList<Point> polygon)
    {
        int count = polygon.Count;
        if (count < 3) return false;

        bool inside = false;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            double xi = polygon[i].X;
            double yi = polygon[i].Y;
            double xj = polygon[j].X;
            double yj = polygon[j].Y;

            // Kenar yatay ışını (y = py) kesiyor mu?
            bool intersectsY = (yi > py) != (yj > py);
            if (intersectsY)
            {
                double intersectX = xj + (py - yj) * (xi - xj) / (yi - yj);
                if (px < intersectX)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }

    /// <summary>
    /// Kapalı çokgen için görüntü boyutunda piksel içi maskesi (bool[height, width]) üretir.
    /// Sınırlayıcı kutu (bounding box) optimizasyonu ile hızlı çalışır.
    /// </summary>
    public static bool[,] BuildPolygonMask(int width, int height, IReadOnlyList<Point> polygon)
    {
        var mask = new bool[height, width];
        if (polygon.Count < 3) return mask;

        int minX = width - 1, maxX = 0, minY = height - 1, maxY = 0;
        for (int i = 0; i < polygon.Count; i++)
        {
            if (polygon[i].X < minX) minX = polygon[i].X;
            if (polygon[i].X > maxX) maxX = polygon[i].X;
            if (polygon[i].Y < minY) minY = polygon[i].Y;
            if (polygon[i].Y > maxY) maxY = polygon[i].Y;
        }

        minX = Math.Clamp(minX, 0, width - 1);
        maxX = Math.Clamp(maxX, 0, width - 1);
        minY = Math.Clamp(minY, 0, height - 1);
        maxY = Math.Clamp(maxY, 0, height - 1);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (IsPointInPolygon(x + 0.5, y + 0.5, polygon))
                {
                    mask[y, x] = true;
                }
            }
        }

        return mask;
    }

    /// <summary>
    /// Ondalıklı (x, y) koordinatı için 4 komşu pikselden ağırlıklı Bilinear İnterpolasyon ile RGB hesaplar.
    /// </summary>
    public static bool SampleBilinear(FastBitmap src, double x, double y, out byte r, out byte g, out byte b)
    {
        if (x < 0 || y < 0 || x > src.Width - 1 || y > src.Height - 1)
        {
            r = g = b = 0;
            return false;
        }

        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        int x1 = Math.Min(x0 + 1, src.Width - 1);
        int y1 = Math.Min(y0 + 1, src.Height - 1);

        double dx = x - x0;
        double dy = y - y0;
        double w00 = (1.0 - dx) * (1.0 - dy);
        double w10 = dx * (1.0 - dy);
        double w01 = (1.0 - dx) * dy;
        double w11 = dx * dy;

        src.GetPixel(x0, y0, out byte r00, out byte g00, out byte b00);
        src.GetPixel(x1, y0, out byte r10, out byte g10, out byte b10);
        src.GetPixel(x0, y1, out byte r01, out byte g01, out byte b01);
        src.GetPixel(x1, y1, out byte r11, out byte g11, out byte b11);

        r = (byte)ImageHelper.Clamp((int)Math.Round(r00 * w00 + r10 * w10 + r01 * w01 + r11 * w11));
        g = (byte)ImageHelper.Clamp((int)Math.Round(g00 * w00 + g10 * w10 + g01 * w01 + g11 * w11));
        b = (byte)ImageHelper.Clamp((int)Math.Round(b00 * w00 + b10 * w10 + b01 * w01 + b11 * w11));
        return true;
    }

    /// <summary>
    /// İleri haritalama sonucu boş kalan pikselleri 3×3 (9 piksel) komşuluktaki dolu piksellerin ortalamasıyla doldurur.
    /// </summary>
    public static FastBitmap FillAliasHoles3x3(FastBitmap src, bool[,] filledMask)
    {
        FastBitmap dst = src.Clone();
        int w = src.Width;
        int h = src.Height;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (filledMask[y, x]) continue;

                int sumR = 0, sumG = 0, sumB = 0, count = 0;
                for (int ky = -1; ky <= 1; ky++)
                {
                    int ny = y + ky;
                    if (ny < 0 || ny >= h) continue;

                    for (int kx = -1; kx <= 1; kx++)
                    {
                        int nx = x + kx;
                        if (nx < 0 || nx >= w) continue;
                        if (!filledMask[ny, nx]) continue;

                        src.GetPixel(nx, ny, out byte r, out byte g, out byte b);
                        sumR += r;
                        sumG += g;
                        sumB += b;
                        count++;
                    }
                }

                if (count > 0)
                {
                    dst.SetPixel(
                        x,
                        y,
                        (byte)ImageHelper.Clamp((int)Math.Round(sumR / (double)count)),
                        (byte)ImageHelper.Clamp((int)Math.Round(sumG / (double)count)),
                        (byte)ImageHelper.Clamp((int)Math.Round(sumB / (double)count)));
                }
            }
        }

        return dst;
    }
}
