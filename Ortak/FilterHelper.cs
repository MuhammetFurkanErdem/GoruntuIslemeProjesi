namespace GoruntuIslemeProjesi.Ortak;

public enum BlurAlgorithm
{
    Mean,
    Median,
    Gaussian,
    Mode,
    Pyramid
}

public enum NormalizationMode
{
    Clamping,
    SmartEndpointPreserve,
    PreserveOriginalRange
}

public enum CompassMatrixType
{
    Compass,
    Kirsch,
    Robinson,
    Sobel8
}

public sealed record SharpenStats(
    int RawMinR, int RawMinG, int RawMinB,
    int RawMaxR, int RawMaxG, int RawMaxB,
    int OrigMin, int OrigMax,
    int GlobalRawMin, int GlobalRawMax,
    int TargetC, int TargetD,
    bool NormalizationApplied);

public sealed record UnsharpResult(
    FastBitmap Blurred,
    FastBitmap Edge,
    FastBitmap Sharpened,
    SharpenStats Stats);

public sealed record SobelResult(
    FastBitmap GxImage,
    FastBitmap GyImage,
    FastBitmap GxyImage,
    double[,] Magnitude,
    double[,] AngleDeg);

public sealed record CompassResult(
    FastBitmap EdgeImage,
    int[,] Magnitude,
    double[,] AngleDeg,
    int[,] WinningIndex);

/// <summary>
/// Hafta 5, 6 ve 7 için harici kütüphanesiz saf C# bulanıklaştırma, netleştirme, akıllı normalizasyon ve kenar bulma algoritmaları.
/// </summary>
public static class FilterHelper
{
    // =========================================================================
    // 1. BULANIKLAŞTIRMA ALGORİTMALARI (HAFTA 5)
    // =========================================================================

    public static FastBitmap ApplyBlur(FastBitmap src, BlurAlgorithm algorithm, int kernelSize, double sigma = 1.4)
    {
        return algorithm switch
        {
            BlurAlgorithm.Median => ApplyMedian(src, kernelSize),
            BlurAlgorithm.Gaussian => ApplyGaussian(src, kernelSize, sigma),
            BlurAlgorithm.Mode => ApplyModeFilter(src, kernelSize),
            BlurAlgorithm.Pyramid => ApplyPyramid(src, kernelSize),
            _ => ApplyMean(src, kernelSize)
        };
    }

    public static FastBitmap ApplyMean(FastBitmap src, int kernelSize)
    {
        kernelSize = EnsureOddSize(kernelSize);
        int radius = kernelSize / 2;
        int w = src.Width;
        int h = src.Height;
        int count = kernelSize * kernelSize;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int sumR = 0, sumG = 0, sumB = 0;
                for (int ky = -radius; ky <= radius; ky++)
                {
                    int sy = Math.Clamp(y + ky, 0, h - 1);
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Math.Clamp(x + kx, 0, w - 1);
                        src.GetPixel(sx, sy, out byte r, out byte g, out byte b);
                        sumR += r;
                        sumG += g;
                        sumB += b;
                    }
                }

