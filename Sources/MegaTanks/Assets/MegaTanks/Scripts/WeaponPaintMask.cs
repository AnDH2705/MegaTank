using UnityEngine;

namespace MegaTanks
{
    // The mask uses the source sprite's complete texture UVs. Black preserves the art,
    // white paints it; grey feathers edges. No source-color selection happens here.
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public sealed class WeaponPaintMask : MonoBehaviour
    {
        public Texture2D mask;
        public Material paintMaterial;
        public Material unpaintedMaterial;
        [Tooltip("Paint shading range in the source art; independent of paint hue.")]
        public Vector2 shadeRange = new Vector2(.1f, .8f);
        SpriteRenderer target;
        Material original;
        MaterialPropertyBlock properties;

        void OnEnable() => Apply();
        void OnValidate() { if (isActiveAndEnabled) Apply(); }
        public void Apply()
        {
            if (target == null) { target = GetComponent<SpriteRenderer>(); original = unpaintedMaterial != null ? unpaintedMaterial : target.sharedMaterial; }
            var tank = GetComponentInParent<TankArtwork>();
            var palette = tank != null ? tank.PaintPalette : null;
            if (mask == null || paintMaterial == null || palette == null)
            { target.sharedMaterial = original; return; }
            target.sharedMaterial = paintMaterial;
            if (properties == null) properties = new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
            properties.SetTexture("_PaintMask", mask);
            properties.SetColor("_PaintShadow", palette.shadow);
            properties.SetColor("_PaintMidtone", palette.midtone);
            properties.SetColor("_PaintHighlight", palette.highlight);
            properties.SetVector("_ShadeRange", new Vector4(shadeRange.x, shadeRange.y, 0, 0));
            target.SetPropertyBlock(properties);
        }
        void OnDisable()
        {
            if (target == null) return;
            target.sharedMaterial = original;
            // Retain unrelated properties owned by other visual systems.
            target.GetPropertyBlock(properties ?? (properties = new MaterialPropertyBlock()));
            properties.SetTexture("_PaintMask", Texture2D.blackTexture);
            target.SetPropertyBlock(properties);
        }
    }
}
