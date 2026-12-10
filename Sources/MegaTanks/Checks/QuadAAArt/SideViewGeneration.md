# Quad AA side-view generation

Generated successfully with the built-in image_gen tool using the user's side-view reference and the game's painted tank style reference.

Output: Assets/MegaTanks/Art/Weapons/QuadAAReference/QuadAASideViewGenerated.png

Reference: SideViewReference.png

Approved and installed as the in-game Quad AA artwork and Garage icon. Unity sprite rectangles split the original pixels into the body and four independently recoiling barrels; the source PNG is unchanged. Four muzzle sockets align with the barrel tips. The existing prefab GUID, weapon ID, rarity and gameplay tuning are preserved. The isolated Unity AA audit passed; refreshed Medium and Heavy previews are saved beside these notes.

## Prompt
Create a transparent-background 2D game equipment illustration of a quad anti-air gun mount for our stylized tank game.
Image 1 is the user's new SIDE-VIEW silhouette reference. Use its compact central mount, circular pivot, side housings and long horizontal tubes pointing RIGHT. Treat it as a visual silhouette reference only: omit the drawing's border, lettering and any diagram markings.
Image 2 is the game's existing ART STYLE reference. Match its painted olive drab and cream surfaces, bold dark outlines, warm brass rivets, gently worn edges and softly shaded dark steel. The new attachment must look like it belongs on that tank's roof.
Draw one complete standalone mount in side view, with a slight depth offset that makes all FOUR parallel slim tubes and their four tips visible. Include a compact armored central body, angular shield, circular elevation pivot, boxy side housings and a short mounting foot. Keep the tubes long and narrow rather than the short, wide, perforated MG tips in the existing tank image. Neutral horizontal pose facing right so the game can rotate it to aim.
This is finished cartoon game artwork, not a technical drawing: no dimensions, measurements, labels, annotations, construction details or extra views. No full tank, people, scenery, firing effects or ground shadow. One centered object with generous clear margins on genuine transparent alpha, no checkerboard background. Landscape composition.


Muzzle alignment correction: four dedicated flame-center anchors move the centered MG particle graphic forward by 0.352 local units so its visible base meets each barrel opening. Projectile sockets stay at the tips and follow recoil. Angled four-barrel preview: MuzzleAlignment.png. Isolated AA weapon audit passed.
