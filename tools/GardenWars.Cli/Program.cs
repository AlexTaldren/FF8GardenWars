using System.Text.Json;
using System.Xml.Linq;
using GardenWars.Ff8;

// Garden Wars build tool.
//   dump-field <map>            print a field map's dialogue strings with their index
//   dump-msd <file.msd>         print the strings of a loose .msd file (e.g. a built one)
//   build-mod [--deploy]        build the Junction VIII mod folder from mod/ sources
// Options: --game <FF8 install dir>  --library <Junction VIII library dir>
// The original game files are only ever read, never written.

var argList = args.ToList();
string? Opt(string name)
{
    int i = argList.IndexOf(name);
    if (i < 0 || i + 1 >= argList.Count) return null;
    string v = argList[i + 1];
    argList.RemoveRange(i, 2);
    return v;
}
bool Flag(string name) => argList.Remove(name);

string gameDir = Opt("--game")
    ?? Environment.GetEnvironmentVariable("FF8_GAME_DIR")
    ?? @"C:\Program Files (x86)\Steam\steamapps\common\FINAL FANTASY VIII";
string? libraryOpt = Opt("--library");
bool deploy = Flag("--deploy");
string langDir = Path.Combine(gameDir, "Data", "lang-en");

if (argList.Count == 0) { PrintUsage(); return 1; }

try
{
    switch (argList[0])
    {
        case "dump-field" when argList.Count >= 2:
            var f = FieldText.Load(langDir, argList[1]);
            Console.WriteLine($"# {f.Map}  ->  {f.ModRelativePath}  ({f.Msd.Count} strings)");
            for (int i = 0; i < f.Msd.Count; i++)
                Console.WriteLine($"[{i}] {f.Msd.GetText(i).Replace("\n", "\n    ")}");
            return 0;

        case "dump-msd" when argList.Count >= 2:
            var m = MsdFile.Parse(File.ReadAllBytes(argList[1]));
            for (int i = 0; i < m.Count; i++)
                Console.WriteLine($"[{i}] {m.GetText(i).Replace("\n", "\n    ")}");
            return 0;

        case "build-mod":
            return BuildMod(langDir, libraryOpt, deploy);

        default:
            PrintUsage();
            return 1;
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 2;
}

static int BuildMod(string langDir, string? libraryOpt, bool deploy)
{
    string repo = FindRepoRoot();
    string modSrc = Path.Combine(repo, "mod", "GardenWars");
    string outDir = Path.Combine(repo, "build", "GardenWars");

    if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
    Directory.CreateDirectory(outDir);

    // 1. Static package files (mod.xml, previews, hand-made assets).
    foreach (var file in Directory.EnumerateFiles(modSrc, "*", SearchOption.AllDirectories))
    {
        string rel = Path.GetRelativePath(modSrc, file);
        string dest = Path.Combine(outDir, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(file, dest);
    }

    // 2. Text patches: vanilla .msd from the player's own install + our replacements.
    string patchDir = Path.Combine(repo, "mod", "text");
    var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
    foreach (var patchFile in Directory.EnumerateFiles(patchDir, "*.json"))
    {
        var patch = JsonSerializer.Deserialize<FieldTextPatch>(File.ReadAllText(patchFile), jsonOpts)
            ?? throw new InvalidDataException($"Empty patch: {patchFile}");
        var field = FieldText.Load(langDir, patch.Map);
        foreach (var (key, text) in patch.Strings)
        {
            int index = int.Parse(key);
            if (index < 0 || index >= field.Msd.Count)
                throw new InvalidDataException($"{patch.Map}: string {index} out of range (0..{field.Msd.Count - 1}).");
            field.Msd.SetText(index, text);
        }
        string dest = Path.Combine(outDir, field.ModRelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.WriteAllBytes(dest, field.Msd.ToBytes());
        Console.WriteLine($"patched {patch.Map}: {patch.Strings.Count} string(s) -> {field.ModRelativePath}");
    }

    Console.WriteLine($"built  {outDir}");

    if (deploy)
    {
        string library = libraryOpt ?? FindJunctionLibrary()
            ?? throw new InvalidOperationException("Could not find the Junction VIII library folder; pass --library.");
        string target = Path.Combine(library, "GardenWars");
        if (Directory.Exists(target)) Directory.Delete(target, recursive: true);
        CopyDir(outDir, target);
        Console.WriteLine($"deployed to {target}");
    }
    return 0;
}

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GardenWars.sln"))) dir = dir.Parent;
    return dir?.FullName ?? Directory.GetCurrentDirectory();
}

static string? FindJunctionLibrary()
{
    string settings = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs", "Junction VIII", "J8Workshop", "settings.xml");
    if (!File.Exists(settings)) return null;
    return XDocument.Load(settings).Root?.Element("LibraryLocation")?.Value;
}

static void CopyDir(string from, string to)
{
    foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
    {
        string dest = Path.Combine(to, Path.GetRelativePath(from, file));
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(file, dest, overwrite: true);
    }
}

static void PrintUsage() => Console.WriteLine("""
    usage: gw dump-field <map> [--game <dir>]
           gw dump-msd <file.msd>
           gw build-mod [--deploy] [--game <dir>] [--library <dir>]
    """);

sealed record FieldTextPatch(string Map, Dictionary<string, string> Strings);
