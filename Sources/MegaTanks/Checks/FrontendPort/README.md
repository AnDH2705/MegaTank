# Frontend UI port validation

Source: Thai-edit at a31deca6. Target: main based on 464e74aa.
Validated with Unity 2022.3.62f3 on 2026-11-30.

The Home, Crew and Equipment prefabs, bitmap typography, garage panels and supplied frontend artwork are imported from Thai-edit. Runtime adapters retain main's battlefield, full stage catalog, wallet, crew rescue ownership, progression, armor/accessory slots, missile packs and onboarding.

Unity checks passed for existing and fresh player profiles: real EventSystem navigation, all crew roles, inventory categories, equipment leveling with Parts, alternate mortar/missile equipping, heavy-hull switching and restoration, Play, and Return Home. The fresh profile additionally verified main's onboarding starts. Saved wallet, progression, crew, hull and equipment choices were restored after each run. No runtime errors were reported.

Screenshots show Home, Crew, Equipment, armor details and the heavy hull. The final layouts were visually reviewed. Native runtime compilation passed; only existing animation-field naming warnings remain.
