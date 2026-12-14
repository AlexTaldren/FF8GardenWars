using GardenWars.Ff8;

namespace GardenWars.Tests;

public class ScriptTests
{
    /// <summary>One "Other" entity with two scripts: #0 = LBL 0, RET 8 ; #1 = LBL 1, PSHN_L 1, JPF +2, NOP, RET 8.</summary>
    private static byte[] TinyJsm()
    {
        var ops = new List<JsmOp>
        {
            JsmOp.Make(JsmOpcodes.LBL, 0), JsmOp.Make(JsmOpcodes.RET, 8),
            JsmOp.Make(JsmOpcodes.LBL, 1), JsmOp.Make(7, 1), JsmOp.Make(JsmOpcodes.JPF, 2), JsmOp.Make(0, null), JsmOp.Make(JsmOpcodes.RET, 8),
        };
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(new byte[] { 0, 0, 0, 1 });        // doors, lines, backgrounds, others
        bw.Write((ushort)10);                        // script table offset (8 + 1 entity * 2)
        bw.Write((ushort)16);                        // data offset (10 + 3 entries * 2)
        bw.Write((ushort)((0 << 7) | 1));            // entity: first script 0, 2 scripts
        bw.Write((ushort)0); bw.Write((ushort)2); bw.Write((ushort)7); // script starts + end sentinel
        foreach (var op in ops) bw.Write(op.Raw);
        return ms.ToArray();
    }

    [Fact]
    public void Parse_and_serialize_is_byte_exact()
    {
        var raw = TinyJsm();
        var jsm = JsmFile.Parse(raw);
        Assert.Equal(2, jsm.ScriptCount);
        Assert.Equal(raw, jsm.ToBytes());
    }

    [Fact]
    public void Jumps_become_labels_and_assemble_back()
    {
        var jsm = JsmFile.Parse(TinyJsm());
        string text = JsmAssembler.Disassemble(jsm.GetScript(1));
        Assert.Contains("JPF @L0", text);
        Assert.Equal(jsm.GetScript(1), JsmAssembler.Assemble(text));
    }

    [Fact]
    public void Find_with_patch_edits_one_script_and_shifts_the_rest()
    {
        var jsm = JsmFile.Parse(TinyJsm());
        var patch = ScriptPatch.Parse("""
            script #0
            find
                RET 8
            with
                PSHN_L 5    ; inserted
                RET 8
            end
            """);
        patch.Apply(jsm, ["a", "b"]);

        Assert.Equal(3, jsm.GetScript(0).Count);
        Assert.Equal(5, jsm.GetScript(1).Count);           // script 1 unchanged, just moved
        Assert.Equal(JsmOpcodes.LBL, jsm.GetScript(1)[0].Key);
        var reparsed = JsmFile.Parse(jsm.ToBytes());
        Assert.Equal(jsm.GetScript(1), reparsed.GetScript(1));
    }

    [Fact]
    public void Text_symbols_resolve_to_added_line_numbers()
    {
        var ops = JsmAssembler.Assemble("PSHN_L $greeting\nAMESW", new Dictionary<string, int> { ["greeting"] = 70 });
        Assert.Equal(70, ops[0].Param);
        Assert.Throws<FormatException>(() => JsmAssembler.Assemble("PSHN_L $missing"));
    }

    [Fact]
    public void Find_must_match_exactly_once()
    {
        var jsm = JsmFile.Parse(TinyJsm());
        var patch = ScriptPatch.Parse("script b\nfind\n  MES 1\nwith\nend\n");
        Assert.Throws<InvalidDataException>(() => patch.Apply(jsm, ["a", "b"]));
    }

    [Fact]
    public void Real_start0_patch_removes_the_opening_movie()
    {
        string lang = Path.Combine(
            Environment.GetEnvironmentVariable("FF8_GAME_DIR")
                ?? @"C:\Program Files (x86)\Steam\steamapps\common\FINAL FANTASY VIII",
            "Data", "lang-en");
        if (!File.Exists(Path.Combine(lang, "field.fs"))) return; // no game here (e.g. CI)

        var map = FieldMap.Open(lang, "start0");
        var jsm = map.ReadJsm();
        var names = map.ScriptNames(jsm);
        string repo = FindRepoRoot();
        ScriptPatch.Parse(File.ReadAllText(Path.Combine(repo, "mod", "scripts", "start0.gws"))).Apply(jsm, names);

        var body = jsm.GetScript(1);
        Assert.DoesNotContain(body, op => JsmOpcodes.NameOf(op.Key) == "MOVIE");
        Assert.Contains(body, op => JsmOpcodes.NameOf(op.Key) == "MAPJUMPO");
        var reparsed = JsmFile.Parse(jsm.ToBytes());
        Assert.Equal(body, reparsed.GetScript(1));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GardenWars.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }
}
