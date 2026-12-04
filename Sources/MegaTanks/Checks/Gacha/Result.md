# Offline gacha validation

PASS — Unity 2022.3.62f3, 2026-12-04.

Source design: https://docs.google.com/document/d/1VNyf60VxJEppPQkvM6ifxlQqE7r5ARN9k6YigPIaX4Y/edit
User overrides: fully offline device-side rolls; all current equipment/crew Rare; reroll empty pools; 20 matching fragments unlock a still-locked unit.

- 200,000 seeded base draws matched 40/33/10/8/7/2 within 0.4 percentage points. Observed counts: 79,714 / 66,342 / 19,892 / 15,968 / 14,040 / 4,044.
- Shared rules: 20,039 assertions passed, including unit/Legendary pity priority, fragment counters, wishlist miss/hit/guarantee behavior, banner invalidation and carry-over, and 10,000 Rare-only rolls without unavailable outcomes or hangs.
- Unity models: all 14 equipment entries and five crew members are Rare and included. Single/multi costs, in-batch duplicates, independent pools, reloading ownership/materials/pity, 20-fragment unlocks for all rarities, preservation of fragments on already-owned units, precommit failure without spending, and idempotent interrupted-save recovery passed.
- A multi-roll matched ten sequential singles with identical RNG, including rewards, duplicates and counter snapshots; only its discounted cost differed.
- Play-mode pointer tests: Supplies launcher, equipment x10, crew tab, crew x1, Back, equipment fragment unlock, and crew fragment unlock passed without runtime errors.
- Final screenshots inspected: equipment.png and crew.png. All temporary test units existed only in memory and were destroyed in finally blocks. Player saves were restored by the audit scope.

Commands from the Unity project root:

```
dotnet run --project Checks/GachaRules/GachaRules.csproj
Unity.exe -batchmode -projectPath Checks/UpgradePreviewProject -executeMethod MegaTanks.Editor.GachaAudit.Run -logFile Checks/gacha-audit.log
```

The existing audit project shares the source Assets directory; it provides a separate Unity Library and editor session. Generated screen assets are intentional output. The full ignored audit log is Checks/gacha-audit.log.
