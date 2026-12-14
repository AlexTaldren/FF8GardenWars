namespace GardenWars.Ff8;

/// <summary>
/// A field dialogue file (.msd): a table of uint32 offsets followed by
/// 0x00-terminated FF8 strings. String index N is what the field script (.jsm) refers to.
/// </summary>
public sealed class MsdFile
{
    public List<byte[]> RawStrings { get; } = new();

    public int Count => RawStrings.Count;

    public static MsdFile Parse(byte[] data)
    {
        var msd = new MsdFile();
        if (data.Length < 4) return msd;

        int count = (int)(BitConverter.ToUInt32(data, 0) / 4);
        var offsets = new int[count];
        for (int i = 0; i < count; i++) offsets[i] = (int)BitConverter.ToUInt32(data, i * 4);

        for (int i = 0; i < count; i++)
        {
            int start = offsets[i];
            int end = start;
            while (end < data.Length && data[end] != 0x00) end++;
            msd.RawStrings.Add(data.AsSpan(start, Math.Min(end + 1, data.Length) - start).ToArray());
        }
        return msd;
    }

    public string GetText(int index) => Ff8Text.Decode(RawStrings[index]);

    public void SetText(int index, string text) => RawStrings[index] = Ff8Text.Encode(text);

    public byte[] ToBytes()
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        int offset = RawStrings.Count * 4;
        foreach (var s in RawStrings) { bw.Write((uint)offset); offset += s.Length; }
        foreach (var s in RawStrings) bw.Write(s);
        return ms.ToArray();
    }
}
