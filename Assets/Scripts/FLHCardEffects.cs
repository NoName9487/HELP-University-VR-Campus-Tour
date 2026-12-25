using UnityEngine;

namespace FLH27
{
    // Optional: a pointed-at card grows slightly around its own centre.
    // Untick "Card Effects" on the viewer object to keep the original still cards.
    public sealed class FLHCardEffects : MonoBehaviour
    {
        const float Growth = .04f;
        CampusMenu menu;
        CampusCardFocus focus;
        RectTransform card;
        Vector2 home;
        float amount;

        public void Initialize(CampusMenu owner, CampusCardFocus target, RectTransform surface)
        {
            menu = owner; focus = target; card = surface; home = surface.anchoredPosition;
        }
        void Update()
        {
            if (card == null) return;
            float next = Mathf.MoveTowards(amount, menu.IsPointedAt(focus) ? 1 : 0, Time.unscaledDeltaTime * 8);
            if (Mathf.Approximately(next, amount)) return;
            amount = next; Apply();
        }
        void Apply()
        {
            float extra = Growth * Mathf.SmoothStep(0, 1, amount);
            card.localScale = new Vector3(1 + extra, 1 + extra, 1);
            // Cards are positioned from their top-left corner, so shift by half the growth.
            card.anchoredPosition = home + new Vector2(-card.sizeDelta.x, card.sizeDelta.y) * (extra * .5f);
        }
        void OnDisable() { if (card != null) { amount = 0; Apply(); } }
    }
}
