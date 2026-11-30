MEGATANK / SUPPLY CRATE

Target editor
Unity 2022.3.62f3 LTS with Unity UI (com.unity.ugui).

Import and preview
1. Import MegaTankCrewCase.unitypackage with Assets > Import Package > Custom Package.
2. Open Assets/MegaTankCrewCase/Demo/CrewCaseDemo.unity and press Play.
3. Select OPEN AGAIN to replay the sequence.

Use in another scene
Drag Assets/MegaTankCrewCase/CrewCase.prefab into the scene hierarchy as a root object.
The prefab creates its own overlay canvas and fits the 1280 x 720 stage to the screen.
Play On Enable starts the sequence immediately. Disable it to trigger Play() from
a button or a game script. Show Replay controls the demo button. Close() hides the
overlay and restores access to the underlying UI. On Finished fires once per playback.
If you disable Show Replay, wire On Finished to your results flow or call Close()
from your own UI. The component presents rewards already granted by the game.

To open directly in code, assign the component from the scene instance:

    using MegaTank.CrewCase;
    using UnityEngine;

    public class SupplyDrop : MonoBehaviour
    {
        public CrewCasePlayer player;
        public Sprite portrait;
        public Sprite roleIcon;

        public void ShowDrop()
        {
            player.Play(new[] {
                new CrewCasePlayer.Reward {
                    portrait = portrait, roleIcon = roleIcon, quantity = 5
                }
            });
        }
    }

Rewards
The Inspector accepts one to three entries. Supply a portrait sprite with a transparent
background, an optional white role icon, and the actual quantity. Compact Portrait
scales the artwork down for a standalone shard or item. The demo uses Scout x5,
Chonk x3, and Universal x8. The runtime uses unscaled time.

Standalone frame
Art/ShardFrame.png is 384 x 384 RGBA. The center is transparent. For a 192 x 192 UI
tile, place a 172 x 172 portrait window below the frame. Place the role icon above
the frame at (72, -73) and the count at (0, -101), relative to the tile center.

FX
FX/Opening0 through Opening3 contain the crate, spiral, silhouette and flash sampled
at 30 fps, 640 x 360 per frame. Each sheet contains 15 frames in row order.
The clean result backdrop takes over at two seconds. Card movement, count, diagonal
sheen, heading and replay are drawn separately by Unity UI. No browser or video
decoder is required. To change the spiral geometry itself, edit the source web scene
and rebake the sheets. To change rewards, edit the prefab or call Play(Reward[]).
