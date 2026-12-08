# Editing the MegaTanks UI

Open `Assets/MegaTanks/Scenes/MainBattle.unity`. You do not need to enter Play mode.

1. Select **MegaTanks UI Canvas** in the Hierarchy.
2. In its **UICanvasLayout** inspector, choose **Preview screen**, then click **Show in Editor**.
3. Select the desired button, label, image, panel, or bar beneath that screen. Use the Rect tool to move/resize it; edit its RectTransform, Image, Text, or Button in the Inspector.
4. Save the scene to keep scene overrides. Use Unity's **Overrides > Apply** when the change should belong to the prefab itself.

Previewing a screen only changes what is visible in the editor. The game always begins on Home. Use a 1920 × 1080 landscape Game view as the reference. The Canvas safe-area container automatically fits the device; edit the screen contents beneath it.

## Home, Crew and Equipment presentation

These three screen prefabs use the approved `Thai-edit` layouts and artwork. Home retains main’s live battlefield, stage catalog, account EXP and wallet. Crew and Equipment use `CrewBitmapText` with the supplied font atlas, and enter with the source screen slide/fade motion.

Crew uses `CrewHtmlScreen`: its station and candidate references, skill artwork, detail controls and tooltip are editable in the Crew prefab. Availability, rescue ownership, leveling and ascension come from main’s existing crew and progression services.

Equipment uses `EquipmentHtmlScreen` and the `Equipment Design 770x436` container. It preserves main’s MG, cannon, mortar/missile, hull, armor and accessory choices; the second armor/accessory controls follow the selected hull’s slot counts. The tank preview shows the selected hull without equipping it. Equipment levels spend Parts, crew levels spend Pet Food, and star upgrades use the existing fragments. No alternate combat simulator or new save format is included.

The older equipment/crew binding descriptions below apply to the retained legacy layouts. The new screens handle their own detail and roster controls. Run `MegaTanks.Editor.FrontendPortAudit.Run` in an isolated Unity batch project for the navigation, loadout, upgrade and battle-entry check; screenshots and the result are written to `Checks/FrontendPort` by default.

## Prefab locations

Everything is under `Assets/MegaTanks/Prefabs/UI`.

- **MegaTanksCanvas.prefab**: complete Canvas, safe-area container, screen instances, shared templates, and runtime layout settings.
- **Home**, **BattleHUD**, **Equipment**, **Settings**, **Crew**, **Tech**, **LeaveRun**, **Pause**, **Defeat**, **Victory**, **Rewards**, **Shop**, **Service**, **Reveal**, **WaveBreak**, **Route**: independently editable screen prefabs. Double-click to open in Prefab Mode.
- **RewardCard**, **ShopCard**, **ServiceCard**: reusable cards nested into each screen's fixed slots. Move the slot instances to rearrange an offer; edit the card prefab to adjust its internal layout.
- **InventoryItem**: inventory cell, icon, name, selection outline, and equipped badge. Inventory spacing and cell size are controlled by **Equipment > Inventory > Content > Grid Layout Group**. The Content Size Fitter handles scrolling height. The existing sample items show the layout outside Play mode; runtime items come from the inventory catalog.
- **RouteNode**, **RouteConnection**, **RouteTank**: procedural map templates. Edit node icons and labels inside RouteNode. Round spacing, padding, and tank marker offset are exposed on UICanvasLayout. Sample nodes/connections in the Route prefab provide an editor preview; the current run replaces them with its generated map.
- **DamageNumber**: a moving anchor with an editable Label child. Font, size, alignment, and label offset can be changed on that child.
- **EnemyHealthBar**: a world-space Canvas attached above each enemy. Edit its Display children to change the bar and offset. Its component exposes automatic width fitting and enemy-color options; the prefab reference is on the Enemy Data Manager.
- **UIEventSystem**: input system prefab included in the scene.

## Live values and moving displays

### Technology screen

The **Tech** prefab contains `TechTreeScreen`, an authored viewport and scroll bar, a selected-node purchase panel, the account-bonus summary, and inactive `Tech Node Template` / `Tech Connection Template` objects. Edit these templates for repeated visuals; runtime creates only the repeated nodes and connections. The screen's `spacing` and `columns` control the connected path layout. Milestone nodes are larger, gold, and outlined; selecting any node shows its level, prerequisite and Parts requirements. Costs, stat rewards and milestone flags come from `Assets/MegaTanks/Resources/TechTree.asset`.

### Other screens

Gameplay updates ammunition, health, scraps, stats, card data, item icons, selected states, and route availability. Those values will change during a run; positions, sizes, fonts, and other authored layout settings are retained.

Ammo/health bars use Image **Fill Amount**, preserving their authored dimensions. **BattleHUD > Hull Anchor** follows the tank; move or resize its Hull/Empty/Bar children to change the health display. **UICanvasLayout > World UI** exposes its world offset and health/damage colors. The Settings vibration switch has editable **On Position** and **Off Position** anchors.

UIView stores references with stable binding IDs. You can rename or reparent existing controls without breaking their bindings. Keep bound objects/components when changing their appearance; deleting a required control requires updating its binding and behavior. Adding decorative Images or labels needs no code.

Existing artwork skin assets remain the source of state-dependent sprites, such as selected equipment slots and route-node states. Their references are exposed on CanvasGameUI. Import/setup commands do not regenerate the authored layouts.

## Gacha screen

`Assets/MegaTanks/Resources/GachaScreen.prefab` contains the Supplies launcher, full-screen roll panel, equipment/crew tabs, five wishlist slots, ten reward cards, pity and inactive-wishlist notices, live odds, and x1/x10 Gem-cost buttons. Runtime instantiates it beneath the Canvas safe area and attaches its launcher to Home. Its `GachaScreen` references are editable in the prefab Inspector. The screen uses the UI layer (5) for rendering and pointer input.

The Garage shows unlocked equipment and hulls. In the Equipment Supply tab, an **Unlock** button appears when a player has enough matching equipment fragments. Crew fragment unlocks use the Crew screen. Owned items continue to use Ascend for stars. Change layout in the authored prefabs. `MegaTanks > Gacha > Install Screen` regenerates the gacha prefab.

The gacha presentation uses the supplied `Art/Asset/UI/Crew_Case` artwork. The imported runtime assets live in `Assets/MegaTanks/Art/UI/CrewCase`. A successful roll plays the crate-opening FX and shows the actual rewards on the supplied shard frames (one card for x1, ten for x10). **Skip** finishes playback and **Continue** returns to the supply console; neither spends Gems. Gameplay rolls, odds and fragment costs are unchanged. `GachaCaseReveal` on the editable gacha prefab exposes the FX sheets, backdrop, reward cards and reveal controls.
