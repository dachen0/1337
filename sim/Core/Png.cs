using System.IO.Compression;

namespace Sim;

/// <summary>Decoded image: 1 (grey), 3 (RGB) or 4 (RGBA) bytes per pixel, row-major.</summary>
public sealed class PngImage
{
    public int Width, Height, Channels;
    public byte[] Pixels = Array.Empty<byte>();
}

/// <summary>
/// Minimal PNG codec so the simulation can read map bitmaps without an engine.
/// Supports 8-bit, non-interlaced images: grey, grey+alpha, RGB, RGBA and paletted.
/// </summary>
public static class Png
{
    static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
    static readonly uint[] CrcTable = BuildCrcTable();

    public static PngImage Decode(byte[] data)
    {
        if (data.Length < 8 || !data.AsSpan(0, 8).SequenceEqual(Signature))
            throw new InvalidDataException("Not a PNG file");
        int pos = 8, width = 0, height = 0, bitDepth = 0, colorType = 0, interlace = 0;
        byte[]? palette = null;
        using var idat = new MemoryStream();
        while (pos + 8 <= data.Length)
        {
            int len = ReadInt(data, pos);
            string type = System.Text.Encoding.ASCII.GetString(data, pos + 4, 4);
            int body = pos + 8;
            switch (type)
            {
                case "IHDR":
                    width = ReadInt(data, body);
                    height = ReadInt(data, body + 4);
                    bitDepth = data[body + 8];
                    colorType = data[body + 9];
                    interlace = data[body + 12];
                    break;
                case "PLTE":
                    palette = data.AsSpan(body, len).ToArray();
                    break;
                case "IDAT":
                    idat.Write(data, body, len);
                    break;
            }
            pos = body + len + 4; // skip CRC
            if (type == "IEND") break;
        }
        if (bitDepth != 8) throw new InvalidDataException($"Only 8-bit PNGs are supported (got {bitDepth}-bit)");
        if (interlace != 0) throw new InvalidDataException("Interlaced PNGs are not supported; re-save without interlacing");
        int bpp = colorType switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => throw new InvalidDataException($"Unsupported PNG colour type {colorType}") };

        int stride = width * bpp;
        var raw = new byte[(long)height * stride];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        {
            var prev = new byte[stride];
            var cur = new byte[stride];
            for (int y = 0; y < height; y++)
            {
                int filter = z.ReadByte();
                if (filter < 0) throw new InvalidDataException("Truncated PNG data");
                z.ReadExactly(cur, 0, stride);
                Unfilter(filter, cur, prev, bpp);
                Buffer.BlockCopy(cur, 0, raw, y * stride, stride);
                (prev, cur) = (cur, prev);
            }
        }

