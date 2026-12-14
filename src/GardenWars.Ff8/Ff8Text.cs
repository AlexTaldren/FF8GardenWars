using System.Text;

namespace GardenWars.Ff8;

/// <summary>
/// FF8 (English) in-game text encoding. Bytes we do not map are written as {xx}
/// so decode → encode is always lossless. Control codes:
/// 0x00 end, 0x01 new page, 0x02 newline, 0x03-0x0F take one parameter byte
/// (e.g. 0x03 character name, 0x06 colour, 0x09 wait).
/// </summary>
public static class Ff8Text
{
    private static readonly Dictionary<byte, char> ByteToChar = new();
    private static readonly Dictionary<char, byte> CharToByte = new();

    static Ff8Text()
    {
        void Map(byte b, char c) { ByteToChar[b] = c; CharToByte.TryAdd(c, b); }

        Map(0x20, ' ');
        for (int i = 0; i < 10; i++) Map((byte)(0x21 + i), (char)('0' + i));
        const string punct = "%/:!?…+-=*&「」()·.,~”“’#$'_"; // 0x40 is a second apostrophe; plain ' is 0x43
        for (int i = 0; i < punct.Length; i++) Map((byte)(0x2B + i), punct[i]);
        for (int i = 0; i < 26; i++) Map((byte)(0x45 + i), (char)('A' + i));
        for (int i = 0; i < 26; i++) Map((byte)(0x5F + i), (char)('a' + i));
    }

    public static string Decode(ReadOnlySpan<byte> bytes)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < bytes.Length; i++)
        {
            byte b = bytes[i];
            if (b == 0x00) break;
            if (b == 0x02) { sb.Append('\n'); continue; }
            if (b >= 0x03 && b <= 0x0F && i + 1 < bytes.Length)
            {
                sb.Append($"{{{b:x2}{bytes[++i]:x2}}}");
                continue;
            }
            if (ByteToChar.TryGetValue(b, out char c)) sb.Append(c);
            else sb.Append($"{{{b:x2}}}");
        }
        return sb.ToString();
    }

    /// <summary>Encodes text to bytes, including the trailing 0x00 terminator.</summary>
    public static byte[] Encode(string text)
    {
        var bytes = new List<byte>(text.Length + 1);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\r') continue;
            if (c == '\n') { bytes.Add(0x02); continue; }
            if (c == '{')
            {
                int end = text.IndexOf('}', i);
                if (end < 0) throw new FormatException($"Unclosed '{{' at position {i}.");
                string hex = text.Substring(i + 1, end - i - 1);
                if (hex.Length == 0 || hex.Length % 2 != 0) throw new FormatException($"Bad escape '{{{hex}}}'.");
                for (int h = 0; h < hex.Length; h += 2) bytes.Add(Convert.ToByte(hex.Substring(h, 2), 16));
                i = end;
                continue;
            }
            if (!CharToByte.TryGetValue(c, out byte b))
                throw new FormatException($"Character '{c}' has no FF8 encoding. Use a {{xx}} escape.");
            bytes.Add(b);
        }
        bytes.Add(0x00);
        return bytes.ToArray();
    }
}
