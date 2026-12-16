using System.Text;

namespace GardenWars.Ff8;

/// <summary>
/// Text form of field scripts. One instruction per line: "MNEMONIC [param]".
/// JMP/JPF targets are written as labels ("JPF @L3" ... "@L3:") so code can be inserted
/// without recomputing offsets. Comments start with ';'.
/// A parameter written as "$name" is the index of a dialogue line the mod added
/// (see the "add" section of mod/text/&lt;map&gt;.json).
/// </summary>
public static class JsmAssembler
{
    public static string Disassemble(IReadOnlyList<JsmOp> ops)
    {
        var targets = new SortedSet<int>();
        for (int i = 0; i < ops.Count; i++)
            if (ops[i].HasParam && JsmOpcodes.IsRelativeJump(ops[i].Key)
                && i + ops[i].Param >= 0 && i + ops[i].Param <= ops.Count)
                targets.Add(i + ops[i].Param);
        var labelOf = targets.Select((t, n) => (t, n)).ToDictionary(x => x.t, x => $"@L{x.n}");

        var sb = new StringBuilder();
        for (int i = 0; i <= ops.Count; i++)
        {
            if (labelOf.TryGetValue(i, out var lbl)) sb.Append(lbl).Append(":\n");
            if (i == ops.Count) break;
            var op = ops[i];
            sb.Append("    ").Append(JsmOpcodes.NameOf(op.Key));
            if (op.HasParam)
            {
                sb.Append(' ');
                // Jumps that leave the script (rare, in a few test maps) stay as raw offsets.
                if (JsmOpcodes.IsRelativeJump(op.Key) && labelOf.TryGetValue(i + op.Param, out var target))
                    sb.Append(target);
                else sb.Append(op.Param);
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    public static List<JsmOp> Assemble(string text, IReadOnlyDictionary<string, int>? symbols = null)
    {
        var lines = text.Split('\n')
            .Select(l => { int c = l.IndexOf(';'); return (c >= 0 ? l[..c] : l).Trim(); })
            .Where(l => l.Length > 0)
            .ToList();

        // Pass 1: label positions.
        var labels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int pos = 0;
        foreach (var l in lines)
        {
            if (l.EndsWith(':')) labels[l[..^1]] = pos;
            else pos++;
        }

        // Pass 2: encode.
        var ops = new List<JsmOp>();
        foreach (var l in lines)
        {
            if (l.EndsWith(':')) continue;
            var parts = l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 2) throw new FormatException($"Too many operands: '{l}'.");
            int key = JsmOpcodes.KeyOf(parts[0]);
            int? param = null;
            if (parts.Length == 2)
            {
                string p = parts[1];
                if (p.StartsWith('@'))
                {
                    if (!labels.TryGetValue(p, out int target)) throw new FormatException($"Unknown label '{p}'.");
                    param = target - ops.Count;
                }
                else if (p.StartsWith('$'))
                {
                    if (symbols is null || !symbols.TryGetValue(p[1..], out int v))
                        throw new FormatException($"Unknown text symbol '{p}'.");
                    param = v;
                }
                else param = p.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? Convert.ToInt32(p[2..], 16) : int.Parse(p);
                if (key == 0) throw new FormatException("NOP cannot take a parameter.");
            }
            ops.Add(JsmOp.Make(key, param));
        }
        return ops;
    }
}