        var img = new PngImage { Width = width, Height = height };
        switch (colorType)
        {
            case 0: img.Channels = 1; img.Pixels = raw; break;
            case 2: img.Channels = 3; img.Pixels = raw; break;
            case 6: img.Channels = 4; img.Pixels = raw; break;
            case 4:
                img.Channels = 1;
                img.Pixels = new byte[width * height];
                for (int i = 0; i < img.Pixels.Length; i++) img.Pixels[i] = raw[i * 2];
                break;
            case 3:
                if (palette == null) throw new InvalidDataException("Paletted PNG without PLTE chunk");
                img.Channels = 3;
                img.Pixels = new byte[width * height * 3];
                for (int i = 0; i < width * height; i++)
                {
                    int pi = raw[i] * 3;
                    img.Pixels[i * 3] = palette[pi];
                    img.Pixels[i * 3 + 1] = palette[pi + 1];
                    img.Pixels[i * 3 + 2] = palette[pi + 2];
                }
                break;
        }
        return img;
    }

    public static byte[] Encode(int width, int height, int channels, byte[] pixels, CompressionLevel level = CompressionLevel.Optimal)
    {
        byte colorType = channels switch { 1 => 0, 3 => 2, 4 => 6, _ => throw new ArgumentException("channels must be 1, 3 or 4") };
        int stride = width * channels;
        using var ms = new MemoryStream();
        ms.Write(Signature);
        var ihdr = new byte[13];
        WriteInt(ihdr, 0, width);
        WriteInt(ihdr, 4, height);
        ihdr[8] = 8; ihdr[9] = colorType;
        WriteChunk(ms, "IHDR", ihdr);

        using var comp = new MemoryStream();
        using (var z = new ZLibStream(comp, level, leaveOpen: true))
        {
            var prev = new byte[stride];
            var cur = new byte[stride];
            var best = new byte[stride];
            var trial = new byte[stride];
            for (int y = 0; y < height; y++)
            {
                Buffer.BlockCopy(pixels, y * stride, cur, 0, stride);
                // Pick the filter with the smallest sum of absolute values (standard heuristic).
                long bestScore = long.MaxValue; int bestFilter = 0;
                for (int f = 0; f <= 4; f++)
                {
                    Filter(f, cur, prev, trial, channels);
                    long score = 0;
                    for (int i = 0; i < stride; i++) score += (sbyte)trial[i] < 0 ? -(sbyte)trial[i] : trial[i];
                    if (score < bestScore) { bestScore = score; bestFilter = f; (best, trial) = (trial, best); }
                }
                z.WriteByte((byte)bestFilter);
                z.Write(best, 0, stride);
                (prev, cur) = (cur, prev);
            }
        }
        WriteChunk(ms, "IDAT", comp.ToArray());
        WriteChunk(ms, "IEND", Array.Empty<byte>());
        return ms.ToArray();
    }

    static void Unfilter(int filter, byte[] cur, byte[] prev, int bpp)
    {
        int n = cur.Length;
        switch (filter)
        {
            case 0: break;
            case 1: for (int i = bpp; i < n; i++) cur[i] += cur[i - bpp]; break;
            case 2: for (int i = 0; i < n; i++) cur[i] += prev[i]; break;
            case 3:
                for (int i = 0; i < n; i++)
                    cur[i] += (byte)(((i >= bpp ? cur[i - bpp] : 0) + prev[i]) >> 1);
                break;
            case 4:
                for (int i = 0; i < n; i++)
                    cur[i] += Paeth(i >= bpp ? cur[i - bpp] : (byte)0, prev[i], i >= bpp ? prev[i - bpp] : (byte)0);
                break;
            default: throw new InvalidDataException($"Bad PNG filter {filter}");
        }
    }

    static void Filter(int filter, byte[] cur, byte[] prev, byte[] outp, int bpp)
    {
        int n = cur.Length;
        for (int i = 0; i < n; i++)
        {
            byte a = i >= bpp ? cur[i - bpp] : (byte)0;
            byte b = prev[i];
            byte c = i >= bpp ? prev[i - bpp] : (byte)0;
            outp[i] = filter switch
            {
                0 => cur[i],
                1 => (byte)(cur[i] - a),
                2 => (byte)(cur[i] - b),
                3 => (byte)(cur[i] - ((a + b) >> 1)),
                _ => (byte)(cur[i] - Paeth(a, b, c)),
            };
        }
    }

    static byte Paeth(byte a, byte b, byte c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    static void WriteChunk(Stream s, string type, byte[] body)
    {
        var len = new byte[4];
        WriteInt(len, 0, body.Length);
        s.Write(len);
        var t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(t);
        s.Write(body);
        uint crc = 0xFFFFFFFF;
        crc = Crc(crc, t);
        crc = Crc(crc, body);
        var c = new byte[4];
        WriteInt(c, 0, (int)(crc ^ 0xFFFFFFFF));
        s.Write(c);
    }

    static uint Crc(uint crc, byte[] data)
    {
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }

    static int ReadInt(byte[] d, int p) => (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3];

    static void WriteInt(byte[] d, int p, int v)
    {
        d[p] = (byte)(v >> 24); d[p + 1] = (byte)(v >> 16); d[p + 2] = (byte)(v >> 8); d[p + 3] = (byte)v;
    }
}
