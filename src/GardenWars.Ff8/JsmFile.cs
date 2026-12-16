using System.Text;

namespace GardenWars.Ff8;

/// <summary>
/// A field script file (.jsm). Layout (little-endian):
///   u8 countDoors, u8 countLines, u8 countBackgrounds, u8 countOthers,
///   u16 offsetScriptTable, u16 offsetScriptData,
///   u16 entity entries (label = e >> 7, scripts = (e &amp; 0x7F) + 1), in order Lines, Doors, Backgrounds, Others,
///   u16 script table (pos = e &amp; 0x7FFF in opcodes from offsetScriptData; bit 15 is a flag we keep as-is),
///   then 4-byte opcodes.
/// We keep every raw value so an unedited file re-serializes byte for byte.
/// </summary>
public sealed class JsmFile
{
    public enum EntityKind { Line, Door, Background, Other }

    public sealed record Entity(int Index, EntityKind Kind, int FirstScript, int ScriptCount);

    private byte[] _header = [];       // first 8 bytes
    private ushort[] _entityRaw = [];
    private ushort[] _scriptTable = [];  // raw entries incl. sentinel and padding
    private List<JsmOp> _ops = new();

    public IReadOnlyList<Entity> Entities { get; private set; } = [];
    public int ScriptCount { get; private set; }
    public IReadOnlyList<JsmOp> Ops => _ops;

    public static JsmFile Parse(byte[] data)
    {
        var f = new JsmFile { _header = data[..8] };
        int doors = data[0], lines = data[1], bgs = data[2], others = data[3];
        int offTable = BitConverter.ToUInt16(data, 4);
        int offData = BitConverter.ToUInt16(data, 6);

        int entityCount = (offTable - 8) / 2;
        f._entityRaw = new ushort[entityCount];
        for (int i = 0; i < entityCount; i++) f._entityRaw[i] = BitConverter.ToUInt16(data, 8 + i * 2);

        int tableCount = (offData - offTable) / 2;
        f._scriptTable = new ushort[tableCount];
        for (int i = 0; i < tableCount; i++) f._scriptTable[i] = BitConverter.ToUInt16(data, offTable + i * 2);

        int opCount = (data.Length - offData) / 4;
        for (int i = 0; i < opCount; i++) f._ops.Add(new JsmOp(BitConverter.ToUInt32(data, offData + i * 4)));
        if ((data.Length - offData) % 4 != 0)
            throw new InvalidDataException("Script data is not a multiple of 4 bytes.");

        // Current format first; a few old/test maps use the older entity encoding (as Deling does).
        f.Entities = ReadEntities(f._entityRaw, lines, doors, bgs, oldFormat: false, out int total);
        if (total > tableCount)
            f.Entities = ReadEntities(f._entityRaw, lines, doors, bgs, oldFormat: true, out total);
        f.ScriptCount = Math.Min(total, tableCount);
        f.OldFormat = total > tableCount || f.Entities.Any(e => e.FirstScript + e.ScriptCount > tableCount);
        return f;
    }

    /// <summary>True for the few maps whose tables do not decode cleanly; they are read-only.</summary>
    public bool OldFormat { get; private set; }

    private static List<Entity> ReadEntities(ushort[] raw, int lines, int doors, int bgs, bool oldFormat, out int total)
    {
        var ents = new List<Entity>();
        total = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            ushort e = raw[i];
            var kind = i < lines ? EntityKind.Line
                : i < lines + doors ? EntityKind.Door
                : i < lines + doors + bgs ? EntityKind.Background
                : EntityKind.Other;
            var ent = oldFormat
                ? new Entity(i, kind, e & 0xFF, (e >> 8) + 1)
                : new Entity(i, kind, e >> 7, (e & 0x7F) + 1);
            ents.Add(ent);
            total = Math.Max(total, ent.FirstScript + ent.ScriptCount);
        }
        return ents;
    }

    public int ScriptStart(int script) => _scriptTable[script] & 0x7FFF;

    public int ScriptEnd(int script) =>
        script + 1 < _scriptTable.Length && script + 1 <= ScriptCount && (_scriptTable[script + 1] & 0x7FFF) >= ScriptStart(script)
            ? _scriptTable[script + 1] & 0x7FFF
            : _ops.Count;

    public IReadOnlyList<JsmOp> GetScript(int script)
    {
        int s = ScriptStart(script), e = ScriptEnd(script);
        return _ops.GetRange(s, e - s);
    }

    /// <summary>Replaces one script's body; later scripts' positions shift accordingly.</summary>
    public void ReplaceScript(int script, IReadOnlyList<JsmOp> body)
    {
        if (OldFormat) throw new InvalidOperationException("This map uses an old script table layout; editing it is not supported.");
        if (script < 0 || script >= ScriptCount) throw new ArgumentOutOfRangeException(nameof(script));
        int s = ScriptStart(script), e = ScriptEnd(script);
        int delta = body.Count - (e - s);
        _ops.RemoveRange(s, e - s);
        _ops.InsertRange(s, body);
        if (_ops.Count > 0x7FFF) throw new InvalidOperationException("Script data too large (max 32767 opcodes).");

        // Shift the start of every following script plus the end sentinel (entry ScriptCount, if present).
        int last = Math.Min(ScriptCount, _scriptTable.Length - 1);
        for (int i = script + 1; i <= last; i++)
        {
            int pos = (_scriptTable[i] & 0x7FFF) + delta;
            _scriptTable[i] = (ushort)((_scriptTable[i] & 0x8000) | (pos & 0x7FFF));
        }
    }

    public byte[] ToBytes()
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(_header);
        foreach (var e in _entityRaw) bw.Write(e);
        foreach (var t in _scriptTable) bw.Write(t);
        foreach (var op in _ops) bw.Write(op.Raw);
        return ms.ToArray();
    }

    /// <summary>Reads a .sym file (32-byte lines) and returns one name per script, by script index.</summary>
    public static string[] ScriptNamesFromSym(byte[]? sym, int scriptCount)
    {
        var names = new string[scriptCount];
        for (int i = 0; i < scriptCount; i++) names[i] = $"script{i}";
        if (sym is null) return names;
        var lines = Encoding.ASCII.GetString(sym).Split('\n')
            .Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
        // Script names are the last scriptCount lines; entity names come before them.
        int offset = lines.Length - scriptCount;
        if (offset < 0) return names;
        for (int i = 0; i < scriptCount; i++) names[i] = lines[offset + i];
        return names;
    }
}
