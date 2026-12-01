namespace GoruntuIslemeProjesi.Ortak;

public enum MorphOperation
{
    Erosion,
    Dilation,
    Opening,
    Closing
}

public enum StructuringElement
{
    Square3x3,
    Cross5
}

public readonly record struct RgbRange(
    byte MinR, byte MaxR,
    byte MinG, byte MaxG,
    byte MinB, byte MaxB)
{
    public bool Contains(byte r, byte g, byte b) =>
        r >= MinR && r <= MaxR &&
        g >= MinG && g <= MaxG &&
        b >= MinB && b <= MaxB;
}

public sealed record ComponentInfo(
    int LabelId,
    int PixelCount,
    int MinX,
    int MaxX,
    int MinY,
    int MaxY,
    double CenterX,
    double CenterY,
    int Width,
    int Height,
    Color DisplayColor)
{
    public double BoundingBoxArea => Math.Max(1.0, (double)Width * Height);
    public double Solidity => PixelCount / BoundingBoxArea;
    public double AspectRatio => Height / Math.Max(1.0, (double)Width);
    public double Diameter => ((MaxX - MinX + 1) + (MaxY - MinY + 1)) / 2.0;
}

public sealed record CclResult(
    FastBitmap ColoredImage,
    int[,] Labels,
    List<ComponentInfo> Components);

/// <summary>
/// Hafta 8, 9 ve 10 için harici kütüphanesiz saf C# Bağlı Bileşen Etiketleme (CCL),
/// Morfolojik İşlemler (9'luk Kare / 5'lik Artı, İkili ve RGB Aralıklı), Otsu Eşikleme ve Yeniden Boyutlandırma yardımcıları.
/// </summary>
public static class MorphologyHelper
{
    private static readonly (int Dx, int Dy)[] Square3x3Offsets =
    [
        (-1, -1), (0, -1), (1, -1),
        (-1,  0), (0,  0), (1,  0),
        (-1,  1), (0,  1), (1,  1)
    ];

    private static readonly (int Dx, int Dy)[] Cross5Offsets =
    [
        (0, -1), (-1, 0), (0, 0), (1, 0), (0, 1)
    ];

    /// <summary>
    /// Saf C# iki geçişli Union-Find Bağlı Bileşen Etiketleme (Connected Components Labeling).
    /// Beyaz pikselleri (gri >= foregroundThreshold) 8-komşuluk veya 4-komşuluk ile bağımsız bölgelere ayırır.
    /// </summary>
    public static CclResult ConnectedComponentsLabeling(
        FastBitmap binarySrc,
        bool use8Connectivity = true,
        int foregroundThreshold = 128)
    {
        int w = binarySrc.Width;
        int h = binarySrc.Height;
        var labels = new int[h, w];

        int maxLabels = (w * h) / 2 + 16;
        int[] parent = new int[maxLabels];
        int nextLabel = 1;

        int FindRoot(int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }
            return x;
        }

        void Union(int a, int b)
        {
            int ra = FindRoot(a);
            int rb = FindRoot(b);
            if (ra == rb) return;
            if (ra < rb) parent[rb] = ra;
            else parent[ra] = rb;
        }

        // 1. Geçiş: Geçici etiketler ve denklik birleştirmesi
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                binarySrc.GetPixel(x, y, out byte r, out byte g, out byte b);
                int gray = (r + g + b) / 3;
                if (gray < foregroundThreshold) continue;

                int minNeighbor = 0;
                int nLeft = x > 0 ? labels[y, x - 1] : 0;
                int nTop = y > 0 ? labels[y - 1, x] : 0;
                int nTopLeft = (use8Connectivity && x > 0 && y > 0) ? labels[y - 1, x - 1] : 0;
                int nTopRight = (use8Connectivity && x < w - 1 && y > 0) ? labels[y - 1, x + 1] : 0;

                void CheckNeighbor(int nl)
                {
                    if (nl == 0) return;
                    int root = FindRoot(nl);
                    if (minNeighbor == 0 || root < minNeighbor)
                        minNeighbor = root;
                }

