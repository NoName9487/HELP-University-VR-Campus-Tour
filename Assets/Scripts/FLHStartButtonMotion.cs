using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27
{
    // Start button: gentle breathing, soft rings spreading outwards and an arrow that nudges forward.
    // Untick "Start Button Motion" on the viewer object to keep the button still.
    public sealed class FLHStartButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Beat = 2.4f, Spread = 46;
        FLHViewer viewer;
        RectTransform button, arrow;
        Image[] rings;
        BoxCollider hitbox;
        LineRenderer ray;
        Vector2 buttonHome, buttonSize, arrowHome;
        float time, hover;
        bool mouseOver;

        public void Initialize(FLHViewer owner, RectTransform arrowText, params Image[] halo)
        {
            viewer = owner; arrow = arrowText; rings = halo;
            button = (RectTransform)transform; hitbox = GetComponent<BoxCollider>();
            buttonHome = button.anchoredPosition; buttonSize = button.sizeDelta; arrowHome = arrow.anchoredPosition;
            Apply();
        }
        void Update()
        {
            if (button == null) return;
            float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
            time += step; hover = Mathf.MoveTowards(hover, mouseOver || RayOver() ? 1 : 0, step * 7);
            Apply();
        }
        void Apply()
        {
            // Everything moves around the button's own centre although layout starts at the top-left corner.
            float scale = 1 + .025f * Wave(Beat) + .04f * Mathf.SmoothStep(0, 1, hover);
            button.localScale = new Vector3(scale, scale, 1);
            button.anchoredPosition = buttonHome + new Vector2(-buttonSize.x, buttonSize.y) * ((scale - 1) * .5f);
            arrow.anchoredPosition = arrowHome + new Vector2(7 * Wave(Beat * .5f), 0);
            for (int i = 0; i < rings.Length; ++i)
            {
                float phase = Mathf.Repeat(time / Beat + i / (float)rings.Length, 1), grow = Spread * phase;
                var rt = rings[i].rectTransform;
                rt.sizeDelta = buttonSize + new Vector2(grow, grow);
                rt.anchoredPosition = buttonHome + new Vector2(-grow, grow) * .5f;
                rings[i].pixelsPerUnitMultiplier = 64f / (rt.sizeDelta.y * .5f);
                var color = rings[i].color; color.a = .55f * (1 - phase) * (1 - phase) * Mathf.Clamp01(phase * 8);
                rings[i].color = color;
            }
        }
        float Wave(float seconds) => .5f - .5f * Mathf.Cos(time / seconds * Mathf.PI * 2);
        bool RayOver()
        {
            if (!viewer.IsVR || hitbox == null || !hitbox.enabled || viewer.ControllerRay == null) return false;
            if (ray == null) ray = viewer.ControllerRay.GetComponent<LineRenderer>();
            if (ray == null || !ray.enabled || ray.positionCount < 2) return false;
            Vector3 start = ray.GetPosition(0), reach = ray.GetPosition(1) - start;
            return reach.sqrMagnitude > .0001f && hitbox.Raycast(new Ray(start, reach.normalized), out _, reach.magnitude + .01f);
        }
        public void OnPointerEnter(PointerEventData e) => mouseOver = true;
        public void OnPointerExit(PointerEventData e) => mouseOver = false;
    }
}
