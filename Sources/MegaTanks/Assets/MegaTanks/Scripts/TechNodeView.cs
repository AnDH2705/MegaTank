using UnityEngine;
using UnityEngine.UI;

namespace MegaTanks
{
    public sealed class TechNodeView : MonoBehaviour
    {
        public Button button;
        public Image border, icon, check;
        public TechMetalPlate selection;
        public TechLockBadge padlock;
        public Material lockedMaterial;
        public void Refresh(TechNode node, bool unlocked, bool available, bool selected, bool levelLocked)
        {
            bool specialist=node.stat!=TechStat.HitPoints&&node.stat!=TechStat.Damage;
            float art=specialist?190:140;
            var hitbox=(RectTransform)transform;
            hitbox.sizeDelta=Vector2.one*(art-12);
            float left=-6,top=-6;
            icon.rectTransform.anchoredPosition=new Vector2(left,-top);icon.rectTransform.sizeDelta=new Vector2(art,art);
            selection.rectTransform.anchoredPosition=new Vector2(left+2,-top-2);selection.rectTransform.sizeDelta=new Vector2(art-4,art-4);
            selection.gameObject.SetActive(selected||available);
            icon.color=Color.white;icon.material=unlocked||available||selected?null:lockedMaterial;
            check.gameObject.SetActive(unlocked);
            // The padlock represents the account-level gate only; other requirements live in the details panel.
            padlock.gameObject.SetActive(!unlocked&&levelLocked);
            check.rectTransform.anchoredPosition=new Vector2(left+art-35,-top-art+43);
            padlock.rectTransform.anchoredPosition=new Vector2(left+art-35,-top-art+43);
        }
    }
}
