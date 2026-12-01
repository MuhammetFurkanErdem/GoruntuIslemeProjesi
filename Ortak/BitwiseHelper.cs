namespace GoruntuIslemeProjesi.Ortak;

public enum BitwiseOp
{
    And,
    Nand,
    Or,
    Nor,
    Xor
}

/// <summary>
/// Hafta 10 için harici kütüphanesiz saf C# bitsel mantıksal operatörler (AND, NAND, OR, NOR, XOR),
/// bit dilimleme (Bit 0 = MSB/128 .. Bit 7 = LSB/1), bit maskeleme ve bit kaydırma (Shift / Rotate) yardımcıları.
/// </summary>
public static class BitwiseHelper
{
    public static byte ApplyByteOp(byte a, byte b, BitwiseOp op)
    {
        return op switch
        {
            BitwiseOp.And => (byte)(a & b),
            BitwiseOp.Nand => (byte)(~(a & b) & 0xFF),
            BitwiseOp.Or => (byte)(a | b),
            BitwiseOp.Nor => (byte)(~(a | b) & 0xFF),
            BitwiseOp.Xor => (byte)(a ^ b),
            _ => a
        };
    }

    public static FastBitmap PadToSize(FastBitmap src, int targetW, int targetH, bool alignBottomRight = false)
    {
        if (src.Width == targetW && src.Height == targetH) return src.Clone();

        var dst = new FastBitmap(targetW, targetH); // varsayılan siyah (0,0,0)
        int offsetX = alignBottomRight ? Math.Max(0, targetW - src.Width) : 0;
        int offsetY = alignBottomRight ? Math.Max(0, targetH - src.Height) : 0;

        int copyW = Math.Min(src.Width, targetW - offsetX);
        int copyH = Math.Min(src.Height, targetH - offsetY);

        for (int y = 0; y < copyH; y++)
        {
            for (int x = 0; x < copyW; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                dst.SetPixel(x + offsetX, y + offsetY, r, g, b);
            }
        }

        return dst;
    }

