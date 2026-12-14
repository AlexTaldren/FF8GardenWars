namespace GardenWars.Ff8;

/// <summary>
/// The LZSS variant used by FF8 PC archives (Okumura-style: 4096-byte ring buffer,
/// max match 18, flag bit 1 = literal byte).
/// </summary>
public static class Lzss
{
    private const int N = 4096;
    private const int F = 18;
    private const int Threshold = 2;

    public static byte[] Decompress(ReadOnlySpan<byte> input, int expectedSize)
    {
        var output = new byte[expectedSize];
        var ring = new byte[N];
        int r = N - F;
        int inPos = 0, outPos = 0;
        int flags = 0;

        while (outPos < expectedSize && inPos < input.Length)
        {
            flags >>= 1;
            if ((flags & 0x100) == 0)
            {
                flags = input[inPos++] | 0xFF00;
                if (inPos >= input.Length) break;
            }

            if ((flags & 1) != 0)
            {
                byte c = input[inPos++];
                output[outPos++] = c;
                ring[r] = c;
                r = (r + 1) & (N - 1);
            }
            else
            {
                if (inPos + 1 >= input.Length) break;
                int lo = input[inPos++];
                int hi = input[inPos++];
                int offset = lo | ((hi & 0xF0) << 4);
                int length = (hi & 0x0F) + Threshold + 1;
                for (int k = 0; k < length && outPos < expectedSize; k++)
                {
                    byte c = ring[(offset + k) & (N - 1)];
                    output[outPos++] = c;
                    ring[r] = c;
                    r = (r + 1) & (N - 1);
                }
            }
        }

        if (outPos != expectedSize)
            throw new InvalidDataException($"LZSS: expected {expectedSize} bytes, got {outPos}.");
        return output;
    }

    /// <summary>
    /// Compresses with literal-only blocks. Valid LZSS that any decoder accepts;
    /// slightly larger than the input, which is fine for the small files we write.
    /// </summary>
    public static byte[] CompressLiteral(ReadOnlySpan<byte> input)
    {
        using var ms = new MemoryStream(input.Length + input.Length / 8 + 1);
        for (int i = 0; i < input.Length; i += 8)
        {
            int count = Math.Min(8, input.Length - i);
            ms.WriteByte(0xFF);
            ms.Write(input.Slice(i, count));
        }
        return ms.ToArray();
    }
}
