# Initial AA weapon tuning

Level 1, zero stars, 100% Reload Speed, no crew/accessory/tech bonuses. These are nominal calculations before accuracy, armor, critical hits, travel time and overkill; they are not a playtest balance verdict.

| Weapon | Round damage | Burst rounds | Shot spacing | Effective reload | Full cycle | Nominal single-target DPS | Reserves |
|---|---:|---:|---:|---:|---:|---:|---:|
| MG | 6 | 3 | 0.1 s | 0.625 s | 0.825 s | 21.82 | 150 |
| Epic Quad AA Gun | 6 | 12 | 0.1 s | 0.625 s | 1.725 s | 41.74 | 600 |
| Legendary Flak 88 | 50 | 1 | — | 2 s | 2 s | 25 | 50 |

Quad AA has four times the MG's damage per burst, with a longer firing window and four times the reserves. It retains the MG's per-round damage, accuracy, projectile speed, gravity, range, shot spacing and base reload.

Flak 88 deals 50 damage to its primary aircraft and each other aircraft inside the 2.5-unit full-damage zone; other flyers within 4 units take 25. Ground targets receive no splash. A direct hit against a 60-armor ground target deals 32 before critical or other bonuses, because its extra 70 penetration points leave 18 effective armor. The penetration bonus does not apply to airborne targets.

Next playtest: compare clustered aircraft, widely spaced flyers, evasive fast aircraft and armored ground vehicles at equal levels/stars. Watch Quad burst overkill and reserve consumption, and whether Flak's proximity explosions and slow cadence feel reliable.

Verification: AAWeaponAudit, the existing six-family WeaponSkillsAudit, and GachaAudit.ValidateModels passed in a project with separate player saves. A prior stalled audit was stopped with user approval; its temporary account/crew settings may remain in the local production playtest save.