    public static FastBitmap ApplyBitwise(FastBitmap a, FastBitmap b, BitwiseOp op, bool alignBottomRight = false)
    {
        int w = Math.Max(a.Width, b.Width);
        int h = Math.Max(a.Height, b.Height);
        FastBitmap pa = (a.Width == w && a.Height == h) ? a : PadToSize(a, w, h, false);
        FastBitmap pb = (b.Width == w && b.Height == h) ? b : PadToSize(b, w, h, alignBottomRight);

        var dst = new FastBitmap(w, h);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                pa.GetPixel(x, y, out byte r1, out byte g1, out byte b1);
                pb.GetPixel(x, y, out byte r2, out byte g2, out byte b2);
                dst.SetPixel(
                    x, y,
                    ApplyByteOp(r1, r2, op),
                    ApplyByteOp(g1, g2, op),
                    ApplyByteOp(b1, b2, op));
            }
        }
        return dst;
    }

    public static FastBitmap ApplyBitwiseConstant(
        FastBitmap src,
        byte constant,
        BitwiseOp op,
        int scale = 1,
        bool grayscale = false)
    {
        int w = src.Width;
        int h = src.Height;
        scale = Math.Max(1, scale);
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                if (grayscale)
                {
                    byte gray = (byte)ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));
                    byte res = (byte)ImageHelper.Clamp(ApplyByteOp(gray, constant, op) * scale);
                    dst.SetPixel(x, y, res, res, res);
                }
                else
                {
                    byte rr = (byte)ImageHelper.Clamp(ApplyByteOp(r, constant, op) * scale);
                    byte gg = (byte)ImageHelper.Clamp(ApplyByteOp(g, constant, op) * scale);
                    byte bb = (byte)ImageHelper.Clamp(ApplyByteOp(b, constant, op) * scale);
                    dst.SetPixel(x, y, rr, gg, bb);
                }
            }
        }

        return dst;
    }

    /// <summary>
    /// W10 Slayt 34–35 bit dilimleme:
    /// bitIndex = 0 -> MSB (128, 10000000) ... bitIndex = 7 -> LSB (1, 00000001).
    /// </summary>
    public static FastBitmap ExtractBitPlane(
        FastBitmap src,
        int bitIndexMsbFirst,
        int scale = 1,
        bool grayscale = false,
        bool normalizeFullWhite = false)
    {
        bitIndexMsbFirst = Math.Clamp(bitIndexMsbFirst, 0, 7);
        byte mask = (byte)(1 << (7 - bitIndexMsbFirst));
        scale = Math.Max(1, scale);

        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                if (grayscale)
                {
                    byte gray = (byte)ImageHelper.Clamp((int)Math.Round(r * 0.299 + g * 0.587 + b * 0.114));
                    int masked = gray & mask;
                    byte v = normalizeFullWhite
                        ? (masked != 0 ? (byte)255 : (byte)0)
                        : (byte)ImageHelper.Clamp(masked * scale);
                    dst.SetPixel(x, y, v, v, v);
                }
                else
                {
                    byte rr = normalizeFullWhite
                        ? ((r & mask) != 0 ? (byte)255 : (byte)0)
                        : (byte)ImageHelper.Clamp((r & mask) * scale);
                    byte gg = normalizeFullWhite
                        ? ((g & mask) != 0 ? (byte)255 : (byte)0)
                        : (byte)ImageHelper.Clamp((g & mask) * scale);
                    byte bb = normalizeFullWhite
                        ? ((b & mask) != 0 ? (byte)255 : (byte)0)
                        : (byte)ImageHelper.Clamp((b & mask) * scale);
                    dst.SetPixel(x, y, rr, gg, bb);
                }
            }
        }

        return dst;
    }

    public static FastBitmap ExcludeBitPlane(FastBitmap src, int bitIndexMsbFirst, bool grayscale = false)
    {
        bitIndexMsbFirst = Math.Clamp(bitIndexMsbFirst, 0, 7);
        byte mask = (byte)(0xFF & ~(1 << (7 - bitIndexMsbFirst)));
        return ApplyBitMask(src, mask, 1, grayscale);
    }

    public static FastBitmap ApplyBitMask(FastBitmap src, byte mask, int scale = 1, bool grayscale = false)
    {
        return ApplyBitwiseConstant(src, mask, BitwiseOp.And, scale, grayscale);
    }

    public static byte ShiftByte(byte value, int shiftAmount, bool shiftLeft, bool circularRotate)
    {
        shiftAmount = Math.Clamp(shiftAmount, 0, 7);
        if (shiftAmount == 0) return value;

        if (circularRotate)
        {
            return shiftLeft
                ? (byte)(((value << shiftAmount) | (value >> (8 - shiftAmount))) & 0xFF)
                : (byte)(((value >> shiftAmount) | (value << (8 - shiftAmount))) & 0xFF);
        }

        return shiftLeft
            ? (byte)((value << shiftAmount) & 0xFF)
            : (byte)(value >> shiftAmount);
    }

    public static FastBitmap ApplyBitShift(FastBitmap src, int shiftAmount, bool shiftLeft, bool circularRotate)
    {
        int w = src.Width;
        int h = src.Height;
        var dst = new FastBitmap(w, h);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                src.GetPixel(x, y, out byte r, out byte g, out byte b);
                dst.SetPixel(
                    x, y,
                    ShiftByte(r, shiftAmount, shiftLeft, circularRotate),
                    ShiftByte(g, shiftAmount, shiftLeft, circularRotate),
                    ShiftByte(b, shiftAmount, shiftLeft, circularRotate));
            }
        }

        return dst;
    }

    public static string ToBinary8(byte value) => Convert.ToString(value, 2).PadLeft(8, '0');
}
