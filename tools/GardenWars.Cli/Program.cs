using System.Text.Json;
using System.Xml.Linq;
using GardenWars.Ff8;

// Garden Wars build tool.
//   dump-field <map>            print a field map's dialogue strings with their index
//   dump-msd <file.msd>         print the strings of a loose .msd file (e.g. a built one)
//   dump-script <map>           print a field map's scripts as editable text
//   verify-scripts              check that every map's scripts round-trip exactly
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

        case "dump-script" when argList.Count >= 2:
            Console.Write(ScriptTools.Dump(FieldMap.Open(langDir, argList[1])));
            return 0;

        case "list-mapdata":
            {
                var fa = Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field"));
                var md = fa.OpenNested(@"C:\ff8\Data\eng\FIELD\mapdata");
                var names = System.Text.Encoding.ASCII.GetString(md.Read("maplist"))
                    .Split('\n').Select(s => s.Trim()).ToArray();
                for (int i = 0; i < names.Length; i++) if (names[i].Length > 0) Console.WriteLine($"{i}\t{names[i]}");
                return 0;
            }

        case "find-op" when argList.Count >= 2:
            {
                // Shows how the game itself calls an opcode: map, script, and the 6 instructions before it.
                int key = JsmOpcodes.KeyOf(argList[1]);
                int limit = argList.Count >= 3 ? int.Parse(argList[2]) : 8;
                var fa = Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field"));
                foreach (var en in fa.Entries.Where(x => x.Path.EndsWith(".fs", StringComparison.OrdinalIgnoreCase)))
                {
                    var mp = FieldMap.Open(fa, Path.GetFileNameWithoutExtension(en.Path));
                    var raw = mp.TryRead("jsm");
                    if (raw is null) continue;
                    var j = JsmFile.Parse(raw);
                    var ops = j.Ops;
                    for (int i = 0; i < ops.Count && limit > 0; i++)
                    {
                        if (ops[i].Key != key) continue;
                        Console.WriteLine($"== {mp.Map} @{i}: " + string.Join(" | ", Enumerable.Range(Math.Max(0, i - 6), Math.Min(7, i + 1)).Select(k => ops[k].ToString())));
                        limit--;
                    }
                    if (limit == 0) break;
                }
                return 0;
            }

        case "var-usage":
            return ScriptTools.VarUsage(langDir);

        case "dump-jsm" when argList.Count >= 2:
            {
                var j = JsmFile.Parse(File.ReadAllBytes(argList[1]));
                for (int s = 0; s < j.ScriptCount; s++)
                    Console.Write($"script #{s}\n{JsmAssembler.Disassemble(j.GetScript(s))}end\n");
                return 0;
            }

        case "verify-scripts":
            return ScriptTools.VerifyAll(langDir);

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
    var textSymbols = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
    var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
    foreach (var patchFile in Directory.EnumerateFiles(patchDir, "*.json"))
    {
        var patch = JsonSerializer.Deserialize<FieldTextPatch>(File.ReadAllText(patchFile), jsonOpts)
            ?? throw new InvalidDataException($"Empty patch: {patchFile}");
        var field = FieldText.Load(langDir, patch.Map);
        foreach (var (key, text) in patch.Strings ?? new())
        {
            int index = int.Parse(key);
            if (index < 0 || index >= field.Msd.Count)
                throw new InvalidDataException($"{patch.Map}: string {index} out of range (0..{field.Msd.Count - 1}).");
            field.Msd.SetText(index, text);
        }
        // New lines go after the game's own, so existing string numbers never move.
        var symbols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in patch.Add ?? new())
        {
            symbols[name] = field.Msd.Count;
            field.Msd.RawStrings.Add(Ff8Text.Encode(text));
        }
        textSymbols[patch.Map] = symbols;

        string dest = Path.Combine(outDir, field.ModRelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.WriteAllBytes(dest, field.Msd.ToBytes());
        Console.WriteLine($"patched {patch.Map}: {patch.Strings?.Count ?? 0} changed, {symbols.Count} added string(s) -> {field.ModRelativePath}");
    }

    // 3. Script patches: vanilla .jsm from the player's own install + our edits.
    string scriptDir = Path.Combine(repo, "mod", "scripts");
    if (Directory.Exists(scriptDir))
    {
        foreach (var patchFile in Directory.EnumerateFiles(scriptDir, "*.gws"))
        {
            string mapName = Path.GetFileNameWithoutExtension(patchFile);
            var map = FieldMap.Open(langDir, mapName);
            var jsm = map.ReadJsm();
            var patch = ScriptPatch.Parse(File.ReadAllText(patchFile));
            try { patch.Apply(jsm, map.ScriptNames(jsm), textSymbols.GetValueOrDefault(mapName)); }
            catch (Exception ex) { throw new InvalidDataException($"{Path.GetFileName(patchFile)}: {ex.Message}", ex); }
            string dest = Path.Combine(outDir, map.ModRelativePath("jsm"));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.WriteAllBytes(dest, jsm.ToBytes());
            Console.WriteLine($"patched {mapName}: {patch.Edits.Count} script edit(s) -> {map.ModRelativePath("jsm")}");
        }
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
           gw dump-script <map> [--game <dir>]
           gw verify-scripts [--game <dir>]
           gw build-mod [--deploy] [--game <dir>] [--library <dir>]
    """);

sealed record FieldTextPatch(string Map, Dictionary<string, string>? Strings, Dictionary<string, string>? Add);
