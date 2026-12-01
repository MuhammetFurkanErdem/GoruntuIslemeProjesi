using System.Drawing.Drawing2D;

namespace GoruntuIslemeProjesi.Ortak;

public enum HistogramChannel
{
    Gray,
    Red,
    Green,
    Blue
}

public sealed record HistogramMarker(int Tone, Color LineColor, string? Label = null, bool Dashed = false);

/// <summary>
/// Saf C# piksel döngüsüyle histogram hesaplama, 50'lik kırmızı kılavuzlu çizim ve X-ekseni dönüşüm yardımcıları.
/// </summary>
public static class HistogramHelper
{
    public const int PlotLeftMargin = 10;
    public const int PlotRightMargin = 10;
    public const int PlotTopMargin = 12;
    public const int PlotBottomMargin = 22;

    /// <summary>
    /// Verilen görüntü için gri veya tek kanal (R, G, B) int[256] histogram dizisini manuel döngüyle hesaplar.
    /// İsteğe bağlı maske verilirse yalnızca mask[y, x] == true olan pikseller sayılır.
    /// </summary>
    public static int[] ComputeHistogram(FastBitmap src, HistogramChannel channel, bool[,]? mask = null)
    {
        int[] hist = new int[256];
        int w = src.Width;
        int h = src.Height;
        int stride = src.Stride;
        byte[] data = src.Pixels;

        for (int y = 0; y < h; y++)
        {
            int row = y * stride;
            for (int x = 0; x < w; x++)
            {
                if (mask is not null && !mask[y, x]) continue;

                int idx = row + (x * 4);
                byte b = data[idx];
                byte g = data[idx + 1];
                byte r = data[idx + 2];

                int val = channel switch
                {
                    HistogramChannel.Red => r,
                    HistogramChannel.Green => g,
                    HistogramChannel.Blue => b,
                    _ => ImageHelper.Clamp((int)Math.Round(0.299 * r + 0.587 * g + 0.114 * b))
                };

                hist[val]++;
            }
        }

        return hist;
    }

    public static int[] ComputeHistogram(Bitmap source, HistogramChannel channel, bool[,]? mask = null)
    {
        FastBitmap fb = FastBitmap.FromBitmap(source);
        return ComputeHistogram(fb, channel, mask);
    }

    public static (int Min, int Max, double Mean, int MaxCount, int PeakTone, long TotalPixels) ComputeStats(int[] hist)
    {
        int min = -1;
        int max = -1;
        long total = 0;
        long weightedSum = 0;
        int maxCount = 0;
        int peakTone = 0;

        for (int i = 0; i < 256; i++)
        {
            int c = hist[i];
            if (c > 0)
            {
                if (min < 0) min = i;
                max = i;
                total += c;
                weightedSum += (long)i * c;
                if (c > maxCount)
                {
                    maxCount = c;
                    peakTone = i;
                }
            }
        }

        if (total == 0)
        {
            return (0, 0, 0.0, 0, 0, 0);
        }

        return (min, max, weightedSum / (double)total, maxCount, peakTone, total);
    }

