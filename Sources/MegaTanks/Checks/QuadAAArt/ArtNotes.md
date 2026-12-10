# Quad AA reference artwork

## Result
The Quad AA now uses four long, narrow parallel tubes with staggered ends, four compact feed housings, a circular elevation pivot, a low mounting foot and an angular/sloped olive shield. The assembly is neutral-facing right for the game's automatic aiming. The muzzle sockets are aligned with the four tips and the barrels/receivers retain independent recoil.

The weapon's permanent ID, Epic rarity, 12-round burst, ammunition, damage, range and progression were preserved.

## Workflow and provenance
The built-in image-generation tool was tried twice, with the supplied photograph as a structural reference and the game's tank/Twin Autocannon art as style references. Both requests were rejected by the tool's output safety system (category: illicit). No generated image was returned or used. The CLI/API fallback was not used.

The delivered asset is a native Unity composition made from the game's original painted textures, not an AI-generated bitmap. Original source image pixels and import settings were not modified. Small painted regions are reused in native Sprite assets; UV-mapped silhouette meshes provide the angular shield and round mechanical details. Unity renders the complete transparent assembly and inventory icon.

Sources:
- Reference.png — the user's real-world quad AA photograph, copied unchanged.
- Assets/MegaTanks/Art/Weapons/MainVariants/TwinAutocannonAssembly.png — painted steel and olive surfaces.
- Assets/MegaTanks/Art/Tank/parts/05_room_upper_backwall.png — cream edges, painted shading and rivets.
- Assets/MegaTanks/Art/Tank/parts/35_roof_gun_receiver.png — compact feed housings.
- Assets/MegaTanks/Art/Tank/parts/33_roof_gun_mount.png — painted mounting foot.

## Deliverables
- Assets/MegaTanks/Art/Weapons/QuadAAReference/QuadAAAssembly.png — transparent 1024 x 512 assembly.
- Assets/MegaTanks/Art/Weapons/QuadAAReference/QuadAAIcon.png — transparent 512 x 512 inventory icon.
- Assets/MegaTanks/Art/Weapons/QuadAAReference/ — reusable native painted pieces, silhouette meshes and materials.
- Assets/MegaTanks/Prefabs/Weapons/QuadAAGun.prefab — updated in place so saved equipment references remain valid.
- Assets/MegaTanks/Editor/QuadAAArtSetup.cs — reproducible builder, menu: MegaTanks > Art > Rebuild Reference Quad AA Gun.
- QuadAAGun-tank.medium.png and QuadAAGun-tank.heavy.png — inspected Garage previews.
- Result.txt — passing AA integration audit.

The replacement includes its own receiver; the Medium tank's old fixed MG mount/grips/receiver are hidden when this artwork is equipped and restored for other MG artwork.

## Validation
Built and tested in Checks/AAGunsValidation-isolated with Product Name = MegaTanks-AAValidation, which uses a separate player-save location. The build asserts unchanged weapon tuning and ID. The existing AA audit passed native Garage equip/save on both hulls, actual twelve-round firing through four distinct sockets, burst timing, collisions, ammo/pause/resupply, original main-slot retention and all Flak checks.

Unity API references used during implementation:
- [Sprite.OverrideGeometry](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Sprite.OverrideGeometry.html)
- [AssetDatabase.CreateAsset](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AssetDatabase.CreateAsset.html)

