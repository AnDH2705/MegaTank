using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    public sealed class CanvasButtonFeedback : MonoBehaviour
    {
        float next;
        void OnEnable(){RefreshButtons();}
        void LateUpdate(){if(Time.unscaledTime>=next)RefreshButtons();}
        public void RefreshButtons()
        {
            next=Time.unscaledTime+.5f;
            foreach(var button in GetComponentsInChildren<Button>(true))
            {
                string name=button.name;
                if(name=="Dismiss Backdrop"||name=="Battlefield Pan Surface"||name=="Skill Tooltip")continue;
                var feedback=button.GetComponent<ButtonClickFeedback>()??button.gameObject.AddComponent<ButtonClickFeedback>();
                feedback.RefreshGraphics();
            }
        }
    }
}