    /// <summary>
    /// Siyah zemin üzerine çubuk grafik, her 50 birimde (0..250) dikey kırmızı kılavuz çizgisi ve isteğe bağlı işaretçi çizer.
    /// </summary>
    public static Bitmap DrawHistogram(
        int[] hist,
        int width,
        int height,
        HistogramChannel channel,
        IReadOnlyList<HistogramMarker>? markers = null,
        (int Low, int High)? highlightRange = null)
    {
        width = Math.Max(280, width);
        height = Math.Max(130, height);

        var bmp = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int plotW = Math.Max(1, width - PlotLeftMargin - PlotRightMargin);
        int plotH = Math.Max(1, height - PlotTopMargin - PlotBottomMargin);
        int baselineY = PlotTopMargin + plotH;

        int maxVal = 0;
        for (int i = 0; i < 256; i++)
        {
            if (hist[i] > maxVal) maxVal = hist[i];
        }

        // Seçili aralık vurgusu (varsa)
        if (highlightRange.HasValue)
        {
            int low = Math.Clamp(highlightRange.Value.Low, 0, 255);
            int high = Math.Clamp(highlightRange.Value.High, 0, 255);
            if (low > high) (low, high) = (high, low);

            float x1 = ToneToPlotX(low, width);
            float x2 = ToneToPlotX(high, width);
            using var rangeBrush = new SolidBrush(Color.FromArgb(45, 56, 189, 248));
            g.FillRectangle(rangeBrush, x1, PlotTopMargin, Math.Max(1f, x2 - x1), plotH);
        }

        // Her 50 birimde (0, 50, 100, 150, 200, 250) dikey kırmızı kılavuz çizgileri
        using (var guidePen = new Pen(Color.FromArgb(185, 220, 38, 38), 1F))
        using (var tickFont = new Font("Consolas", 7.5F))
        using (var tickBrush = new SolidBrush(Color.FromArgb(220, 226, 232)))
        {
            for (int t = 0; t <= 250; t += 50)
            {
                float gx = ToneToPlotX(t, width);
                g.DrawLine(guidePen, gx, PlotTopMargin, gx, baselineY);
                string label = t.ToString();
                SizeF sz = g.MeasureString(label, tickFont);
                float lx = Math.Clamp(gx - sz.Width / 2f, 1, width - sz.Width - 1);
                g.DrawString(label, tickFont, tickBrush, lx, baselineY + 3);
            }
        }

        // Çubuk rengi
        Color barColor = channel switch
        {
            HistogramChannel.Red => Color.FromArgb(239, 68, 68),
            HistogramChannel.Green => Color.FromArgb(34, 197, 94),
            HistogramChannel.Blue => Color.FromArgb(59, 130, 246),
            _ => Color.FromArgb(250, 204, 21) // Gri için sarı
        };

        if (maxVal > 0)
        {
            using var barPen = new Pen(barColor, Math.Max(1F, plotW / 256f));
            for (int i = 0; i < 256; i++)
            {
                if (hist[i] <= 0) continue;
                float x = ToneToPlotX(i, width);
                float barH = (hist[i] / (float)maxVal) * plotH;
                g.DrawLine(barPen, x, baselineY, x, baselineY - barH);
            }
        }

        // Alt eksen çizgisi
        using (var axisPen = new Pen(Color.FromArgb(100, 116, 139), 1F))
        {
            g.DrawLine(axisPen, PlotLeftMargin, baselineY, width - PlotRightMargin, baselineY);
        }

        // İşaretçiler (X1, X2, M vb.)
        if (markers is not null)
        {
            using var lblFont = new Font("Consolas", 8F, FontStyle.Bold);
            foreach (HistogramMarker m in markers)
            {
                int tone = Math.Clamp(m.Tone, 0, 255);
                float mx = ToneToPlotX(tone, width);

                using var pen = new Pen(m.LineColor, 2F);
                if (m.Dashed) pen.DashStyle = DashStyle.Dash;
                g.DrawLine(pen, mx, PlotTopMargin, mx, baselineY);

                using var dotBrush = new SolidBrush(m.LineColor);
                g.FillEllipse(dotBrush, mx - 4, PlotTopMargin - 2, 8, 8);

                if (!string.IsNullOrEmpty(m.Label))
                {
                    SizeF sz = g.MeasureString(m.Label, lblFont);
                    float lx = Math.Clamp(mx + 4, PlotLeftMargin, width - PlotRightMargin - sz.Width);
                    using var tagBg = new SolidBrush(Color.FromArgb(190, 15, 23, 42));
                    g.FillRectangle(tagBg, lx - 2, PlotTopMargin + 6, sz.Width + 4, sz.Height);
                    g.DrawString(m.Label, lblFont, dotBrush, lx, PlotTopMargin + 6);
                }
            }
        }

        return bmp;
    }

