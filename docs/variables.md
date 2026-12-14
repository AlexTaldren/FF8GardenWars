# Garden Wars save variables

Field scripts keep game state in a block of save variables (`VAR n`, read with `PSHM_*`,
written with `POPM_*`). We only use addresses that **no field script in the base game touches**,
found with:

```powershell
dotnet run --project tools/GardenWars.Cli -- var-usage
```

The largest free range is 753–1023. Garden Wars uses 760 upward.

> Caveat: `var-usage` scans field scripts only. The world map and battle scripts are not
> scanned yet, and the save layout has not been checked with Hyne. Treat this block as
> provisional until that phase 0 spike is done.

| VAR | Size | Meaning | Values |
|---|---|---|---|
| 760 | byte | Enrolled flag | 0 = not yet, 1 = enrollment done |
| 761 | byte | Origin town | 1 Balamb, 2 Timber, 3 Dollet, 4 Deling City, 5 Winhill, 6 Trabia, 7 Fisherman's Horizon |
| 762 | byte | Specialization (training track) | 1 Gunblade (Squall slot), 2 Martial arts (Zell), 3 Marksman (Irvine), 4 Sorcery (Rinoa), 5 Field medic (Selphie), 6 Blue mage (Quistis); reserved: 7 Knight (Seifer), 8 Summoner (Edea) |
| 763 | byte | Garden | 1 Balamb (2 Galbadia, 3 Trabia later) |
| 764–799 | | Reserved for cadet state (rank, affinity, week) | |
| 800–899 | | Reserved for the war-state table written by the War Room app | |