## Attempted built-in prompt 1
Use case: stylized-concept / game production sprite atlas.
Create ONE transparent-background, landscape 1536 x 1024 image containing TWO separated sprite parts for the same roof-mounted QUAD ANTI-AIRCRAFT GUN, to be assembled in a 2D side-view tank game.
Input Image 1 is STRUCTURAL REFERENCE ONLY: the real quad AA gun, with four long narrow autocannon tubes, rectangular ammunition feed housings, compact circular elevation pivot and an angular/sloped armor shield. Do not copy the photo, foliage or checkerboard.
Input Image 2 is STYLE REFERENCE: our existing painted olive tank game. Input Image 3 is a close-up STYLE REFERENCE for outlines, highlights and metal. Match bold dark outlines, chunky readable mechanical shapes, painted olive drab armor with cream edge highlights, restrained scratches, dark steel barrels, soft hand-painted shading and warm brass rivets. No photorealism or 3D-render look.
This is a SPRITE PARTS ATLAS, NOT a full assembled weapon illustration. Exactly two isolated parts, arranged in two horizontal rows, with a completely empty transparent band around y=512 so the rows can be imported separately:
TOP HALF (y 0..460): ONLY the compact gun carriage/base and angular forward armor shield, seen from its left side, facing RIGHT. A low round mounting pedestal below a large circular elevation pivot, olive mechanical cradle and sloping shield with cream edge trim, chunky bolts. Include an opening/attachment area at the right side for barrels. Absolutely NO long barrels or muzzle tips in this top part. Fit the part within x=90..760, y=65..440. Keep it compact, not a giant shield wall.
BOTTOM HALF (y 590..950): ONLY ONE long narrow autocannon barrel assembly, pointing perfectly horizontally RIGHT. At its LEFT end, a small olive rectangular breech/feed housing with subtle rivets and a chunky cylindrical receiver; then a long, straight, narrow dark steel tube tapering toward a small realistic bored muzzle. Barrel length about 5 times the height of its feed housing. This single barrel will be duplicated FOUR times by the game; draw exactly ONE barrel in this row, NOT four. Do NOT use the fat perforated machine-gun muzzle from the old game weapon; use the slim long autocannon tubes from the real reference. Place this part from x=100 to x=1440, centered around y=780. All the barrel and housing must be visible with transparent margins.
Both parts share the same side-view style, top-left light, and neutral unrotated orientation. Real transparent alpha everywhere outside the two parts, clean isolated edges, no ground shadow, no background, no grid/checkerboard, no text, no labels, no symbols, no characters, no tank hull, no scenery, no firing effects.

## Attempted built-in prompt 2
Create a stylized 2D VIDEOGAME SPRITE of a fictional quad anti-air gun attachment for our cartoon tank game, on a genuinely transparent background. This is entertainment artwork only, not a real-world technical diagram, blueprint or assembly guide.
Reference image 1 supplies ONLY the broad silhouette: four slim long tubes in a compact cluster, a squat mechanical body with boxy side shapes, a circular pivot, and a sloped angular olive shield. Reference image 2 supplies our GAME ART STYLE and size context. Reference image 3 supplies close-up paint, outlines and shading.
Draw ONE complete weapon attachment viewed from its LEFT SIDE with a tiny three-quarter hint so ALL FOUR tubes are visible, pointing horizontally RIGHT. The four tubes are parallel and clearly separated, with four distinct visible small tips at the right; arrange the two-by-two cluster with subtle offsets so each tip can be recognized in side view. Keep the tubes slender and long, as in reference 1, rather than the four short wide MG tips in reference 2. The body is compact at the left quarter of the silhouette: angular sloping shield, four chunky olive side boxes, simple circular pivot and low mounting foot. No full tank, no trailer, no wheels, no people, no real military markings or symbols.
Match our game's hand-painted cartoon military equipment: olive and cream armor, warm brass rivets, bold black-brown outlines, dark gray tubes with restrained bright steel edge highlights, subtle painted wear, chunky readable forms, warm upper-left light, clean sharp alpha edges. Match the existing tank's art exactly, with no photorealistic texture, no glossy 3D render, no thin technical line drawing. The mount should be less than half the total weapon width and about as tall as the whole four-tube cluster, so it fits a tank roof without a giant shield wall.
Landscape canvas, whole object centered with generous transparent margins, approximate 2.5:1 object silhouette. No backdrop, no checkerboard, no shadow plane, no smoke or firing flashes, no labels, no text, no extra views.