                dst.SetPixel(x, y, (byte)(sumR / count), (byte)(sumG / count), (byte)(sumB / count));
            }
        }

        return dst;
    }

    /// <summary>
    /// Ders notu (W5 Slayt 24–27) yöntemi: Şablondaki pikselleri gri tona göre sıralayıp
    /// ortadaki pikselin R, G, B değerini birlikte atar.
    /// </summary>
    public static FastBitmap ApplyMedian(FastBitmap src, int kernelSize)
    {
        kernelSize = EnsureOddSize(kernelSize);
        int radius = kernelSize / 2;
        int w = src.Width;
        int h = src.Height;
        int total = kernelSize * kernelSize;
        int mid = total / 2;
        var dst = new FastBitmap(w, h);

        // (gray << 24) | (r << 16) | (g << 8) | b paketleme ile gri tona göre sıralarken R,G,B otomatik taşınır
        uint[] window = new uint[total];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int k = 0;
                for (int ky = -radius; ky <= radius; ky++)
                {
                    int sy = Math.Clamp(y + ky, 0, h - 1);
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Math.Clamp(x + kx, 0, w - 1);
                        src.GetPixel(sx, sy, out byte r, out byte g, out byte b);
                        uint gray = (uint)ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));
                        window[k++] = (gray << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
                    }
                }

                // Manuel eklemeli sıralama (küçük pencerelerde Array.Sort'tan bile hızlı)
                for (int i = 1; i < total; i++)
                {
                    uint key = window[i];
                    int j = i - 1;
                    while (j >= 0 && window[j] > key)
                    {
                        window[j + 1] = window[j];
                        j--;
                    }
                    window[j + 1] = key;
                }

                uint med = window[mid];
                dst.SetPixel(x, y, (byte)((med >> 16) & 0xFF), (byte)((med >> 8) & 0xFF), (byte)(med & 0xFF));
            }
        }

        return dst;
    }

    /// <summary>
    /// G(x, y) = 1/(2πσ²) * exp(-(x² + y²)/(2σ²)) formülüyle dinamik normalize Gauss çekirdeği üretir.
    /// </summary>
    public static double[,] GenerateGaussianKernel(int size, double sigma)
    {
        size = EnsureOddSize(size);
        sigma = Math.Max(0.1, sigma);
        int radius = size / 2;
        var kernel = new double[size, size];
        double twoSigmaSq = 2.0 * sigma * sigma;
        double coeff = 1.0 / (Math.PI * twoSigmaSq);
        double sum = 0.0;

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                double val = coeff * Math.Exp(-(x * x + y * y) / twoSigmaSq);
                kernel[y + radius, x + radius] = val;
                sum += val;
            }
        }

        if (sum > 0)
        {
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    kernel[r, c] /= sum;
                }
            }
        }

        return kernel;
    }

    /// <summary>
    /// Köşe değeri 1 olacak şekilde tamsayıya ölçeklenmiş Gauss matrisini döner (W5 Slayt 35–38 tablo gösterimi için).
    /// </summary>
    public static int[,] GenerateIntegerGaussianKernel(int size, double sigma)
    {
        double[,] raw = GenerateGaussianKernel(size, sigma);
        double corner = raw[0, 0];
        double scale = corner > 1e-12 ? 1.0 / corner : 1.0;

        var mat = new int[size, size];
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                mat[r, c] = Math.Max(1, (int)Math.Round(raw[r, c] * scale));
            }
        }
        return mat;
    }

    public static FastBitmap ApplyGaussian(FastBitmap src, int kernelSize, double sigma)
    {
        double[,] kernel = GenerateGaussianKernel(kernelSize, sigma);
        return ApplyConvolution(src, kernel);
    }

    /// <summary>
    /// W5 Ödev 7 (Slayt 53–54): Şablon içindeki pikselleri gri ton üzerinden sayıp
    /// en sık tekrarlanan (mod) gri tona sahip pikselin rengini atar.
    /// </summary>
    public static FastBitmap ApplyModeFilter(FastBitmap src, int kernelSize)
    {
        kernelSize = EnsureOddSize(kernelSize);
        int radius = kernelSize / 2;
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        int[] counts = new int[256];
        int[] sumR = new int[256];
        int[] sumG = new int[256];
        int[] sumB = new int[256];
        int[] touched = new int[kernelSize * kernelSize];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int touchedCount = 0;
                int bestGray = 0;
                int bestFreq = 0;

                for (int ky = -radius; ky <= radius; ky++)
                {
                    int sy = Math.Clamp(y + ky, 0, h - 1);
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Math.Clamp(x + kx, 0, w - 1);
                        src.GetPixel(sx, sy, out byte r, out byte g, out byte b);
                        int gray = ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));

                        if (counts[gray] == 0)
                        {
                            touched[touchedCount++] = gray;
                        }

                        counts[gray]++;
                        sumR[gray] += r;
                        sumG[gray] += g;
                        sumB[gray] += b;

                        if (counts[gray] > bestFreq)
                        {
                            bestFreq = counts[gray];
                            bestGray = gray;
                        }
                    }
                }

                byte outR = (byte)(sumR[bestGray] / bestFreq);
                byte outG = (byte)(sumG[bestGray] / bestFreq);
                byte outB = (byte)(sumB[bestGray] / bestFreq);
                dst.SetPixel(x, y, outR, outG, outB);

                // Sadece dokunulan indeksleri sıfırla (O(k^2))
                for (int t = 0; t < touchedCount; t++)
                {
                    int gIdx = touched[t];
                    counts[gIdx] = 0;
                    sumR[gIdx] = 0;
                    sumG[gIdx] = 0;
                    sumB[gIdx] = 0;
                }
            }
        }

        return dst;
    }

    /// <summary>
    /// W5 Ödev 8 (Slayt 55): Dıştan merkeze halkalarda doğrusal artan (1, 3, 5, 7...) piramit matrisi üretir.
    /// </summary>
    public static int[,] GeneratePyramidKernel(int size)
    {
        size = EnsureOddSize(size);
        var mat = new int[size, size];
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                int ring = Math.Min(Math.Min(r, c), Math.Min(size - 1 - r, size - 1 - c));
                mat[r, c] = 1 + (2 * ring);
            }
        }
        return mat;
    }

    public static FastBitmap ApplyPyramid(FastBitmap src, int kernelSize)
    {
        int[,] pyramid = GeneratePyramidKernel(kernelSize);
        int size = pyramid.GetLength(0);
        double sum = 0;
        for (int r = 0; r < size; r++)
            for (int c = 0; c < size; c++)
                sum += pyramid[r, c];

        var norm = new double[size, size];
        for (int r = 0; r < size; r++)
            for (int c = 0; c < size; c++)
                norm[r, c] = pyramid[r, c] / sum;

        return ApplyConvolution(src, norm);
    }

    public static FastBitmap ApplyConvolution(FastBitmap src, double[,] kernel)
    {
        int kH = kernel.GetLength(0);
        int kW = kernel.GetLength(1);
        int radY = kH / 2;
        int radX = kW / 2;
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double sumR = 0, sumG = 0, sumB = 0;
                for (int ky = -radY; ky <= radY; ky++)
                {
                    int sy = Math.Clamp(y + ky, 0, h - 1);
                    int kr = ky + radY;
                    for (int kx = -radX; kx <= radX; kx++)
                    {
                        int sx = Math.Clamp(x + kx, 0, w - 1);
                        double weight = kernel[kr, kx + radX];
                        src.GetPixel(sx, sy, out byte r, out byte g, out byte b);
                        sumR += r * weight;
                        sumG += g * weight;
                        sumB += b * weight;
                    }
                }

                dst.SetPixel(
                    x,
                    y,
                    (byte)ImageHelper.Clamp((int)Math.Round(sumR)),
                    (byte)ImageHelper.Clamp((int)Math.Round(sumG)),
                    (byte)ImageHelper.Clamp((int)Math.Round(sumB)));
            }
        }

        return dst;
    }

    // =========================================================================
    // 2. NETLEŞTİRME & AKILLI NORMALİZASYON (HAFTA 6)
    // =========================================================================

    public static UnsharpResult ApplyUnsharpMask(
        FastBitmap src,
        BlurAlgorithm blurMethod,
        int kernelSize,
        double k,
        double sigma,
        NormalizationMode normMode)
    {
        FastBitmap blurred = ApplyBlur(src, blurMethod, kernelSize, sigma);
        int w = src.Width;
        int h = src.Height;
        int pixelCount = w * h;

        int[] rawR = new int[pixelCount];
        int[] rawG = new int[pixelCount];
        int[] rawB = new int[pixelCount];

        var edgeImg = new FastBitmap(w, h);

        int minR = int.MaxValue, minG = int.MaxValue, minB = int.MaxValue;
        int maxR = int.MinValue, maxG = int.MinValue, maxB = int.MinValue;
        int origMin = 255, origMax = 0;

        int p = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte sr, out byte sg, out byte sb);
                blurred.GetPixel(x, y, out byte br, out byte bg, out byte bb);

                if (sr < origMin) origMin = sr; if (sg < origMin) origMin = sg; if (sb < origMin) origMin = sb;
                if (sr > origMax) origMax = sr; if (sg > origMax) origMax = sg; if (sb > origMax) origMax = sb;

                int dr = sr - br;
                int dg = sg - bg;
                int db = sb - bb;

                // Kenar görüntüsü (W6 Slayt 13: 2x ölçekli mutlak fark)
                edgeImg.SetPixel(
                    x, y,
                    (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(dr) * 2.0)),
                    (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(dg) * 2.0)),
                    (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(db) * 2.0)));

                int nr = (int)Math.Round(sr + k * dr);
                int ng = (int)Math.Round(sg + k * dg);
                int nb = (int)Math.Round(sb + k * db);

                rawR[p] = nr; rawG[p] = ng; rawB[p] = nb;
                p++;

                if (nr < minR) minR = nr; if (ng < minG) minG = ng; if (nb < minB) minB = nb;
                if (nr > maxR) maxR = nr; if (ng > maxG) maxG = ng; if (nb > maxB) maxB = nb;
            }
        }

        (FastBitmap sharpened, SharpenStats stats) = FinalizeSharpenBuffer(
            w, h, rawR, rawG, rawB,
            minR, minG, minB, maxR, maxG, maxB,
            origMin, origMax, normMode);

        return new UnsharpResult(blurred, edgeImg, sharpened, stats);
    }

    /// <summary>
    /// W6 Slayt 16–28: {0,-2,0, -2,11,-2, 0,-2,0} / 3 konvolüsyon matrisi ile netleştirme + akıllı normalizasyon.
    /// </summary>
    public static (FastBitmap Result, SharpenStats Stats) ApplySharpenConvolution(FastBitmap src, NormalizationMode normMode)
    {
        int w = src.Width;
        int h = src.Height;
        int pixelCount = w * h;

        int[] rawR = new int[pixelCount];
        int[] rawG = new int[pixelCount];
        int[] rawB = new int[pixelCount];

        int minR = int.MaxValue, minG = int.MaxValue, minB = int.MaxValue;
        int maxR = int.MinValue, maxG = int.MinValue, maxB = int.MinValue;
        int origMin = 255, origMax = 0;

        int p = 0;
        for (int y = 0; y < h; y++)
        {
            int ym = Math.Max(0, y - 1);
            int yp = Math.Min(h - 1, y + 1);

            for (int x = 0; x < w; x++)
            {
                int xm = Math.Max(0, x - 1);
                int xp = Math.Min(w - 1, x + 1);

                src.GetPixel(x, y, out byte cr, out byte cg, out byte cb);
                src.GetPixel(x, ym, out byte ur, out byte ug, out byte ub);
                src.GetPixel(x, yp, out byte dr, out byte dg, out byte db);
                src.GetPixel(xm, y, out byte lr, out byte lg, out byte lb);
                src.GetPixel(xp, y, out byte rr, out byte rg, out byte rb);

                if (cr < origMin) origMin = cr; if (cg < origMin) origMin = cg; if (cb < origMin) origMin = cb;
                if (cr > origMax) origMax = cr; if (cg > origMax) origMax = cg; if (cb > origMax) origMax = cb;

                int nr = (11 * cr - 2 * (ur + dr + lr + rr)) / 3;
                int ng = (11 * cg - 2 * (ug + dg + lg + rg)) / 3;
                int nb = (11 * cb - 2 * (ub + db + lb + rb)) / 3;

                rawR[p] = nr; rawG[p] = ng; rawB[p] = nb;
                p++;

                if (nr < minR) minR = nr; if (ng < minG) minG = ng; if (nb < minB) minB = nb;
                if (nr > maxR) maxR = nr; if (ng > maxG) maxG = ng; if (nb > maxB) maxB = nb;
            }
        }

        return FinalizeSharpenBuffer(
            w, h, rawR, rawG, rawB,
            minR, minG, minB, maxR, maxG, maxB,
            origMin, origMax, normMode);
    }

    private static (FastBitmap Image, SharpenStats Stats) FinalizeSharpenBuffer(
        int w, int h,
        int[] rawR, int[] rawG, int[] rawB,
        int minR, int minG, int minB,
        int maxR, int maxG, int maxB,
        int origMin, int origMax,
        NormalizationMode normMode)
    {
        int a = Math.Min(minR, Math.Min(minG, minB));
        int b = Math.Max(maxR, Math.Max(maxG, maxB));
        bool outOfRange = a < 0 || b > 255;

        int c = 0, d = 255;
        bool applyNorm = false;

        if (outOfRange && b > a && normMode != NormalizationMode.Clamping)
        {
            applyNorm = true;
            if (normMode == NormalizationMode.PreserveOriginalRange && origMax > origMin)
            {
                // Ödev 3: Resimde hiç siyah/beyaz yoksa (örn. 30-230) orijinal uç aralığına normalize et
                c = origMin;
                d = origMax;
            }
            else
            {
                // W6 Slayt 8: Aşmayan ucu kendi değerinde koru
                c = a < 0 ? 0 : a;
                d = b > 255 ? 255 : b;
            }
        }

        var dst = new FastBitmap(w, h);
        double scale = applyNorm ? (d - c) / (double)(b - a) : 1.0;

        int p = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int r = rawR[p];
                int g = rawG[p];
                int bv = rawB[p];
                p++;

                if (applyNorm)
                {
                    r = (int)Math.Round((r - a) * scale + c);
                    g = (int)Math.Round((g - a) * scale + c);
                    bv = (int)Math.Round((bv - a) * scale + c);
                }

                dst.SetPixel(x, y, (byte)ImageHelper.Clamp(r), (byte)ImageHelper.Clamp(g), (byte)ImageHelper.Clamp(bv));
            }
        }

        var stats = new SharpenStats(minR, minG, minB, maxR, maxG, maxB, origMin, origMax, a, b, c, d, applyNorm);
        return (dst, stats);
    }

    // =========================================================================
    // 3. KENAR BULMA ALGORİTMALARI (HAFTA 7)
    // =========================================================================

    public static SobelResult ApplySobel(FastBitmap src, bool useSqrt, int threshold = 0)
    {
        int w = src.Width;
        int h = src.Height;
        byte[,] gray = ToGrayMatrix(src);

        var gxImg = new FastBitmap(w, h);
        var gyImg = new FastBitmap(w, h);
        var gxyImg = new FastBitmap(w, h);
        var mag = new double[h, w];
        var angleDeg = new double[h, w];

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int p1 = gray[y - 1, x - 1], p2 = gray[y - 1, x], p3 = gray[y - 1, x + 1];
                int p4 = gray[y, x - 1], p6 = gray[y, x + 1];
                int p7 = gray[y + 1, x - 1], p8 = gray[y + 1, x], p9 = gray[y + 1, x + 1];

                int gxSigned = -p1 + p3 - 2 * p4 + 2 * p6 - p7 + p9;
                int gySigned = p1 + 2 * p2 + p3 - p7 - 2 * p8 - p9;

                int ax = Math.Abs(gxSigned);
                int ay = Math.Abs(gySigned);
                double gVal = useSqrt ? Math.Sqrt((double)gxSigned * gxSigned + (double)gySigned * gySigned) : (ax + ay);

                mag[y, x] = gVal;

                // W7 Slayt 5: 0° yatay çizgi (alt siyah→üst beyaz), 90° dikey çizgi, 0..360° saatin tersine
                double deg = Math.Atan2(gxSigned, gySigned) * 180.0 / Math.PI;
                if (deg < 0) deg += 360.0;
                angleDeg[y, x] = deg;

                byte cx = (byte)ImageHelper.Clamp(ax);
                byte cy = (byte)ImageHelper.Clamp(ay);
                byte cxy = threshold > 0
                    ? (gVal >= threshold ? (byte)255 : (byte)0)
                    : (byte)ImageHelper.Clamp((int)Math.Round(gVal));

                gxImg.SetPixel(x, y, cx, cx, cx);
                gyImg.SetPixel(x, y, cy, cy, cy);
                gxyImg.SetPixel(x, y, cxy, cxy, cxy);
            }
        }

        return new SobelResult(gxImg, gyImg, gxyImg, mag, angleDeg);
    }

    public static FastBitmap ApplyPrewitt(FastBitmap src, bool useSqrt, int threshold = 0)
    {
        int w = src.Width;
        int h = src.Height;
        byte[,] gray = ToGrayMatrix(src);
        var dst = new FastBitmap(w, h);

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int p1 = gray[y - 1, x - 1], p2 = gray[y - 1, x], p3 = gray[y - 1, x + 1];
                int p4 = gray[y, x - 1], p6 = gray[y, x + 1];
                int p7 = gray[y + 1, x - 1], p8 = gray[y + 1, x], p9 = gray[y + 1, x + 1];

                int gx = Math.Abs(-p1 + p3 - p4 + p6 - p7 + p9);
                int gy = Math.Abs(p1 + p2 + p3 - p7 - p8 - p9);
                double gVal = useSqrt ? Math.Sqrt((double)gx * gx + (double)gy * gy) : (gx + gy);

                byte c = threshold > 0
                    ? (gVal >= threshold ? (byte)255 : (byte)0)
                    : (byte)ImageHelper.Clamp((int)Math.Round(gVal));

                dst.SetPixel(x, y, c, c, c);
            }
        }

        return dst;
    }

    public static FastBitmap ApplyRobertsCross(FastBitmap src, bool useSqrt, int threshold = 0)
    {
        int w = src.Width;
        int h = src.Height;
        byte[,] gray = ToGrayMatrix(src);
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h - 1; y++)
        {
            for (int x = 0; x < w - 1; x++)
            {
                int p1 = gray[y, x];
                int p2 = gray[y, x + 1];
                int p3 = gray[y + 1, x];
                int p4 = gray[y + 1, x + 1];

                int gx = Math.Abs(p1 - p4);
                int gy = Math.Abs(p2 - p3);
                double gVal = useSqrt ? Math.Sqrt((double)gx * gx + (double)gy * gy) : (gx + gy);

                byte c = threshold > 0
                    ? (gVal >= threshold ? (byte)255 : (byte)0)
                    : (byte)ImageHelper.Clamp((int)Math.Round(gVal));

                dst.SetPixel(x, y, c, c, c);
            }
        }

        return dst;
    }

    /// <summary>
    /// W7 Slayt 31, 32, 45–47: List&lt;int[,]&gt; yapısıyla 8 yönlü Compass, Kirsch, Robinson ve Sobel8 şablonları.
    /// Her şablonun karşılık geldiği çizgi yön açısı (0, 45, 90, 135, 180, 225, 270, 315) sıralı olarak hizalanmıştır.
    /// </summary>
    public static List<int[,]> GetCompassTemplates(CompassMatrixType type)
    {
        return type switch
        {
            // Tüm tiplerde indeks i => açı = i * 45° (0°: yatay çizgi, 45°: '/' çapraz, 90°: dikey, 135°: '\' çapraz ...)
            CompassMatrixType.Kirsch =>
            [
                new[,] { {  5,  5,  5 }, { -3,  0, -3 }, { -3, -3, -3 } }, // 0°
                new[,] { { -3,  5,  5 }, { -3,  0,  5 }, { -3, -3, -3 } }, // 45°
                new[,] { { -3, -3,  5 }, { -3,  0,  5 }, { -3, -3,  5 } }, // 90°
                new[,] { { -3, -3, -3 }, { -3,  0,  5 }, { -3,  5,  5 } }, // 135°
                new[,] { { -3, -3, -3 }, { -3,  0, -3 }, {  5,  5,  5 } }, // 180°
                new[,] { { -3, -3, -3 }, {  5,  0, -3 }, {  5,  5, -3 } }, // 225°
                new[,] { {  5, -3, -3 }, {  5,  0, -3 }, {  5, -3, -3 } }, // 270°
                new[,] { {  5,  5, -3 }, {  5,  0, -3 }, { -3, -3, -3 } }  // 315°
            ],
            CompassMatrixType.Robinson =>
            [
                new[,] { {  1,  1,  1 }, {  0,  0,  0 }, { -1, -1, -1 } }, // 0°
                new[,] { {  0,  1,  1 }, { -1,  0,  1 }, { -1, -1,  0 } }, // 45°
                new[,] { { -1,  0,  1 }, { -1,  0,  1 }, { -1,  0,  1 } }, // 90°
                new[,] { { -1, -1,  0 }, { -1,  0,  1 }, {  0,  1,  1 } }, // 135°
                new[,] { { -1, -1, -1 }, {  0,  0,  0 }, {  1,  1,  1 } }, // 180°
                new[,] { {  0, -1, -1 }, {  1,  0, -1 }, {  1,  1,  0 } }, // 225°
                new[,] { {  1,  0, -1 }, {  1,  0, -1 }, {  1,  0, -1 } }, // 270°
                new[,] { {  1,  1,  0 }, {  1,  0, -1 }, {  0, -1, -1 } }  // 315°
            ],
            CompassMatrixType.Sobel8 =>
            [
                new[,] { {  1,  2,  1 }, {  0,  0,  0 }, { -1, -2, -1 } }, // 0°
                new[,] { {  0,  1,  2 }, { -1,  0,  1 }, { -2, -1,  0 } }, // 45°
                new[,] { { -1,  0,  1 }, { -2,  0,  2 }, { -1,  0,  1 } }, // 90°
                new[,] { { -2, -1,  0 }, { -1,  0,  1 }, {  0,  1,  2 } }, // 135°
                new[,] { { -1, -2, -1 }, {  0,  0,  0 }, {  1,  2,  1 } }, // 180°
                new[,] { {  0, -1, -2 }, {  1,  0, -1 }, {  2,  1,  0 } }, // 225°
                new[,] { {  1,  0, -1 }, {  2,  0, -2 }, {  1,  0, -1 } }, // 270°
                new[,] { {  2,  1,  0 }, {  1,  0, -1 }, {  0, -1, -2 } }  // 315°
            ],
            // Prewitt Compass (W7 Slayt 31 & 46)
            _ =>
            [
                new[,] { { -1, -1, -1 }, {  1, -2,  1 }, {  1,  1,  1 } }, // 0°
                new[,] { { -1, -1,  1 }, { -1, -2,  1 }, {  1,  1,  1 } }, // 45°
                new[,] { { -1,  1,  1 }, { -1, -2,  1 }, { -1,  1,  1 } }, // 90°
                new[,] { {  1,  1,  1 }, { -1, -2,  1 }, { -1, -1,  1 } }, // 135°
                new[,] { {  1,  1,  1 }, {  1, -2,  1 }, { -1, -1, -1 } }, // 180°
                new[,] { {  1,  1,  1 }, {  1, -2, -1 }, {  1, -1, -1 } }, // 225°
                new[,] { {  1,  1, -1 }, {  1, -2, -1 }, {  1,  1, -1 } }, // 270°
                new[,] { {  1, -1, -1 }, {  1, -2, -1 }, {  1,  1,  1 } }  // 315°
            ]
        };
    }

    public static CompassResult ApplyCompass(FastBitmap src, CompassMatrixType type, int threshold = 0)
    {
        List<int[,]> templates = GetCompassTemplates(type);
        int w = src.Width;
        int h = src.Height;
        byte[,] gray = ToGrayMatrix(src);

        var edgeImg = new FastBitmap(w, h);
        var mag = new int[h, w];
        var angleDeg = new double[h, w];
        var winIdx = new int[h, w];

        // Kirsch değerleri -15..+15 aralığında olduğu için görsel ölçekleme katsayısı
        double normDivisor = type == CompassMatrixType.Kirsch ? 3.0 : 1.0;

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int p00 = gray[y - 1, x - 1], p01 = gray[y - 1, x], p02 = gray[y - 1, x + 1];
                int p10 = gray[y, x - 1],     p11 = gray[y, x],     p12 = gray[y, x + 1];
                int p20 = gray[y + 1, x - 1], p21 = gray[y + 1, x], p22 = gray[y + 1, x + 1];

                int bestVal = int.MinValue;
                int bestIndex = 0;

                for (int m = 0; m < templates.Count; m++)
                {
                    int[,] mat = templates[m];
                    int val =
                        mat[0, 0] * p00 + mat[0, 1] * p01 + mat[0, 2] * p02 +
                        mat[1, 0] * p10 + mat[1, 1] * p11 + mat[1, 2] * p12 +
                        mat[2, 0] * p20 + mat[2, 1] * p21 + mat[2, 2] * p22;

                    // İşaretli maksimum tüm 8 yönü (0..315°) çakışmasız ayırt eder
                    if (val > bestVal)
                    {
                        bestVal = val;
                        bestIndex = m;
                    }
                }

                int gm = Math.Max(0, (int)Math.Round(bestVal / normDivisor));
                mag[y, x] = gm;
                winIdx[y, x] = bestIndex;
                angleDeg[y, x] = bestIndex * 45.0;

                byte c = threshold > 0
                    ? (gm >= threshold ? (byte)255 : (byte)0)
                    : (byte)ImageHelper.Clamp(gm);
                edgeImg.SetPixel(x, y, c, c, c);
            }
        }

        return new CompassResult(edgeImg, mag, angleDeg, winIdx);
    }

    /// <summary>
    /// Tam 5 aşamalı manuel C# Canny Kenar Bulma:
    /// (1) Gri dönüşüm, (2) 5×5 Gauss yumuşatma, (3) Sobel gradyan büyüklüğü ve yön açısı,
    /// (4) 4 yönlü Non-Maximum Suppression, (5) Çift eşikleme + Stack/BFS Hysteresis kenar takibi.
    /// </summary>
    public static FastBitmap ApplyCanny(FastBitmap src, double sigma, int lowThreshold, int highThreshold)
    {
        if (lowThreshold > highThreshold) (lowThreshold, highThreshold) = (highThreshold, lowThreshold);

        int w = src.Width;
        int h = src.Height;

        // 1) Gri dönüşüm + 2) 5x5 Gauss yumuşatma
        FastBitmap smoothed = ApplyGaussian(src, 5, Math.Max(0.4, sigma));
        byte[,] gray = ToGrayMatrix(smoothed);

        // 3) Sobel gradyan büyüklüğü ve açısı
        var mag = new double[h, w];
        var dir = new byte[h, w]; // 0: 0°, 1: 45°, 2: 90°, 3: 135°

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int gx = -gray[y - 1, x - 1] + gray[y - 1, x + 1]
                         - 2 * gray[y, x - 1] + 2 * gray[y, x + 1]
                         - gray[y + 1, x - 1] + gray[y + 1, x + 1];

                int gy = -gray[y - 1, x - 1] - 2 * gray[y - 1, x] - gray[y - 1, x + 1]
                         + gray[y + 1, x - 1] + 2 * gray[y + 1, x] + gray[y + 1, x + 1];

                mag[y, x] = Math.Sqrt((double)gx * gx + (double)gy * gy);

                double angle = Math.Atan2(gy, gx) * 180.0 / Math.PI;
                if (angle < 0) angle += 180.0;

                if (angle < 22.5 || angle >= 157.5) dir[y, x] = 0;
                else if (angle < 67.5) dir[y, x] = 1;
                else if (angle < 112.5) dir[y, x] = 2;
                else dir[y, x] = 3;
            }
        }

        // 4) 4 yönlü Non-Maximum Suppression (NMS)
        var nms = new double[h, w];
        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                double m = mag[y, x];
                double q, r;
                switch (dir[y, x])
                {
                    case 0:
                        q = mag[y, x + 1]; r = mag[y, x - 1];
                        break;
                    case 1:
                        q = mag[y + 1, x + 1]; r = mag[y - 1, x - 1];
                        break;
                    case 2:
                        q = mag[y + 1, x]; r = mag[y - 1, x];
                        break;
                    default:
                        q = mag[y - 1, x + 1]; r = mag[y + 1, x - 1];
                        break;
                }

                nms[y, x] = (m >= q && m >= r) ? m : 0.0;
            }
        }

        // 5) Çift Eşikleme + Stack tabanlı Hysteresis kenar takibi
        // 0 = yok, 1 = zayıf (weak), 2 = güçlü (strong)
        var state = new byte[h, w];
        var stack = new Stack<(int X, int Y)>();

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                double val = nms[y, x];
                if (val >= highThreshold)
                {
                    state[y, x] = 2;
                    stack.Push((x, y));
                }
                else if (val >= lowThreshold)
                {
                    state[y, x] = 1;
                }
            }
        }

        while (stack.Count > 0)
        {
            (int cx, int cy) = stack.Pop();
            for (int dy = -1; dy <= 1; dy++)
            {
                int ny = cy + dy;
                if (ny <= 0 || ny >= h - 1) continue;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx;
                    if (nx <= 0 || nx >= w - 1) continue;
                    if (state[ny, nx] == 1)
                    {
                        state[ny, nx] = 2;
                        stack.Push((nx, ny));
                    }
                }
            }
        }

        var dst = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                byte v = state[y, x] == 2 ? (byte)255 : (byte)0;
                dst.SetPixel(x, y, v, v, v);
            }
        }

        return dst;
    }

    public static FastBitmap ApplyBlurEdge(FastBitmap src, int kernelSize, double scale = 2.0)
    {
        FastBitmap blurred = ApplyMean(src, kernelSize);
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte sr, out byte sg, out byte sb);
                blurred.GetPixel(x, y, out byte br, out byte bg, out byte bb);

                byte r = (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(sr - br) * scale));
                byte g = (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(sg - bg) * scale));
                byte b = (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(sb - bb) * scale));
                dst.SetPixel(x, y, r, g, b);
            }
        }

        return dst;
    }

    /// <summary>
    /// Gri görüntüde k×k (veya 3×3) minimum (aşındırma / erosion) filtresi uygulayıp |Orijinal - Aşındırılmış| kenar üretir.
    /// </summary>
    public static FastBitmap ApplyErosionEdge(FastBitmap src, int kernelSize = 3, double boost = 2.0)
    {
        kernelSize = EnsureOddSize(kernelSize);
        int radius = kernelSize / 2;
        int w = src.Width;
        int h = src.Height;
        byte[,] gray = ToGrayMatrix(src);
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                byte minVal = 255;
                for (int ky = -radius; ky <= radius; ky++)
                {
                    int sy = Math.Clamp(y + ky, 0, h - 1);
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Math.Clamp(x + kx, 0, w - 1);
                        byte v = gray[sy, sx];
                        if (v < minVal) minVal = v;
                    }
                }

                byte diff = (byte)ImageHelper.Clamp((int)Math.Round(Math.Abs(gray[y, x] - minVal) * boost));
                dst.SetPixel(x, y, diff, diff, diff);
            }
        }

        return dst;
    }

    public static byte[,] ToGrayMatrix(FastBitmap src)
    {
        int w = src.Width;
        int h = src.Height;
        var gray = new byte[h, w];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                gray[y, x] = (byte)ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));
            }
        }
        return gray;
    }

    public static Color HsvToColor(double hueDeg, double sat = 1.0, double val = 1.0)
    {
        double h = ((hueDeg % 360.0) + 360.0) % 360.0;
        double c = val * sat;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = val - c;

        double r1, g1, b1;
        if (h < 60) (r1, g1, b1) = (c, x, 0);
        else if (h < 120) (r1, g1, b1) = (x, c, 0);
        else if (h < 180) (r1, g1, b1) = (0, c, x);
        else if (h < 240) (r1, g1, b1) = (0, x, c);
        else if (h < 300) (r1, g1, b1) = (x, 0, c);
        else (r1, g1, b1) = (c, 0, x);

        return Color.FromArgb(
            ImageHelper.Clamp((int)Math.Round((r1 + m) * 255.0)),
            ImageHelper.Clamp((int)Math.Round((g1 + m) * 255.0)),
            ImageHelper.Clamp((int)Math.Round((b1 + m) * 255.0)));
    }

    public static int EnsureOddSize(int size)
    {
        if (size < 3) return 3;
        return size % 2 == 0 ? size + 1 : size;
    }
}