                CheckNeighbor(nLeft);
                CheckNeighbor(nTop);
                CheckNeighbor(nTopLeft);
                CheckNeighbor(nTopRight);

                if (minNeighbor == 0)
                {
                    if (nextLabel >= parent.Length)
                    {
                        Array.Resize(ref parent, parent.Length * 2);
                    }
                    parent[nextLabel] = nextLabel;
                    labels[y, x] = nextLabel;
                    nextLabel++;
                }
                else
                {
                    labels[y, x] = minNeighbor;
                    if (nLeft > 0) Union(minNeighbor, nLeft);
                    if (nTop > 0) Union(minNeighbor, nTop);
                    if (nTopLeft > 0) Union(minNeighbor, nTopLeft);
                    if (nTopRight > 0) Union(minNeighbor, nTopRight);
                }
            }
        }

        // 2. Geçiş: Kök etiketleri ardışık (1..K) sıkıştır ve istatistikleri topla
        var rootToCompact = new Dictionary<int, int>();
        var pixelCounts = new List<int>();
        var minXs = new List<int>();
        var maxXs = new List<int>();
        var minYs = new List<int>();
        var maxYs = new List<int>();
        var sumXs = new List<long>();
        var sumYs = new List<long>();

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int raw = labels[y, x];
                if (raw == 0) continue;

                int root = FindRoot(raw);
                if (!rootToCompact.TryGetValue(root, out int compactId))
                {
                    compactId = rootToCompact.Count + 1;
                    rootToCompact[root] = compactId;
                    pixelCounts.Add(0);
                    minXs.Add(x);
                    maxXs.Add(x);
                    minYs.Add(y);
                    maxYs.Add(y);
                    sumXs.Add(0);
                    sumYs.Add(0);
                }

                labels[y, x] = compactId;
                int idx = compactId - 1;
                pixelCounts[idx]++;
                if (x < minXs[idx]) minXs[idx] = x;
                if (x > maxXs[idx]) maxXs[idx] = x;
                if (y < minYs[idx]) minYs[idx] = y;
                if (y > maxYs[idx]) maxYs[idx] = y;
                sumXs[idx] += x;
                sumYs[idx] += y;
            }
        }

        // Her bileşene belirgin HSV rengi ata ve renklendirilmiş görüntüyü üret
        int count = rootToCompact.Count;
        var components = new List<ComponentInfo>(count);
        var colors = new Color[count + 1];
        colors[0] = Color.Black;

        for (int i = 0; i < count; i++)
        {
            int labelId = i + 1;
            // Altın açı (137.508°) dağılımı ile bitişik etiketler her zaman kontrast renkte olur
            double hue = (i * 137.508) % 360.0;
            double sat = 0.78 + (i % 3) * 0.08;
            double val = 0.88 + (i % 2) * 0.10;
            Color c = FilterHelper.HsvToColor(hue, Math.Min(1.0, sat), Math.Min(1.0, val));
            colors[labelId] = c;

            int px = pixelCounts[i];
            int minX = minXs[i], maxX = maxXs[i], minY = minYs[i], maxY = maxYs[i];
            components.Add(new ComponentInfo(
                LabelId: labelId,
                PixelCount: px,
                MinX: minX,
                MaxX: maxX,
                MinY: minY,
                MaxY: maxY,
                CenterX: sumXs[i] / (double)px,
                CenterY: sumYs[i] / (double)px,
                Width: maxX - minX + 1,
                Height: maxY - minY + 1,
                DisplayColor: c));
        }

        var colored = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = colors[labels[y, x]];
                colored.SetPixel(x, y, c.R, c.G, c.B);
            }
        }

        return new CclResult(colored, labels, components);
    }

    public static CclResult ConnectedComponentsLabeling(Bitmap binarySrc, bool use8Connectivity = true)
    {
        return ConnectedComponentsLabeling(FastBitmap.FromBitmap(binarySrc), use8Connectivity);
    }

    /// <summary>
    /// Gri ton eşikleme ile saf Siyah (0) / Beyaz (255) ikili görüntü oluşturur.
    /// invert == true iken koyu nesneler (gri <= threshold) beyaz ön plan olur.
    /// </summary>
    public static FastBitmap Binarize(FastBitmap src, int threshold, bool invert = false)
    {
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                int gray = (int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114);
                bool isFg = invert ? (gray <= threshold) : (gray >= threshold);
                byte v = isFg ? (byte)255 : (byte)0;
                dst.SetPixel(x, y, v, v, v);
            }
        }

        return dst;
    }

    /// <summary>
    /// Saf C# Otsu otomatik eşik değeri hesaplama (0..255).
    /// </summary>
    public static int ComputeOtsuThreshold(FastBitmap src)
    {
        int[] hist = new int[256];
        int w = src.Width;
        int h = src.Height;
        int total = w * h;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                int gray = ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));
                hist[gray]++;
            }
        }

        double sumAll = 0;
        for (int i = 0; i < 256; i++) sumAll += i * (double)hist[i];

        double sumB = 0;
        int wB = 0;
        double maxVariance = -1;
        int bestThreshold = 128;

        for (int t = 0; t < 256; t++)
        {
            wB += hist[t];
            if (wB == 0) continue;
            int wF = total - wB;
            if (wF == 0) break;

            sumB += t * (double)hist[t];
            double mB = sumB / wB;
            double mF = (sumAll - sumB) / wF;
            double diff = mB - mF;
            double variance = (double)wB * wF * diff * diff;
            if (variance > maxVariance)
            {
                maxVariance = variance;
                bestThreshold = t;
            }
        }

        return bestThreshold;
    }

    /// <summary>
    /// İkili veya RGB aralıklı morfoloji (Aşındırma, Genişletme, Açma, Kapama) uygular.
    /// Her adımda eski tampon okunup yeni tampona yazılır (W8 Slayt 24 kuralı).
    /// </summary>
    public static FastBitmap ApplyMorphology(
        FastBitmap src,
        MorphOperation op,
        StructuringElement shape,
        int threshold = 128,
        int iterations = 1,
        bool isColorRangeMode = false,
        RgbRange? colorRange = null)
    {
        iterations = Math.Max(1, iterations);
        FastBitmap current = isColorRangeMode ? src.Clone() : Binarize(src, threshold);
        RgbRange range = colorRange ?? new RgbRange(50, 120, 0, 200, 150, 180);

        switch (op)
        {
            case MorphOperation.Erosion:
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: false, shape, range)
                        : ApplyBinaryStep(current, isDilation: false, shape);
                break;

            case MorphOperation.Dilation:
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: true, shape, range)
                        : ApplyBinaryStep(current, isDilation: true, shape);
                break;

            case MorphOperation.Opening:
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: false, shape, range)
                        : ApplyBinaryStep(current, isDilation: false, shape);
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: true, shape, range)
                        : ApplyBinaryStep(current, isDilation: true, shape);
                break;

            case MorphOperation.Closing:
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: true, shape, range)
                        : ApplyBinaryStep(current, isDilation: true, shape);
                for (int i = 0; i < iterations; i++)
                    current = isColorRangeMode
                        ? ApplyColorRangeStep(current, isDilation: false, shape, range)
                        : ApplyBinaryStep(current, isDilation: false, shape);
                break;
        }

        return current;
    }

    private static FastBitmap ApplyBinaryStep(FastBitmap binarySrc, bool isDilation, StructuringElement shape)
    {
        (int Dx, int Dy)[] offsets = shape == StructuringElement.Cross5 ? Cross5Offsets : Square3x3Offsets;
        int w = binarySrc.Width;
        int h = binarySrc.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool hit = false;
                bool fit = true;

                for (int k = 0; k < offsets.Length; k++)
                {
                    int nx = Math.Clamp(x + offsets[k].Dx, 0, w - 1);
                    int ny = Math.Clamp(y + offsets[k].Dy, 0, h - 1);
                    binarySrc.GetPixel(nx, ny, out byte r, out _, out _);
                    bool isWhite = r >= 128;
                    if (isWhite) hit = true;
                    else fit = false;
                }

                byte outVal = (isDilation ? hit : fit) ? (byte)255 : (byte)0;
                dst.SetPixel(x, y, outVal, outVal, outVal);
            }
        }

        return dst;
    }

    /// <summary>
    /// W8 Ödev 3b (Slayt 38): Belirtilen Min/Max R, G, B aralığındaki pikselleri hedef sınıf kabul ederek
    /// renkli görüntü üzerinde seçilen şablonla genişletme veya daraltma uygular.
    /// </summary>
    private static FastBitmap ApplyColorRangeStep(
        FastBitmap src,
        bool isDilation,
        StructuringElement shape,
        RgbRange range)
    {
        (int Dx, int Dy)[] offsets = shape == StructuringElement.Cross5 ? Cross5Offsets : Square3x3Offsets;
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte cr, out byte cg, out byte cb);
                bool centerInRange = range.Contains(cr, cg, cb);

                if (isDilation)
                {
                    if (centerInRange)
                    {
                        dst.SetPixel(x, y, cr, cg, cb);
                        continue;
                    }

                    int sumR = 0, sumG = 0, sumB = 0, matchCount = 0;
                    for (int k = 0; k < offsets.Length; k++)
                    {
                        int nx = Math.Clamp(x + offsets[k].Dx, 0, w - 1);
                        int ny = Math.Clamp(y + offsets[k].Dy, 0, h - 1);
                        src.GetPixel(nx, ny, out byte nr, out byte ng, out byte nb);
                        if (range.Contains(nr, ng, nb))
                        {
                            sumR += nr; sumG += ng; sumB += nb;
                            matchCount++;
                        }
                    }

                    if (matchCount > 0)
                        dst.SetPixel(x, y, (byte)(sumR / matchCount), (byte)(sumG / matchCount), (byte)(sumB / matchCount));
                    else
                        dst.SetPixel(x, y, cr, cg, cb);
                }
                else
                {
                    if (!centerInRange)
                    {
                        dst.SetPixel(x, y, cr, cg, cb);
                        continue;
                    }

                    int sumR = 0, sumG = 0, sumB = 0, outCount = 0;
                    for (int k = 0; k < offsets.Length; k++)
                    {
                        int nx = Math.Clamp(x + offsets[k].Dx, 0, w - 1);
                        int ny = Math.Clamp(y + offsets[k].Dy, 0, h - 1);
                        src.GetPixel(nx, ny, out byte nr, out byte ng, out byte nb);
                        if (!range.Contains(nr, ng, nb))
                        {
                            sumR += nr; sumG += ng; sumB += nb;
                            outCount++;
                        }
                    }

                    if (outCount > 0)
                        dst.SetPixel(x, y, (byte)(sumR / outCount), (byte)(sumG / outCount), (byte)(sumB / outCount));
                    else
                        dst.SetPixel(x, y, cr, cg, cb);
                }
            }
        }

        return dst;
    }

    /// <summary>
    /// Saf C# Bilinear yeniden boyutlandırma (farklı boyuttaki 2 resmi eşitleme ve otomatik zoom için).
    /// </summary>
    public static FastBitmap ResizeBilinear(FastBitmap src, int targetWidth, int targetHeight)
    {
        targetWidth = Math.Max(1, targetWidth);
        targetHeight = Math.Max(1, targetHeight);
        if (src.Width == targetWidth && src.Height == targetHeight) return src.Clone();

        var dst = new FastBitmap(targetWidth, targetHeight);
        double scaleX = src.Width / (double)targetWidth;
        double scaleY = src.Height / (double)targetHeight;

        for (int y = 0; y < targetHeight; y++)
        {
            double sy = (y + 0.5) * scaleY - 0.5;
            for (int x = 0; x < targetWidth; x++)
            {
                double sx = (x + 0.5) * scaleX - 0.5;
                GeometryHelper.SampleBilinear(src, sx, sy, out byte r, out byte g, out byte b);
                dst.SetPixel(x, y, r, g, b);
            }
        }

        return dst;
    }
}
