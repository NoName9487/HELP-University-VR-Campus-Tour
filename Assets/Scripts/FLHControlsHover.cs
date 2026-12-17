using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27
{
    // Visual feedback only. The existing ray/trigger selection and bindings are unchanged.
    public sealed class FLHControlsHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        FLHViewer viewer;
        Button button;
        FLHGlassCard surface;
        BoxCollider hitbox;
        LineRenderer ray;
        bool mouseHover, selected;
        float focus;
        public void Initialize(FLHViewer owner, Button target)
        { viewer=owner; button=target; surface=GetComponent<FLHGlassCard>(); hitbox=GetComponent<BoxCollider>(); }
        void LateUpdate()
        {
            bool vrHover=false;
            if (viewer != null && viewer.IsVR && hitbox != null && hitbox.enabled)
            {
                if (ray == null && viewer.ControllerRay != null) ray=viewer.ControllerRay.GetComponent<LineRenderer>();
                if (ray != null && ray.enabled && ray.positionCount>=2)
                {
                    Vector3 start=ray.GetPosition(0), delta=ray.GetPosition(1)-start;
                    if (delta.sqrMagnitude>.0001f) vrHover=hitbox.Raycast(new Ray(start,delta.normalized),out _,delta.magnitude+.002f);
                }
            }
            float target=button != null && button.IsInteractable() && (vrHover || mouseHover || (!viewer.IsVR && selected)) ? 1 : 0;
            focus=Mathf.MoveTowards(focus,target,Time.unscaledDeltaTime*7);
            if (surface != null) surface.SetFocus(focus);
        }
        public void OnPointerEnter(PointerEventData e) => mouseHover=true;
        public void OnPointerExit(PointerEventData e) => mouseHover=false;
        public void OnSelect(BaseEventData e) => selected=true;
        public void OnDeselect(BaseEventData e) => selected=false;
        void OnDisable() { mouseHover=selected=false; focus=0; if(surface!=null)surface.SetFocus(0); }
    }
}
