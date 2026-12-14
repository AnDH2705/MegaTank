# Crew skill artwork

45 generated icons for the 15 playable crew members. Each `<CrewAssetName>-1/2/3.png` corresponds to that member's existing rank 5/10/15 skill in `RankSkills.Description`. Character definitions bind their own three sprites; the crew screen retains the original role icons as a fallback for future unconfigured characters.

Generated with the built-in image generation tool using the equipment skill artwork as style references. Exact prompts and original output paths are recorded in `generation-prompts.json`. No skill effects, stats, unlock thresholds, or costs were changed.

Import: `MegaTanks > UI > Apply Crew Skill Icons`, or `MegaTanks.Editor.CrewSkillIconSetup.ApplyAndCheck` in batch mode. Sprite Single / Full Rect, max 256, no mipmaps, bilinear filtering, uncompressed; original full-resolution artwork is preserved.

`CrewSkillIconAudit` checks all 45 unique references, live switching across all 15 characters, ranks 0/5/10/15, gray/color lock treatment, actual skill descriptions, modal dismissal, and unchanged source stats. It restores the saved player profile afterward.
