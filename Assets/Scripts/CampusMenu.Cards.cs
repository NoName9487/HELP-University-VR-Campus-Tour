using System.Collections.Generic;
using UnityEngine;

namespace FLH27
{
    public sealed partial class CampusMenu
    {
        // Selection/page memory only; all card geometry uses the saved original flat layout.
        readonly List<CampusCardFocus> cards = new List<CampusCardFocus>();
        readonly Dictionary<string, string> cardChoices = new Dictionary<string, string>();
        CampusCardFocus selectedCard, hoveredCard;
        string CardPageKey => screen == Page.Blocks || screen == Page.Facilities ? screen + "/" + page :
            screen == Page.Floors ? screen + "/" + block?.id + "/" + page : screen + "/" + block?.id + "/" + floor?.id + "/" + page;
        public string HighlightedCard => (hoveredCard != null ? hoveredCard : selectedCard)?.Key;

        static void FitCardText(UnityEngine.UI.Text text, int minimum)
        {
            while (text.fontSize > minimum && text.preferredHeight > text.rectTransform.rect.height)
                --text.fontSize;
        }

        void ClearCardFocus() { cards.Clear(); selectedCard = hoveredCard = null; }
        void RegisterCard(CampusCardFocus focus)
        {
            cards.Add(focus);
            if (cardChoices.TryGetValue(CardPageKey, out string key) && key == focus.Key && focus.Available) selectedCard = focus;
        }
        void FinishCardFocus()
        {
            // On a facility page the main button leads, so the small cards below wait for the pointer.
            if (screen == Page.Facility) selectedCard = null;
            else if (selectedCard == null) selectedCard = cards.Find(c => c.Available);
            RefreshCardFocus(true);
        }
        void RefreshCardFocus(bool immediate = false)
        {
            var active = hoveredCard != null ? hoveredCard : selectedCard;
            foreach (var cardFocus in cards)
                if (cardFocus != null) cardFocus.SetHighlighted(cardFocus == active && cardFocus.Available, immediate);
        }
        public void HoverCard(CampusCardFocus focus, bool hover)
        {
            if (!cards.Contains(focus) || (hover && WelcomeShowing)) return;
            if (hover && focus.Available)
            {
                if (hoveredCard != focus && CardEffectsOn) Feedback.Hover();
                hoveredCard = focus;
            }
            else if (hoveredCard == focus) hoveredCard = null;
            RefreshCardFocus();
        }
        public void RememberCard(CampusCardFocus focus)
        {
            if (!cards.Contains(focus) || !focus.Available) return;
            selectedCard = focus; cardChoices[CardPageKey] = focus.Key; RefreshCardFocus();
        }
    }
}