    /// <summary>
    /// R, G ve B histogramlarını aynı siyah tuvalde yarı saydam katmanlarla birleşik çizer.
    /// </summary>
    public static Bitmap DrawCombinedRgbHistogram(int[] rHist, int[] gHist, int[] bHist, int width, int height)
    {
        width = Math.Max(280, width);
        height = Math.Max(140, height);

        var bmp = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int plotW = Math.Max(1, width - PlotLeftMargin - PlotRightMargin);
        int plotH = Math.Max(1, height - PlotTopMargin - PlotBottomMargin);
        int baselineY = PlotTopMargin + plotH;

        int maxVal = 0;
        for (int i = 0; i < 256; i++)
        {
            if (rHist[i] > maxVal) maxVal = rHist[i];
            if (gHist[i] > maxVal) maxVal = gHist[i];
            if (bHist[i] > maxVal) maxVal = bHist[i];
        }

        using (var guidePen = new Pen(Color.FromArgb(160, 220, 38, 38), 1F))
        using (var tickFont = new Font("Consolas", 7.5F))
        using (var tickBrush = new SolidBrush(Color.FromArgb(220, 226, 232)))
        {
            for (int t = 0; t <= 250; t += 50)
            {
                float gx = ToneToPlotX(t, width);
                g.DrawLine(guidePen, gx, PlotTopMargin, gx, baselineY);
                string label = t.ToString();
                SizeF sz = g.MeasureString(label, tickFont);
                float lx = Math.Clamp(gx - sz.Width / 2f, 1, width - sz.Width - 1);
                g.DrawString(label, tickFont, tickBrush, lx, baselineY + 3);
            }
        }

        if (maxVal > 0)
        {
            DrawCurve(g, rHist, maxVal, width, baselineY, plotH, Color.FromArgb(239, 68, 68), Color.FromArgb(65, 239, 68, 68));
            DrawCurve(g, gHist, maxVal, width, baselineY, plotH, Color.FromArgb(34, 197, 94), Color.FromArgb(65, 34, 197, 94));
            DrawCurve(g, bHist, maxVal, width, baselineY, plotH, Color.FromArgb(59, 130, 246), Color.FromArgb(65, 59, 130, 246));
        }

        using (var axisPen = new Pen(Color.FromArgb(100, 116, 139), 1F))
        {
            g.DrawLine(axisPen, PlotLeftMargin, baselineY, width - PlotRightMargin, baselineY);
        }

        return bmp;
    }

    private static void DrawCurve(Graphics g, int[] hist, int maxVal, int width, int baselineY, int plotH, Color lineColor, Color fillColor)
    {
        var pts = new PointF[258];
        pts[0] = new PointF(ToneToPlotX(0, width), baselineY);
        for (int i = 0; i < 256; i++)
        {
            float x = ToneToPlotX(i, width);
            float y = baselineY - (hist[i] / (float)maxVal) * plotH;
            pts[i + 1] = new PointF(x, y);
        }
        pts[257] = new PointF(ToneToPlotX(255, width), baselineY);

        using var fill = new SolidBrush(fillColor);
        g.FillPolygon(fill, pts);

        using var pen = new Pen(lineColor, 1.4F);
        var linePts = new PointF[256];
        Array.Copy(pts, 1, linePts, 0, 256);
        g.DrawLines(pen, linePts);
    }

    /// <summary>
    /// 0..255 ton değerini histogram Bitmap'i içindeki X piksel koordinatına dönüştürür.
    /// </summary>
    public static float ToneToPlotX(int tone, int bitmapWidth)
    {
        int plotW = Math.Max(1, bitmapWidth - PlotLeftMargin - PlotRightMargin);
        return PlotLeftMargin + (Math.Clamp(tone, 0, 255) / 255.0f) * plotW;
    }

    /// <summary>
    /// Histogram Bitmap'i içindeki X piksel koordinatını 0..255 ton değerine birebir dönüştürür.
    /// </summary>
    public static int PlotXToTone(float bitmapX, int bitmapWidth)
    {
        int plotW = Math.Max(1, bitmapWidth - PlotLeftMargin - PlotRightMargin);
        double norm = (bitmapX - PlotLeftMargin) / plotW;
        return Math.Clamp((int)Math.Round(norm * 255.0), 0, 255);
    }

    /// <summary>
    /// Histogramı gösteren PictureBox üzerinde tıklanan ekran X koordinatını 0..255 ton değerine çevirir.
    /// </summary>
    public static int PictureBoxXToTone(PictureBox pb, int mouseX)
    {
        if (pb.Image is null)
        {
            return Math.Clamp((int)Math.Round(mouseX * 255.0 / Math.Max(1, pb.ClientSize.Width - 1)), 0, 255);
        }

        Point? imgPt = ImageHelper.TranslateZoomMousePosition(pb, new Point(mouseX, pb.ClientSize.Height / 2), clampToBounds: true);
        if (imgPt is null) return 0;

        return PlotXToTone(imgPt.Value.X, pb.Image.Width);
    }
}
