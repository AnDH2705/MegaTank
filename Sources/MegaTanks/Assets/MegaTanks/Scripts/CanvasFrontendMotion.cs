using System.Collections;
using UnityEngine;
namespace MegaTanks
{
    public sealed partial class CanvasGameUI
    {
        Coroutine frontendMotion;
        RectTransform movingFrontend;
        Vector2 frontendOrigin;
        void ResetFrontendMotion()
        {
            if(frontendMotion!=null)StopCoroutine(frontendMotion);frontendMotion=null;
            if(movingFrontend==null)return;
            movingFrontend.anchoredPosition=frontendOrigin;
            var group=movingFrontend.GetComponent<CanvasGroup>();if(group!=null){group.alpha=1;group.blocksRaycasts=group.interactable=true;}movingFrontend=null;
        }
        void AnimateFrontend(UIView view)
        {
            ResetFrontendMotion();movingFrontend=(RectTransform)view.transform;frontendOrigin=movingFrontend.anchoredPosition;
            frontendMotion=StartCoroutine(EnterFrontend());
        }
        IEnumerator EnterFrontend()
        {
            var group=movingFrontend.GetComponent<CanvasGroup>();if(group==null)group=movingFrontend.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=group.interactable=false;
            float time=0;while(time<.36f){float t=Mathf.Clamp01(time/.36f),ease=1-Mathf.Pow(1-t,3);group.alpha=ease;movingFrontend.anchoredPosition=frontendOrigin+Vector2.right*(115.2f*(1-ease));time+=Time.unscaledDeltaTime;yield return null;}
            group.alpha=1;group.blocksRaycasts=group.interactable=true;movingFrontend.anchoredPosition=frontendOrigin;frontendMotion=null;movingFrontend=null;
        }
    }
}
