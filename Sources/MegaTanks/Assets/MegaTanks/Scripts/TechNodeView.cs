using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed class TechNodeView : MonoBehaviour
    {
        public Button button;
        public Image border, face;
        public Text reward, level, state, milestone;
        public Outline glow;
        public void Refresh(TechNode node, bool unlocked, bool available, bool selected)
        {
            Color gold = new Color(1, .77f, .24f), cyan = new Color(.3f, .87f, 1);
            border.color = selected ? Color.white : node.milestone ? gold : unlocked ? cyan : available ? new Color(.4f, .9f, .55f) : new Color(.27f, .34f, .41f);
            face.color = unlocked ? new Color(.07f, .25f, .29f) : node.milestone ? new Color(.25f, .18f, .08f) : new Color(.075f, .11f, .16f);
            reward.text = node.Reward; reward.color = node.milestone ? gold : Color.white;
            level.text = "LV " + node.requiredLevel;
            state.text = unlocked ? "UNLOCKED" : available ? "AVAILABLE" : "LOCKED";
            state.color = unlocked ? cyan : available ? new Color(.4f, .95f, .6f) : new Color(.65f, .7f, .76f);
            milestone.gameObject.SetActive(node.milestone);
            glow.enabled = node.milestone; glow.effectColor = new Color(1, .6f, .05f, .4f);
        }
    }
}
