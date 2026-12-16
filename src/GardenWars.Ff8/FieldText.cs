namespace GardenWars.Ff8;

/// <summary>One field map's files, read from the game's nested field archive.</summary>
public sealed class FieldMap
{
    private readonly Ff8Archive _inner;
    private readonly string _gamePathPrefix; // e.g. C:\ff8\Data\eng\FIELD\mapdata\bg\bghoke_1\bghoke_1

    public string Map { get; }

    private FieldMap(string map, Ff8Archive inner, string gamePathPrefix)
    {
        Map = map; _inner = inner; _gamePathPrefix = gamePathPrefix;
    }

    /// <param name="langDir">e.g. "...\FINAL FANTASY VIII\Data\lang-en"</param>
    public static FieldMap Open(string langDir, string map) =>
        Open(Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field")), map);

    public static FieldMap Open(Ff8Archive field, string map)
    {
        var fsEntry = field.Find($"\\{map}.fs")
            ?? throw new FileNotFoundException($"Field map '{map}' not found in field.fl.");
        string innerBase = fsEntry.Path[..^3];
        var inner = field.OpenNested(innerBase);
        string dir = innerBase[..innerBase.LastIndexOf('\\')];
        return new FieldMap(map, inner, $"{dir}\\{map}\\{map}");
    }

    public bool Has(string ext) => _inner.Find($"\\{Map}.{ext}") is not null;

    public byte[]? TryRead(string ext) => Has(ext) ? _inner.Read($"\\{Map}.{ext}") : null;

    public byte[] Read(string ext) => _inner.Read($"\\{Map}.{ext}");

    /// <summary>Overlay path used by Junction VIII mods, e.g. field\mapdata\bg\bghoke_1\bghoke_1.msd</summary>
    public string ModRelativePath(string ext)
    {
        int idx = _gamePathPrefix.IndexOf("\\FIELD\\", StringComparison.OrdinalIgnoreCase);
        return "field" + _gamePathPrefix[(idx + "\\FIELD".Length)..] + "." + ext;
    }

    public MsdFile ReadMsd() => MsdFile.Parse(Read("msd"));
    public JsmFile ReadJsm() => JsmFile.Parse(Read("jsm"));
    public string[] ScriptNames(JsmFile jsm) => JsmFile.ScriptNamesFromSym(TryRead("sym"), jsm.ScriptCount);
}

/// <summary>Kept for the text tools: a map's dialogue plus where it goes in the mod.</summary>
public static class FieldText
{
    public sealed record FieldMsd(string Map, string ModRelativePath, MsdFile Msd);

    public static FieldMsd Load(string langDir, string map)
    {
        var f = FieldMap.Open(langDir, map);
        if (!f.Has("msd")) throw new FileNotFoundException($"Map '{map}' has no .msd (no dialogue).");
        return new FieldMsd(map, f.ModRelativePath("msd"), f.ReadMsd());
    }
}
