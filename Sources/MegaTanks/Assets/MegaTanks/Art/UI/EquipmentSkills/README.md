# Equipment skill artwork

81 generated square icons cover 12 weapons, 7 armors, and 8 accessories. Each item owns three sprites through `EquipmentDefinition.skillIcons`, displayed by the equipment screen in slot order.

For items with rank skills, suffixes `-1`, `-2`, and `-3` correspond to ranks 5, 10, and 15. Their subjects follow the existing effects in `WeaponSkills` and `RankSkills`; no skill formulas or unlock thresholds were changed. Incendiary Rocket Launcher and Thunderstorm Launcher currently have no rank skill family, so their three icons represent their existing item information, level upgrade, and ascension actions instead.

The images use the existing cannon skill artwork as style references. They have opaque painted backgrounds, no embedded UI frames or text, and are imported as Full Rect sprites, bilinear, without mipmaps, with a maximum runtime size of 256 pixels. The original generated PNGs remain at their source resolution.

Locked icons retain the screen's existing grayscale material. Unlocked icons display in color. UI button bindings and tooltip descriptions remain unchanged.

Reapply imports and bindings with **MegaTanks → UI → Apply Equipment Skill Icons**. Run `MegaTanks.Editor.EquipmentSkillIconSetup.ApplyAndCheck` for the item coverage and UI callback audit.

`generation-prompts.json` records every final prompt, source output, item, and slot. All artwork was generated using the built-in `image_gen` tool.
