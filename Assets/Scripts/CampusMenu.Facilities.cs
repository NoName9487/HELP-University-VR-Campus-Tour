using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Facilities menu of the polished look: one wide photo of the chosen facility, and a small photo of each one below.
    public sealed partial class CampusMenu
    {
        void ProFacilityTiles()
        {
            const float left = 64, width = 1152, gap = 12, top = 480, h = 98;
            int first = page * 8, count = Mathf.Min(Catalog.facilities.Length - first, 8);
            if (count <= 0) return;
            float w = (width + gap) / 8 - gap, start = left + (width - count * (w + gap) + gap) * .5f;
            var stage = R("Facility photo", content, left, 164, width, 300);
            var marks = new Image[count]; int shown = -1;
            for (int i = 0; i < count; ++i)
            {
                int index = i;
                marks[i] = ProFacilityPick(Catalog.facilities[first + i], start + i * (w + gap), top, w, h, () => Show(index));
            }
            int chosen = cardChoices.TryGetValue(CardPageKey, out string name) ? Array.FindIndex(Catalog.facilities, first, count, item => item.name == name) - first : 0;
            Show(Mathf.Max(0, chosen));

            void Show(int index)
            {
                if (index == shown) return;
                shown = index;
                for (int i = 0; i < count; ++i) marks[i].enabled = i == index;
                var previous = stage.childCount > 0 ? stage.GetChild(stage.childCount - 1).gameObject : null;
                var next = ProFacilityHero(Catalog.facilities[first + index], stage, width, 300);
                next.gameObject.AddComponent<FLHPhotoChange>().Begin(previous);
                foreach (var box in next.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
            }
        }
        // Wide photo with the words, the tour button and the location on its left side.
        RectTransform ProFacilityHero(CampusFacility item, Transform stage, float w, float h)
        {
            const float corner = 24, left = 40, photo = 880;
            var tour = FacilityTour(item);
            var root = R("Photo - " + item.id, stage, 0, 0, w, h);
            ProImage("Shadow", root, -24, -12, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
            var body = ProImage("Facility panel", root, 0, 0, w, h, proRound, ProCardColor, 36 / corner).transform;
            var picture = ProRounded(body, photo, h, 0, corner, corner, 0); picture.SetSideFade(90, 470);
            picture.rectTransform.anchoredPosition = new Vector2(w - photo, 0);
            ProPicture(picture, item.art, ProFacilityPhoto(item, tour), photo / h, item.photoFocus);

            float tagWidth = tour != null ? 96 : 136;
            var tag = ProImage("Tour status", body, left, 34, tagWidth, 28, proPill, tour != null ? ProBlue : ProPillColor, 64f / 13.8f);
            T(tour != null ? "360° tour" : "Campus facility", tag.transform, 0, 0, tagWidth, 28, 14, ink, true, TextAnchor.MiddleCenter);
            var name = ProTitle(item.name, body, left, 78, 480, 58, 46, ink); name.name = "Facility name";
            while (name.fontSize > 26 && name.preferredWidth > 480) --name.fontSize;
            T(item.description, body, left, 140, 480, 30, 21, ProCyan, true).name = "Facility line";
            float next = left;
            if (tour != null)
            {
                Btn("Enter tour  →", body, next, 204, 210, 56, () => { if (CardEffectsOn) Feedback.Select(); EnterFacility(tour); }, 19).image.color = ProBlue;
                next += 226;
            }
            // Plain words, not a button. Left out until the place is known.
            string where = !string.IsNullOrEmpty(item.location) ? item.location : ProWhere(tour);
            if (!string.IsNullOrEmpty(where))
            {
                next += tour != null ? 8 : 0;
                T("LOCATION", body, next, 209, 240, 20, 13, ProCyan, true).name = "Location label";
                var place = T(where, body, next, 230, 300, 28, 19, ink, true); place.name = "Facility location";
            }
            ProImage("Panel edge", root, 0, 0, w, h, proRing, new Color(.6f, .8f, 1, .09f), 36 / corner);
            return root;
        }
        // Small photo card. Returns the outline that marks the chosen one.
        Image ProFacilityPick(CampusFacility item, float x, float y, float w, float h, UnityEngine.Events.UnityAction clicked)
        {
            const float corner = 16;
            var root = R("Card - " + item.name, content, x, y, w, h);
            ProImage("Shadow", root, -16, -8, w + 32, h + 30, proShadow, new Color(0, .01f, .03f, .7f));
            var body = ProImage(item.name, root, 0, 0, w, h, proRound, ProCardColor, 36 / corner); var rt = body.rectTransform;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body;
            var picture = ProRounded(rt, w, h, corner, corner, corner, corner); picture.SetFade(h * .2f, h * .62f);
            ProPicture(picture, item.art, ProFacilityPhoto(item, FacilityTour(item)), w / h, item.photoFocus);
            var name = T(item.name, rt, 4, h - 32, w - 8, 26, 15, ink, true, TextAnchor.MiddleCenter); name.name = "Small name";
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (name.fontSize > 11 && name.preferredWidth > w - 12) --name.fontSize;
            var mark = ProImage("Chosen", root, -3, -3, w + 6, h + 6, proRing, ProCyan, 36 / (corner + 3));
            ProFinish(root, rt, button, item.name, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 36 / corner), null, null, clicked);
            return mark;
        }
    }

    // Fades a new wide photo in over the previous one, then removes the previous one.
    public sealed class FLHPhotoChange : MonoBehaviour
    {
        CanvasGroup group;
        GameObject previous;
        public void Begin(GameObject old)
        {
            if (old == null) { enabled = false; return; }
            previous = old; group = gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            foreach (var box in old.GetComponentsInChildren<BoxCollider>(true)) box.enabled = false;
            foreach (var button in old.GetComponentsInChildren<Button>(true)) button.enabled = false;
        }
        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) * 5);
            if (group.alpha < 1) return;
            if (previous != null) Destroy(previous);
            enabled = false;
        }
    }
}
