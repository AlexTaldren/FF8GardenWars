using System.Text;
using GardenWars.Ff8;

static class ScriptTools
{
    public static string Dump(FieldMap map)
    {
        var jsm = map.ReadJsm();
        var names = map.ScriptNames(jsm);
        var sb = new StringBuilder();
        sb.Append($"; {map.Map}  ->  {map.ModRelativePath("jsm")}  ({jsm.Entities.Count} entities, {jsm.ScriptCount} scripts)\n");
        foreach (var e in jsm.Entities)
        {
            sb.Append($"\n; ===== entity {e.Index} ({e.Kind}) =====\n");
            for (int s = e.FirstScript; s < e.FirstScript + e.ScriptCount; s++)
            {
                sb.Append($"script {names[s]}   ; #{s}\n");
                sb.Append(JsmAssembler.Disassemble(jsm.GetScript(s)));
                sb.Append("end\n");
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Lists which save variables (PSHM_*/POPM_*/PSHSM_* addresses) any field script uses,
    /// so we can pick unused ones for Garden Wars state.
    /// </summary>
    public static int VarUsage(string langDir)
    {
        var field = Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field"));
        var used = new Dictionary<int, HashSet<string>>(); // address -> maps
        var widths = new Dictionary<int, int>();
        foreach (var e in field.Entries.Where(e => e.Path.EndsWith(".fs", StringComparison.OrdinalIgnoreCase)))
        {
            string name = Path.GetFileNameWithoutExtension(e.Path);
            var map = FieldMap.Open(field, name);
            var raw = map.TryRead("jsm");
            if (raw is null) continue;
            foreach (var op in JsmFile.Parse(raw).Ops)
            {
                if (!op.HasParam) continue;
                string n = JsmOpcodes.NameOf(op.Key);
                int width = n.EndsWith("_B") ? 1 : n.EndsWith("_W") ? 2 : n.EndsWith("_L") ? 4 : 0;
                if (width == 0 || !(n.StartsWith("PSHM") || n.StartsWith("POPM") || n.StartsWith("PSHSM"))) continue;
                for (int b = 0; b < width; b++)
                {
                    int addr = op.Param + b;
                    if (!used.TryGetValue(addr, out var set)) used[addr] = set = new();
                    set.Add(name);
                }
            }
        }
        // Report used ranges and free gaps in 0..1023 (the persistent block).
        Console.WriteLine("Free byte ranges in 0..1023 (not read or written by any field script):");
        int? start = null;
        for (int a = 0; a <= 1024; a++)
        {
            bool free = a < 1024 && !used.ContainsKey(a);
            if (free && start is null) start = a;
            if (!free && start is not null) { Console.WriteLine($"  {start}-{a - 1}  ({a - start} bytes)"); start = null; }
        }
        Console.WriteLine($"Addresses >= 1024 used by {used.Keys.Count(k => k >= 1024)} distinct bytes (field-local temporaries).");
        return 0;
    }

    /// <summary>
    /// Checks every field map: the .jsm re-serializes byte for byte, and every script
    /// survives disassemble → assemble unchanged.
    /// </summary>
    public static int VerifyAll(string langDir)
    {
        var field = Ff8Archive.OpenFromDisk(Path.Combine(langDir, "field"));
        var maps = field.Entries.Where(e => e.Path.EndsWith(".fs", StringComparison.OrdinalIgnoreCase))
            .Select(e => Path.GetFileNameWithoutExtension(e.Path)).ToList();
        int ok = 0, noScript = 0, failed = 0, scripts = 0;
        foreach (var name in maps)
        {
            try
            {
                var map = FieldMap.Open(field, name);
                var raw = map.TryRead("jsm");
                if (raw is null) { noScript++; continue; }
                var jsm = JsmFile.Parse(raw);
                if (!jsm.ToBytes().AsSpan().SequenceEqual(raw)) throw new Exception("re-serialize mismatch");
                for (int s = 0; s < jsm.ScriptCount; s++)
                {
                    var body = jsm.GetScript(s);
                    var back = JsmAssembler.Assemble(JsmAssembler.Disassemble(body));
                    if (!back.SequenceEqual(body)) throw new Exception($"script {s} text round trip mismatch");
                    scripts++;
                }
                ok++;
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL {name}: {ex.Message}");
            }
        }
        Console.WriteLine($"{ok} maps OK ({scripts} scripts), {noScript} without scripts, {failed} failed, of {maps.Count}.");
        return failed == 0 ? 0 : 3;
    }
}
