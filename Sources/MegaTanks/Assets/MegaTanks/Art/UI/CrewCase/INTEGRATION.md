# Crew Case integration

Artwork source: `Art/Asset/UI/Crew_Case/MegaTankCrewCase.unitypackage` and `military-case.png`.

The gacha screen uses the supplied four 30 fps opening sheets, reward backdrop, fragment backing/frame and diagonal sheen. The military-case atlas supplies the closed-case preview and Home icon. Original package texture metadata is preserved. Demo crew portraits and demo reward quantities are not imported into the playable pool.

`GachaCaseReveal` adapts the package's frame sampling, card flight timing and sheen to actual single or ten-roll rewards under the existing game Canvas. Rewards are committed once before playback. Skip completes the animation; Continue returns to the supply screen. Neither action makes another purchase. Closing the screen cancels playback without changing rewards.
