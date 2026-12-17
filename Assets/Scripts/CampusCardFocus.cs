using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27
{
    public sealed class CampusCardFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
    {
        public string Key { get; private set; }
        public bool Available => button != null && button.interactable;
        public bool Highlighted { get; private set; }
        public RectTransform Pose { get; private set; }
        public Image Surface { get; private set; }
        CampusMenu menu;
        Button button;
        float amount;

        public void Initialize(CampusMenu owner, string key, Button target, RectTransform pose, Image surface)
        {
            menu=owner; Key=key; button=target; Pose=pose; Surface=surface;
            Apply();
        }
        public void SetHighlighted(bool highlighted, bool immediate = false)
        {
            Highlighted = highlighted;
            if (immediate) { amount = highlighted ? 1 : 0; Apply(); }
        }
        void Update()
        {
            float next = Mathf.MoveTowards(amount, Highlighted ? 1 : 0, Time.unscaledDeltaTime*8);
            if (Mathf.Approximately(next, amount)) return;
            amount = next; Apply();
        }
        void Apply()
        {
            if (Surface == null || Pose == null) return;
            Surface.color=Color.Lerp(new Color(.15f,.55f,.8f,.45f),new Color(.15f,.7f,1,.98f),amount);
        }
        public void SetHover(bool hover) { if (menu != null) menu.HoverCard(this, hover); }
        public void OnPointerEnter(PointerEventData e) => SetHover(true);
        public void OnPointerExit(PointerEventData e) => SetHover(false);
        public void OnSelect(BaseEventData e) { if (menu != null) menu.RememberCard(this); }
        void OnDisable() => SetHover(false);
    }
}
