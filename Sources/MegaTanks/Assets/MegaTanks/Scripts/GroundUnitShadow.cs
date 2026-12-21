using UnityEngine;

namespace MegaTanks
{
    // A shared soft disc, flattened onto the road rather than rotated with the artwork.
    [DefaultExecutionOrder(250)]
    public sealed class GroundUnitShadow : MonoBehaviour
    {
        static Sprite disc;
        SpriteRenderer shadow;
        Collider2D footprint;
        CommandoUnit crew;
        float width, groundOffset;

        public static void Attach(GameObject owner, Collider2D footprint, float width, CommandoUnit crew = null)
        {
            var effect = owner.GetComponent<GroundUnitShadow>() ?? owner.AddComponent<GroundUnitShadow>();
            effect.footprint = footprint;
            effect.width = Mathf.Max(.5f, width);
            effect.crew = crew;
            effect.groundOffset = owner.GetComponent<TankArtwork>() != null || owner.GetComponent<BossTank>() != null
                ? .17f : .015f;
            if (effect.shadow == null)
            {
                var obj = new GameObject("Ground shadow");
                obj.layer = owner.layer;
                obj.transform.SetParent(owner.transform, false);
                effect.shadow = obj.AddComponent<SpriteRenderer>();
                effect.shadow.sprite = Disc;
                effect.shadow.sortingOrder = -100;
                effect.shadow.color = new Color(.06f, .045f, .035f, .52f);
            }
            effect.LateUpdate();
        }

        void LateUpdate()
        {
            if (shadow == null) return;
            shadow.enabled = crew == null || crew.HasGroundShadow;
            if (!shadow.enabled) return;
            float x = footprint != null ? footprint.bounds.center.x : transform.position.x;
            shadow.transform.SetPositionAndRotation(new Vector3(x, BattleGame.GroundHeight + groundOffset, transform.position.z), Quaternion.identity);
            // Cancel parent scaling, including mirrored boss tanks.
            Vector3 scale = transform.lossyScale;
            shadow.transform.localScale = new Vector3(width * 1.12f / scale.x,
                Mathf.Clamp(width * .24f, .22f, .65f) / scale.y, 1);
        }

        static Sprite Disc
        {
            get
            {
                if (disc != null) return disc;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "Shared soft ground shadow";
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float radius = (new Vector2(x + .5f, y + .5f) / size * 2 - Vector2.one).magnitude;
                        float alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, 1, radius));
                        pixels[y * size + x] = new Color(1, 1, 1, alpha);
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                disc = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
                disc.name = "Soft round ground shadow";
                return disc;
            }
        }
    }
}
