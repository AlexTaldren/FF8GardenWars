namespace GardenWars.Ff8;

/// <summary>
/// Patches for field scripts, written against the text form from <see cref="JsmAssembler"/>.
/// We ship patches rather than whole scripts, so the repo never carries game code.
///
///   ; comment
///   script dic::defalut          (script name from dump-script, or #index)
///   find
///       PSHN_L 30
///       MOVIE
///   with
///       NOP                      (empty "with" deletes the found lines)
///   end
///
///   script quistis::talk
///   body                         (replaces the whole script with our own code)
///       LBL 28
///       RET 8
///   end
///
/// A "find" block must match exactly one place in the script (whitespace-insensitive).
/// </summary>
public sealed class ScriptPatch
{
    public abstract record Edit(string Script);
    public sealed record FindReplace(string Script, List<string> Find, List<string> With) : Edit(Script);
    public sealed record ReplaceBody(string Script, List<string> Body) : Edit(Script);

    public List<Edit> Edits { get; } = new();

    public static ScriptPatch Parse(string text)
    {
        var patch = new ScriptPatch();
        string? script = null;
        string mode = "";
        List<string> find = new(), with = new(), body = new();

        int lineNo = 0;
        foreach (var rawLine in text.Split('\n'))
        {
            lineNo++;
            int c = rawLine.IndexOf(';');
            string line = Normalize(c >= 0 ? rawLine[..c] : rawLine);
            if (line.Length == 0) continue;

            string lower = line.ToLowerInvariant();
            if (lower.StartsWith("script "))
            {
                if (script is not null) throw new FormatException($"line {lineNo}: 'script' before 'end'.");
                script = line[7..].Trim();
                mode = ""; find = new(); with = new(); body = new();
            }
            else if (lower is "find" or "with" or "body")
            {
                if (script is null) throw new FormatException($"line {lineNo}: '{line}' outside a script block.");
                mode = lower;
            }
            else if (lower == "end")
            {
                if (script is null) throw new FormatException($"line {lineNo}: 'end' without 'script'.");
                if (mode == "body") patch.Edits.Add(new ReplaceBody(script, body));
                else if (find.Count > 0) patch.Edits.Add(new FindReplace(script, find, with));
                else throw new FormatException($"line {lineNo}: script block for '{script}' has no find/body.");
                script = null;
            }
            else
            {
                switch (mode)
                {
                    case "find": find.Add(line); break;
                    case "with": with.Add(line); break;
                    case "body": body.Add(line); break;
                    default: throw new FormatException($"line {lineNo}: instruction outside find/with/body.");
                }
            }
        }
        if (script is not null) throw new FormatException($"Missing 'end' for script '{script}'.");
        return patch;
    }

    /// <summary>Applies all edits to the script file.</summary>
    public void Apply(JsmFile jsm, string[] scriptNames, IReadOnlyDictionary<string, int>? textSymbols = null)
    {
        foreach (var edit in Edits)
        {
            int index = ResolveScript(edit.Script, scriptNames);
            List<JsmOp> newBody;
            if (edit is ReplaceBody rb)
            {
                newBody = JsmAssembler.Assemble(string.Join('\n', rb.Body), textSymbols);
            }
            else
            {
                var fr = (FindReplace)edit;
                var lines = JsmAssembler.Disassemble(jsm.GetScript(index))
                    .Split('\n').Select(Normalize).Where(l => l.Length > 0).ToList();
                int at = -1, matches = 0;
                for (int i = 0; i + fr.Find.Count <= lines.Count; i++)
                {
                    bool ok = true;
                    for (int k = 0; k < fr.Find.Count && ok; k++)
                        ok = string.Equals(lines[i + k], fr.Find[k], StringComparison.OrdinalIgnoreCase);
                    if (ok) { at = i; matches++; }
                }
                if (matches != 1)
                    throw new InvalidDataException($"{edit.Script}: find block matched {matches} times (needs exactly 1).");
                lines.RemoveRange(at, fr.Find.Count);
                lines.InsertRange(at, fr.With);
                newBody = JsmAssembler.Assemble(string.Join('\n', lines), textSymbols);
            }

            if (newBody.Count == 0 || newBody[0].Key != JsmOpcodes.LBL)
                newBody.Insert(0, JsmOp.Make(JsmOpcodes.LBL, index));
            jsm.ReplaceScript(index, newBody);
        }
    }

    private static int ResolveScript(string name, string[] scriptNames)
    {
        if (name.StartsWith('#')) return int.Parse(name[1..]);
        var hits = scriptNames.Select((n, i) => (n, i))
            .Where(t => string.Equals(t.n, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count == 0) throw new InvalidDataException($"Script '{name}' not found.");
        if (hits.Count > 1) throw new InvalidDataException($"Script name '{name}' is ambiguous; use #index.");
        return hits[0].i;
    }

    private static string Normalize(string s) =>
        string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
