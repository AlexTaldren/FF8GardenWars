using System.Text;

namespace GardenWars.Ff8;

/// <summary>
/// Read-only access to an FF8 PC archive triplet (.fs data, .fi index, .fl file list).
/// Field archives are nested: field.fs holds per-map .fs/.fi/.fl triplets.
/// We only ever read from the game install; we never write to it.
/// </summary>
public sealed class Ff8Archive
{
    private readonly byte[] _fs;
    private readonly IReadOnlyList<Entry> _entries;

    public sealed record Entry(string Path, uint Size, uint Offset, uint Compression);

    public IReadOnlyList<Entry> Entries => _entries;

    private Ff8Archive(byte[] fs, byte[] fi, string fl)
    {
        _fs = fs;
        var paths = fl.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        var list = new List<Entry>(paths.Length);
        for (int i = 0; i < paths.Length; i++)
        {
            int o = i * 12;
            if (o + 12 > fi.Length) break;
            list.Add(new Entry(
                paths[i].Trim(),
                BitConverter.ToUInt32(fi, o),
                BitConverter.ToUInt32(fi, o + 4),
                BitConverter.ToUInt32(fi, o + 8)));
        }
        _entries = list;
    }

    /// <summary>Opens e.g. "...\Data\lang-en\field" (no extension).</summary>
    public static Ff8Archive OpenFromDisk(string basePathWithoutExtension) =>
        new(File.ReadAllBytes(basePathWithoutExtension + ".fs"),
            File.ReadAllBytes(basePathWithoutExtension + ".fi"),
            File.ReadAllText(basePathWithoutExtension + ".fl", Encoding.ASCII));

    /// <summary>Opens a nested archive stored inside this one (by base path, no extension).</summary>
    public Ff8Archive OpenNested(string innerBasePath) =>
        new(Read(innerBasePath + ".fs"),
            Read(innerBasePath + ".fi"),
            Encoding.ASCII.GetString(Read(innerBasePath + ".fl")));

    public Entry? Find(string pathSuffix) =>
        _entries.FirstOrDefault(e => e.Path.EndsWith(pathSuffix, StringComparison.OrdinalIgnoreCase));

    public byte[] Read(string pathSuffix)
    {
        var e = Find(pathSuffix) ?? throw new FileNotFoundException($"'{pathSuffix}' not found in archive.");
        return Read(e);
    }

    public byte[] Read(Entry e)
    {
        switch (e.Compression)
        {
            case 0:
                return _fs.AsSpan((int)e.Offset, (int)e.Size).ToArray();
            case 1:
                int compressedSize = BitConverter.ToInt32(_fs, (int)e.Offset);
                return Lzss.Decompress(_fs.AsSpan((int)e.Offset + 4, compressedSize), (int)e.Size);
            default:
                throw new NotSupportedException($"Compression type {e.Compression} is not supported ({e.Path}).");
        }
    }
}
