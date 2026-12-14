# Garden Wars

A total-conversion mod for **Final Fantasy VIII** (Steam 2013 edition + FFNx), set long
after the original game, with a rebuilt Trabia Garden and a war between the Gardens.
It is delivered as a **Junction VIII** mod. A separate C#/.NET war simulation runs
alongside the game (locally or on a shared server) and talks to it only through save files.

Design doc: https://claude.ai/artifact/FpLRByinKfuUQgey8Dk92M

First milestone: **Cadet Day One** at Balamb.

## Ground rules

- **Never modify the original game files.** Everything ships through Junction VIII,
  which overlays our files at runtime.
- **Never commit game data** (archives, extracted `.msd`/`.jsm`, textures from the game).
  The repo holds only our own sources and *patches*; the build tool reads the player's own
  install and produces the modded files locally.

## Layout

| Path | What it is |
|---|---|
| `src/GardenWars.Core` | War simulation engine (factions, Gardens, regions, daily tick) |
| `src/GardenWars.Ff8` | FF8 file formats: `.fs/.fi/.fl` archives, LZSS, field text (`.msd`) |
| `tools/GardenWars.Cli` | Build tool: dumps game text, builds and deploys the Junction VIII mod |
| `tests/GardenWars.Tests` | Unit tests (the real-data test runs only where the game is installed) |
| `mod/GardenWars/` | Static Junction VIII package files (`mod.xml`, later art/previews) |
| `mod/text/*.json` | Text patches: map name + string index → new text |
| `build/` | Generated mod package (git-ignored) |

## Setup (Windows)

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. FF8 Steam 2013 and Junction VIII installed. Defaults assumed:
   - Game: `C:\Program Files (x86)\Steam\steamapps\common\FINAL FANTASY VIII`
     (override with `--game <dir>` or the `FF8_GAME_DIR` environment variable)
   - Junction VIII library: read from Junction VIII's `settings.xml`
     (override with `--library <dir>`)

## Everyday commands

```powershell
# Show a field map's dialogue with string numbers
dotnet run --project tools/GardenWars.Cli -- dump-field bghoke_2

# Build the mod into build/GardenWars and copy it into the Junction VIII library
dotnet run --project tools/GardenWars.Cli -- build-mod --deploy

# Run the tests
dotnet test
```

## Changing in-game text

1. Find the map and string number with `dump-field <map>`.
2. Add or edit `mod/text/<map>.json`:
   ```json
   { "map": "bghoke_2", "strings": { "2": "Dr. Kadowaki\n“Welcome to Garden Wars, cadet.\n How are you feeling?”\n(Ok, I guess)\n(My forehead hurts)" } }
   ```
   `\n` is a line break, a leading space on a line matches the game's indentation,
   and `{xx}` / `{xxyy}` are FF8 control codes (e.g. `{0330}` = Squall's name, `{01}` = next page).
3. `build-mod --deploy`, then launch from Junction VIII.

## Testing in game

Junction VIII auto-imports the `GardenWars` folder from its library. Mods higher in the load
order win, so for testing use a separate Junction VIII profile with only Garden Wars active
(other gameplay mods such as Ragnarok also replace Balamb dialogue).
