using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Block, floor and place pages of the polished look: a curved wall of cards with the large one
    // in the middle, and round buttons underneath that slide to the next card. With three or more cards it goes round.
    public sealed partial class CampusMenu
    {
        sealed class SliderCard { public string name, words, photo, action, badge; public int art; public Action open; }

        void ProBlockSlider() => ProSlider(Array.ConvertAll(Catalog.blocks, item => new SliderCard
        {
            name = item.name, words = item.description, art = item.art, action = "View floors  →", open = () => ChooseBlock(item.id)
        }));
        void ProFloorSlider(CampusFloor[] floors) => ProSlider(Array.ConvertAll(floors, item =>
        {
            var places = Array.FindAll(item.locations ?? Array.Empty<CampusLocation>(), place => !string.IsNullOrEmpty(place.video));
            // A floor without its own picture shows its first place, so the cards do not all look the same.
            return new SliderCard
            {
                name = item.name, words = item.description, art = block.art, action = "Choose floor  →", open = () => OpenFloor(item),
                photo = !string.IsNullOrEmpty(item.thumbnail) ? item.thumbnail : places.Length > 0 ? places[0].thumbnail : null,
                badge = places.Length + (places.Length == 1 ? " place" : " places")
            };
        }));
        void ProPlaceSlider(CampusLocation[] places) => ProSlider(Array.ConvertAll(places, item => new SliderCard
        {
            name = item.name, words = item.kind + "\n360° recorded tour", art = item.art, photo = item.thumbnail, action = "Enter tour  →", open = () => ChooseLocation(item.id)
        }));

        void ProSlider(SliderCard[] items)
        {
            const float w = 380, h = 346, corner = 24, photo = 226;
            if (items.Length == 0) return;
            int start = cardChoices.TryGetValue(CardPageKey, out string chosen) ? Mathf.Max(0, Array.FindIndex(items, item => item.name == chosen)) : 0;
            var slider = R("Card slider", content, 0, 0, 1280, 720).gameObject.AddComponent<FLHBlockSlider>();
            var focuses = new CampusCardFocus[items.Length];

            for (int i = 0; i < items.Length; ++i)
            {
                var item = items[i]; int index = i;
                var holder = R("Slide - " + item.name, slider.transform, 0, 0, w, h); holder.pivot = new Vector2(.5f, .5f);
                var plate = ProImage("Wall panel", holder, -22, -64, w + 44, h + 86, proRound, FLHStyle.Night, 36 / 30f);
                var name = ProTitle(item.name, holder, -50, -50, w + 100, 44, 32, ink, TextAnchor.MiddleCenter); name.name = "Card name";
                name.horizontalOverflow = HorizontalWrapMode.Overflow; // Stays whole at every window size.
                while (name.fontSize > 20 && name.preferredWidth > w + 10) --name.fontSize;
                var root = R("Card - " + item.name, holder, 0, 0, w, h);
                ProImage("Shadow", root, -24, -14, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
                var body = ProImage(item.name, root, 0, 0, w, h, proRound, ProCardColor, 36 / corner); var rt = body.rectTransform;
                var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body;
                button.navigation = new Navigation { mode = Navigation.Mode.None }; // The arrow keys move the slider instead.
                var picture = ProRounded(rt, w, h, corner, corner, corner, corner); picture.SetFade(h - photo, h - photo + 70);
                ProPicture(picture, item.art, item.photo, w / photo);
                // The photo fills the top part only; the rest of the picture area is clear.
                var area = picture.uvRect; area.y -= area.height * (h - photo) / photo; area.height *= h / photo; picture.uvRect = area;

                var details = R("Details", rt, 0, 0, w, h).gameObject.AddComponent<CanvasGroup>();
                var words = T(item.words, details.transform, 24, 226, w - 48, 50, 17, ProSoft, false, TextAnchor.MiddleCenter);
                words.lineSpacing = 1.05f; FitCardText(words, 13);
                var pill = ProImage("Card action", details.transform, 24, 284, w - 48, 44, proPill, ProPillColor, 64f / 21.6f);
                T(item.action, pill.transform, 0, 0, w - 48, 44, 17, ink, true, TextAnchor.MiddleCenter);
                // Smaller side cards are all photo.
                var cover = ProRounded(rt, w, h, corner, corner, corner, corner); cover.name = "Side photo"; ProPicture(cover, item.art, item.photo, w / h);
                if (item.badge != null)
                {
                    var tag = ProImage("Place count", details.transform, w - 106, 14, 92, 30, proPill, new Color32(6, 15, 33, 250), 64f / 14.8f);
                    T(item.badge, tag.transform, 0, 0, 92, 30, 14, ink, true, TextAnchor.MiddleCenter);
                }
                var dim = ProImage("Side shade", rt, 0, 0, w, h, proRound, FLHStyle.Night, 36 / corner);
                ProFinish(root, rt, button, item.name, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 36 / corner), pill, null,
                    () => { if (!slider.BringToMiddle(index)) item.open(); });
                focuses[i] = rt.GetComponent<CampusCardFocus>();
                slider.Add(holder, holder.gameObject.AddComponent<CanvasGroup>(), details, cover, dim, plate);
            }

            var dots = new Image[items.Length];
            for (int i = 0; items.Length > 1 && i < items.Length; ++i)
                dots[i] = ProImage("Slider dot", slider.transform, 640 - items.Length * 10 + i * 20 + 5, 565, 10, 10, proPill, Color.white, 64f / 4.9f);
            Button before = null, after = null;
            if (items.Length > 1)
            {
                before = SliderArrow("‹", 640 - 268 - 27, () => slider.Move(-1)); after = SliderArrow("›", 640 + 268 - 27, () => slider.Move(1));
            }
            slider.Begin(start, middle =>
            {
                RememberCard(focuses[middle]);
                if (before != null) { before.gameObject.SetActive(slider.CanMove(-1)); after.gameObject.SetActive(slider.CanMove(1)); }
                for (int i = 0; i < dots.Length; ++i) if (dots[i] != null) dots[i].color = i == middle ? ProCyan : new Color(.6f, .8f, 1, .16f);
            }, () => IsOpen && !WelcomeShowing, () => viewer.IsVR, () => { if (CardEffectsOn) Feedback.Select(); });

            Button SliderArrow(string sign, float x, Action move)
            {
                const float size = 54, middleY = 558;
                var button = Btn(sign, slider.transform, x, middleY - size * .5f, size, size, () => { if (CardEffectsOn) Feedback.Select(); move(); }, 32);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.GetComponentInChildren<Text>().rectTransform.anchoredPosition = new Vector2(0, 3); // Sits in the optical middle.
                ProImage("Button edge", button.transform, 0, 0, size, size, proPillRing, new Color(.6f, .8f, 1, .2f), 64f / 26.4f);
                return button;
            }
        }
    }
}