namespace GardenWars.Core;

// War simulation skeleton. Phase 0 only defines the shapes; rules come later.
// The same engine runs locally or on a shared server, and talks to the game
// only through the save-file bridge (no game-side plugin).

public sealed record Faction(string Id, string Name);

public sealed record Garden(string Id, string Name, string FactionId, int Strength, int Morale);

public sealed record Region(string Id, string Name, string? ControllingFactionId);

public sealed class WarState
{
    public int Day { get; private set; }
    public List<Faction> Factions { get; } = new();
    public List<Garden> Gardens { get; } = new();
    public List<Region> Regions { get; } = new();

    /// <summary>Advances the war by one day. Deterministic for a given seed.</summary>
    public void Tick(int seed)
    {
        var rng = new Random(HashCode.Combine(seed, Day));
        for (int i = 0; i < Gardens.Count; i++)
        {
            var g = Gardens[i];
            int drift = rng.Next(-1, 2);
            Gardens[i] = g with { Morale = Math.Clamp(g.Morale + drift, 0, 100) };
        }
        Day++;
    }

    /// <summary>Starting state for milestone 1, "Cadet Day One" at Balamb.</summary>
    public static WarState CreateCadetDayOne()
    {
        var s = new WarState();
        s.Factions.Add(new Faction("balamb", "Balamb Garden"));
        s.Factions.Add(new Faction("galbadia", "Galbadia Garden"));
        s.Factions.Add(new Faction("trabia", "Trabia Garden"));
        s.Gardens.Add(new Garden("balamb", "Balamb Garden", "balamb", 60, 70));
        s.Gardens.Add(new Garden("galbadia", "Galbadia Garden", "galbadia", 70, 60));
        s.Gardens.Add(new Garden("trabia", "Trabia Garden (rebuilt)", "trabia", 45, 80));
        s.Regions.Add(new Region("balamb", "Balamb", "balamb"));
        s.Regions.Add(new Region("galbadia", "Galbadia", "galbadia"));
        s.Regions.Add(new Region("trabia", "Trabia", "trabia"));
        return s;
    }
}
