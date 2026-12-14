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
