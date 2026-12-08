using UnityEngine;
using UnityEngine.UI;
namespace MegaTanks
{
    public sealed class CanvasButtonFeedback : MonoBehaviour
    {
        void OnEnable(){RefreshButtons();}
        public void RefreshButtons() => RegisterControls(transform);

        internal static void RegisterControls(Transform root)
        {
            foreach(var button in root.GetComponentsInChildren<Button>(true))Register(button,true);
        }

        internal static void Register(Button button,bool refresh=false)
        {
            string name=button.name;
            if(name=="Dismiss Backdrop"||name=="Battlefield Pan Surface"||name=="Skill Tooltip")return;
            if(button.TryGetComponent<ButtonClickFeedback>(out var feedback))
            {
                if(refresh)feedback.RefreshGraphics();
            }
            else button.gameObject.AddComponent<ButtonClickFeedback>();
        }
    }
}
