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
| `src/GardenWars.Ff8` | FF8 file formats: `.fs/.fi/.fl` archives, LZSS, field text (`.msd`), field scripts (`.jsm`) |
| `tools/GardenWars.Cli` | Build tool: dumps game text, builds and deploys the Junction VIII mod |
| `tests/GardenWars.Tests` | Unit tests (the real-data test runs only where the game is installed) |
| `mod/GardenWars/` | Static Junction VIII package files (`mod.xml`, later art/previews) |
| `mod/text/*.json` | Text patches: map name + string index → new text |
| `mod/scripts/*.gws` | Field script patches (find/replace on the text form of a map's scripts) |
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

To add **new** lines (for new scenes or choices), put them under `"add"` with a name.
They are appended after the game's own lines, and scripts use them as `$name`:

```json
"add": { "enroll_done": "Dr. Aldane\n“Welcome to Balamb Garden, {0330}.”" }
```
```
    PSHN_L 0
    PSHN_L $enroll_done
    PSHN_L 16
    PSHN_L 35
    AMESW
```

Garden Wars' own save variables are listed in [docs/variables.md](docs/variables.md).

## Changing field scripts

Field scripts (`.jsm`) drive every scene: who walks where, which line shows, choices,
battles, map jumps. We ship *patches* to them, never whole game scripts.

1. Read a map's scripts: `dump-script <map>` (one `script Entity::method ... end` block each;
   jumps are shown as `@L0` labels so you can insert code freely).
2. Write `mod/scripts/<map>.gws`:
   ```
   ; skip the opening movie
   script dic::defalut
   find
       PSHN_L 30
       PSHN_L 1
       MOVIEREADY
       MOVIE
       MAPFADEOFF
       MOVIESYNC
   with
   end
   ```
   `find` must match exactly one place in that script; `with` is what goes there (empty = delete).
   A `body` block instead of `find`/`with` replaces the whole script with your own code.
3. `build-mod --deploy`. `verify-scripts` checks that every map in the game round-trips exactly.

## Testing in game

Junction VIII auto-imports the `GardenWars` folder from its library. Mods higher in the load
order win, so for testing use a separate Junction VIII profile with only Garden Wars active
(other gameplay mods such as Ragnarok also replace Balamb dialogue).
