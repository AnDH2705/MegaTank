using UnityEngine;

namespace MegaTanks
{
    [CreateAssetMenu(menuName = "MegaTanks/Art/Tank Paint Palette")]
    public sealed class TankPaintPalette : ScriptableObject
    {
        public Color shadow = new Color(.13f, .17f, .06f);
        public Color midtone = new Color(.43f, .47f, .23f);
        public Color highlight = new Color(.91f, .91f, .59f);
    }
}
