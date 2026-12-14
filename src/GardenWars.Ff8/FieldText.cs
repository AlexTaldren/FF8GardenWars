namespace GardenWars.Ff8;

/// <summary>Finds and reads a field map's dialogue from the game's field archive.</summary>
public static class FieldText
{
    public sealed record FieldMsd(string Map, string ModRelativePath, MsdFile Msd);

    /// <param name="langDir">e.g. "...\FINAL FANTASY VIII\Data\lang-en"</param>
    /// <param name="map">e.g. "bghoke_1"</param>
    public static FieldMsd Load(string langDir, string map)
    {
        var field = Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field"));
        var fsEntry = field.Find($"\\{map}.fs")
            ?? throw new FileNotFoundException($"Field map '{map}' not found in field.fl.");

        string innerBase = fsEntry.Path[..^3]; // strip ".fs"
        var inner = field.OpenNested(innerBase);
        var msdEntry = inner.Find($"\\{map}.msd")
            ?? throw new FileNotFoundException($"Map '{map}' has no .msd (no dialogue).");

        // Game path: C:\ff8\Data\eng\FIELD\mapdata\bg\bghoke_1\bghoke_1.msd
        // Mod path (as used by existing Junction VIII mods): field\mapdata\bg\bghoke_1\bghoke_1.msd
        int idx = msdEntry.Path.IndexOf("\\FIELD\\", StringComparison.OrdinalIgnoreCase);
        string rel = "field" + msdEntry.Path[(idx + "\\FIELD".Length)..];

        return new FieldMsd(map, rel, MsdFile.Parse(inner.Read(msdEntry)));
    }
}
