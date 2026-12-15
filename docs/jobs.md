# Garden Wars jobs (training tracks)

A cadet picks a job at enrollment: first a path, then a job. The job id goes in `VAR 762`.
**Ids never change once released**, because saves store them.

FF8 ties limit breaks, weapons and growth to the eight playable **slots**, not to classes.
So every job is built on the slot whose limit break fits it best, and several jobs can share
a slot. Jobs on the same slot share a limit break and weapon line. They differ in their
starting kit: magic, abilities, GFs and items, which scripts give at enrollment.
Because a slot can only be in the party once, two jobs on the same slot can't be in one squad.

| Id | Path | Job | Slot | Limit break | Inspired by |
|---|---|---|---|---|---|
| 1 | Melee | Gunblade specialist | Squall | Renzokuken | Squall, Seifer |
| 2 | Melee | Pugilist | Zell | Duel | Zell; classic Monk |
| 3 | Melee | Dual blades | Zell | Duel | Kiros |
| 4 | Melee | Thief | Zell | Duel | Classic Thief; Mug and speed |
| 5 | Knight | Paladin | Seifer | Fire Cross / No Mercy | Classic Paladin; tank with Cover, white magic |
| 6 | Knight | Dark knight | Seifer | Fire Cross / No Mercy | Seifer; classic Dark Knight |
| 7 | Ranged | Sniper | Irvine | Shot | Irvine |
| 8 | Ranged | Machine gunner | Irvine | Shot | Laguna |
| 9 | Ranged | Heavy weapons | Irvine | Shot | Ward |
| 10 | Magic | Black mage | Rinoa | Angel Wing | Classic Black Mage |
| 11 | Magic | White mage | Selphie | Slot (cures, walls) | Classic White Mage |
| 12 | Magic | Sorcerer | Edea | Ice Strike | Edea, the sorceresses |
| 13 | Magic | Summoner | Edea | Ice Strike | Classic Summoner; GF specialist |
| 14 | Specialist | Blue mage | Quistis | Blue Magic | Quistis |
| 15 | Specialist | Red mage | Quistis | Blue Magic | Classic Red Mage; whip and mixed magic |
| 16 | Specialist | Beastmaster | Rinoa | Combine (Angelo) | Rinoa and Angelo |
| 17 | Specialist | Bard | Selphie | Slot | Selphie's music; classic Bard |

## Starter kits

Given at enrollment by `mod/scripts/bghoke_2.gws` (ADDMAGIC to character 0, ADDITEM).
Until the cadet plays on their job's own slot, everything goes to character 0 (the Squall slot).

| Id | Job | Magic | Items |
|---|---|---|---|
| 1 | Gunblade specialist | Fire ×10 | Potion ×5 |
| 2 | Pugilist | Protect ×5 | Potion ×8 |
| 3 | Dual blades | Haste ×3 | Potion ×5 |
| 4 | Thief | Blind ×10, Sleep ×5 | Potion ×5, Echo Screen ×3 |
| 5 | Paladin | Cure ×10, Protect ×5 | Phoenix Down ×2 |
| 6 | Dark knight | Drain ×5, Bio ×5 | Potion ×5 |
| 7 | Sniper | Blind ×5 | Normal Ammo ×20, Shotgun Ammo ×5 |
| 8 | Machine gunner | Slow ×5 | Normal Ammo ×40, Potion ×3 |
| 9 | Heavy weapons | none | Shotgun Ammo ×10, Fire Ammo ×5, Potion ×3 |
| 10 | Black mage | Fire, Blizzard, Thunder ×15 each | none |
| 11 | White mage | Cure ×20, Esuna ×5, Protect ×5 | Phoenix Down ×2 |
| 12 | Sorcerer | Bio ×5, Slow ×5, Sleep ×10 | none |
| 13 | Summoner | Scan ×10, Cure ×5 | Potion ×3 |
| 14 | Blue mage | Scan ×10, Blind ×5 | Potion ×5 |
| 15 | Red mage | Fire ×8, Cure ×8 | Potion ×3 |
| 16 | Beastmaster | Scan ×5, Protect ×5 | Potion ×5 |
| 17 | Bard | Shell ×5, Silence ×5 | Echo Screen ×5 |

Starting Gil by hometown (`VAR 761`): Balamb 300, Timber 200, Dollet 400, Deling City 600,
Winhill 250, Trabia 150, Fisherman's Horizon 350.

Not in kits yet: GFs (no field opcode grants one; the original gives them through story
scripts) and job abilities. Both need the per-slot work below.

## Open questions

- **Seifer and Edea slots** (ids 5, 6, 12, 13): they only join for short stretches in the
  original game. Whether they work as full-time party members still needs an in-game test.
- **Laguna, Kiros and Ward**: their own models and limit breaks (Desperado, Blood Pain,
  Massive Anchor) would suit Machine gunner, Dual blades and Heavy weapons better. Whether
  a cadet can use them full-time is unknown. For now those jobs sit on the Irvine and Zell slots.
- Starting kits per job are not built yet; today the job is stored but changes nothing.
