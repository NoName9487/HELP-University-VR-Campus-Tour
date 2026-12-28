using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Optional polished look. Untick "Professional Look" on the viewer object to return to the original design.
    // Only fonts, colours, spacing and card artwork change: every page, button and action is shared with the original.
    // The project renders in linear colour, so see-through values here are higher than they look on screen.
    public sealed partial class CampusMenu
    {
        static readonly Color ProCardColor = FLHStyle.Card;
        static readonly Color ProPillColor = FLHStyle.Pill;
        static readonly Color ProBlue = FLHStyle.Blue;
        static readonly Color ProCyan = FLHStyle.Cyan;
        static readonly Color ProMuted = FLHStyle.Muted;
        static readonly Color ProSoft = FLHStyle.Soft;

        bool pro;
        Font proRegular, proSemi, proTitle;
        Sprite proRound, proRing, proPill, proPillRing, proShadow, proWash, proFade, proGlow, proVeil;
        RectTransform proShade;
        GameObject proHint;
        RectTransform proHeadingPlate;
        static readonly Color ProLabelColor = new Color32(13, 28, 50, 236);
        readonly List<Action> proUndo = new List<Action>();

        // Checked on every page, so the switch and the project's own tests always get the right design.
        void ApplyLook()
        {
            bool wanted = viewer.professionalLook && !TestRunning;
            if (wanted == pro) return;
            if (!wanted)
            {
                for (int i = proUndo.Count - 1; i >= 0; --i) proUndo[i]();
                proUndo.Clear(); pro = false; return;
            }
            LoadProArt(); pro = true;

            bool clear = viewer.menuBackground == MenuBackground.RealRoom;
            if (clear)
            {
                var plate = ProImage("Heading label", shell, 340, 42, 600, 122, proRound, ProLabelColor, 1.6f);
                plate.transform.SetSiblingIndex(1); proHeadingPlate = plate.rectTransform;
                var hintPlate = ProImage("Hint label", shell, 340, 583, 600, 34, proPill, ProLabelColor, 64f / 17);
                hintPlate.transform.SetSiblingIndex(1); proHint = hintPlate.gameObject;
                proUndo.Add(() => { Destroy(proHeadingPlate.gameObject); proHeadingPlate = null; Destroy(proHint); proHint = null; });
            }
            bool desk = viewer.menuBackground == MenuBackground.ReceptionPhoto;
            if (!clear)
            {
                // The frame trims the photo to the menu, so no bright strip hangs below it in the headset.
                var frame = R("Menu photo frame", Canvas.transform, 0, 0, 0, 0); frame.SetSiblingIndex(0);
                frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one; frame.offsetMin = frame.offsetMax = Vector2.zero;
                frame.gameObject.AddComponent<RectMask2D>();
                ProBackdrop(frame, "Menu photo", desk ? "Campus/MenuReception" : "Campus/WelcomeCampus", 0);
                proUndo.Add(() => Destroy(frame.gameObject));
            }
            if (desk)
            {
                // Keeps the hint line clear of the sign on the reception desk.
                var hint = ProImage("Hint shadow", shell, 90, 556, 1100, 86, proGlow, new Color32(6, 15, 33, 255));
                hint.transform.SetSiblingIndex(1);
                proHint = hint.gameObject; proUndo.Add(() => { Destroy(proHint); proHint = null; });
            }

            var shade = shell.Find("Readable background").GetComponent<Image>();
            ProPaint(shade, proWash, clear ? Color.clear : FLHStyle.Night, 1);
            // Always shows the whole menu, whatever the shape of the window.
            var scaler = Canvas.GetComponent<CanvasScaler>(); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            proUndo.Add(() => scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight);
            ProPlace(shade.rectTransform, 0, 0, 1280, 720); proShade = shade.rectTransform; ProFitShade();
            // Two lighter layers give the same darkness as one heavy layer, without visible stripes.
            var second = ProImage("Readable background - second layer", shade.transform, 0, 0, 0, 0, proWash, shade.color);
            second.rectTransform.anchorMin = Vector2.zero; second.rectTransform.anchorMax = Vector2.one;
            second.rectTransform.anchoredPosition = Vector2.zero;
            var secondObject = second.gameObject; proUndo.Add(() => Destroy(secondObject));

            var brand = (RectTransform)shell.Find("Brand"); ProPlace(brand, 40, 30, 158, 84);
            var logo = brand.Find("HELP University logo") as RectTransform;
            if (logo != null) { float height = 142f * logo.sizeDelta.y / logo.sizeDelta.x; ProPlace(logo, 8, (84 - height) * .5f, 142, height); }

            foreach (var text in shell.GetComponentsInChildren<Text>(true))
            {
                if (text.transform.IsChildOf(content)) continue;
                bool strong = text.fontStyle == FontStyle.Bold || text.GetComponentInParent<Button>(true) != null;
                ProFont(text, strong ? proSemi : proRegular, text.fontSize, text.color);
            }
            ProFont(heading, proTitle, 38, ink); ProPlace(heading.rectTransform, 255, 50, 770, 54);
            ProFont(subtitle, proRegular, 18, ProSoft); ProPlace(subtitle.rectTransform, 245, 106, 790, 28);
            ProPlace((RectTransform)shell.Find("Red underline"), 606, 146, 40, 3);
            ProPlace((RectTransform)shell.Find("Blue underline"), 646, 146, 28, 3);

            ProPaint(navigation.GetComponent<Image>(), proPill, FLHStyle.Card, 64f / 30.4f);
            foreach (var top in new[] { controlsTopButton, controlsTopBack })
            {
                var surface = top.GetComponent<FLHGlassCard>(); surface.SetModern(true, 29, true);
                proUndo.Add(() => surface.SetModern(false));
            }
            ProPlace(navigation, 465, 622, 350, 62);
            ProTab(mapTab, 5); ProTab(facilitiesTab, 178);
            var edge = ProImage("Navigation edge", navigation, 0, 0, 350, 62, proPillRing, new Color(.6f, .8f, 1, .07f), 64f / 31);
            var edgeObject = edge.gameObject; proUndo.Add(() => Destroy(edgeObject));
        }

        // The shade covers the whole window on a computer, whatever its shape, and exactly the menu in the headset.
        void ProFitShade()
        {
            if (!pro || proShade == null) return;
            const float past = 3; // Just past the photo, so no bright line shows along its edge.
            Vector2 size = ((RectTransform)Canvas.transform).rect.size + Vector2.one * past * 2;
            if (proShade.sizeDelta == size) return;
            proShade.sizeDelta = size; proShade.anchoredPosition = new Vector2(640 - size.x * .5f, size.y * .5f - 360);
        }
        void LateUpdate() { if (IsOpen) ProFitShade(); }
        void ProTab(Button tab, float x)
        {
            ProPaint(tab.image, proPill, tab.image.color, 64f / 24.5f);
            ProPlace((RectTransform)tab.transform, x, 6, 167, 50);
            var label = tab.GetComponentInChildren<Text>(true);
            ProPlace(label.rectTransform, 0, 0, 167, 50); ProFont(label, proSemi, 18, ink);
            var colors = tab.colors; tab.colors = ProButtonColors(colors);
            proUndo.Add(() => tab.colors = colors);
        }
        void ProTabs(bool facilities)
        {
            mapTab.image.color = facilities ? Color.clear : ProBlue;
            facilitiesTab.image.color = facilities ? ProBlue : Color.clear;
            mapTab.GetComponentInChildren<Text>(true).color = facilities ? ProMuted : ink;
            facilitiesTab.GetComponentInChildren<Text>(true).color = facilities ? ink : ProMuted;
        }
        static ColorBlock ProButtonColors(ColorBlock colors)
        {
            colors.normalColor = new Color(.92f, .92f, .92f); colors.selectedColor = colors.normalColor;
            colors.highlightedColor = Color.white; colors.pressedColor = new Color(.72f, .78f, .86f);
            return colors;
        }

        // Each change remembers how to put the original value back.
        void ProPlace(RectTransform rt, float x, float y, float w, float h)
        {
            Vector2 position = rt.anchoredPosition, size = rt.sizeDelta;
            var box = rt.GetComponent<BoxCollider>();
            Vector3 centre = box != null ? box.center : Vector3.zero, extent = box != null ? box.size : Vector3.zero;
            proUndo.Add(() =>
            {
                rt.anchoredPosition = position; rt.sizeDelta = size;
                if (box != null) { box.center = centre; box.size = extent; }
            });
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            if (box != null) { box.center = new Vector3(w / 2, -h / 2, 0); box.size = new Vector3(w, h, 4); }
        }
        void ProPaint(Image image, Sprite sprite, Color color, float cornerScale)
        {
            Sprite oldSprite = image.sprite; Color oldColor = image.color; var oldType = image.type; float oldScale = image.pixelsPerUnitMultiplier;
            proUndo.Add(() => { image.sprite = oldSprite; image.color = oldColor; image.type = oldType; image.pixelsPerUnitMultiplier = oldScale; });
            image.sprite = sprite; image.color = color; image.pixelsPerUnitMultiplier = cornerScale;
            image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        }
        void ProFont(Text text, Font face, int size, Color color)
        {
            Font oldFont = text.font; var oldStyle = text.fontStyle; int oldSize = text.fontSize; Color oldColor = text.color;
            proUndo.Add(() => { text.font = oldFont; text.fontStyle = oldStyle; text.fontSize = oldSize; text.color = oldColor; });
            text.font = face; text.fontStyle = FontStyle.Normal; text.fontSize = size; text.color = color;
        }

        Image ProImage(string name, Transform parent, float x, float y, float w, float h, Sprite sprite, Color color, float cornerScale = 1)
        {
            var image = R(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false; image.pixelsPerUnitMultiplier = cornerScale;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            return image;
        }
        Text ProTitle(string value, Transform parent, float x, float y, float w, float h, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = T(value, parent, x, y, w, h, size, color, true, align);
            text.font = proTitle; return text;
        }

        // Called by the shared text helper while the polished look is on.
        void ProText(Text text, bool bold)
        {
            text.font = bold ? proSemi : proRegular; text.fontStyle = FontStyle.Normal;
            FitCardText(text, 12);
        }
        void ProButton(Button button, float height)
        {
            var image = button.image; image.sprite = proPill; image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 64f / (Mathf.Min(height, button.image.rectTransform.sizeDelta.x) * .5f);
            image.color = ProPillColor; button.colors = ProButtonColors(button.colors);
            var label = button.GetComponentInChildren<Text>(true); label.font = proSemi;
        }
        void ProCard(string title, string sub, int index, string thumbnail, float x, float y, float w, float h, string action,
            UnityEngine.Events.UnityAction clicked, bool available, string badge)
        {
            bool small = h < 200;
            // Cards keep the original positions and sizes.
            float photo = small ? 106 : 168;

            var root = R("Card - " + title, content, x, y, w, h);
            ProImage("Shadow", root, -24, -14, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
            var body = ProImage(title, root, 0, 0, w, h, proRound, ProCardColor, 2);
            var rt = body.rectTransform;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body; button.interactable = available;

            var picture = ProRounded(rt, w, photo, 18, 18, 0, 0);
            ProPicture(picture, index, thumbnail, w / photo);
            ProImage("Picture fade", rt, 0, photo - 54, w, 55, proFade, ProCardColor);

            Image pill = null; Text arrow = null;
            if (small)
            {
                ProTitle(title, rt, 16, photo + 1, w - 64, 29, 19, ink);
                FitCardText(T(sub, rt, 16, photo + 30, w - 64, 24, 15, ProMuted), 13);
                arrow = T("→", rt, w - 44, photo + 10, 30, 36, 22, ProMuted, true, TextAnchor.MiddleCenter);
            }
            else
            {
                var name = ProTitle(title, rt, 18, photo + 4, w - 34, 38, 25, ink);
                while (name.fontSize > 20 && name.preferredWidth > w - 34) --name.fontSize;
                bool twoLines = name.preferredWidth > w - 34;
                if (twoLines) { name.fontSize = 19; name.rectTransform.sizeDelta = new Vector2(w - 34, 52); }
                float textTop = photo + (twoLines ? 60 : 47);
                var details = T(sub, rt, 18, textTop, w - 34, h - 62 - textTop, 16, ProMuted, false, TextAnchor.UpperLeft);
                details.lineSpacing = 1.05f; FitCardText(details, 13);
                pill = ProImage("Card action", rt, 16, h - 58, w - 32, 42, proPill, ProPillColor, 64f / 21);
                T(action, pill.transform, 0, 0, w - 32, 42, 16, ink, true, TextAnchor.MiddleCenter);
            }
            if (badge != null)
            {
                var tag = ProImage("Place count", rt, w - 100, 12, 88, 28, proPill, new Color32(6, 15, 33, 250), 64f / 14);
                T(badge, tag.transform, 0, 0, 88, 28, 14, ink, true, TextAnchor.MiddleCenter);
            }
            ProFinish(root, rt, button, title, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 2), pill, arrow, clicked);
        }

        // Compact card: clear photo on top, words in their own strip underneath.
        void ProTile(string title, string sub, int index, string thumbnail, float focusPoint, float x, float y, float w, float h,
            string tag, bool bright, UnityEngine.Events.UnityAction clicked)
        {
            float photo = h - 62;
            var root = R("Card - " + title, content, x, y, w, h);
            ProImage("Shadow", root, -24, -14, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
            var body = ProImage(title, root, 0, 0, w, h, proRound, ProCardColor, 2);
            var rt = body.rectTransform;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body;
            var picture = ProRounded(rt, w, photo, 18, 18, 0, 0);
            ProPicture(picture, index, thumbnail, w / photo, focusPoint);
            float tagWidth = bright ? 56 : 88;
            var name = ProTitle(title, rt, 16, photo + 6, w - tagWidth - 38, 29, 18, ink);
            while (name.fontSize > 14 && name.preferredWidth > name.rectTransform.sizeDelta.x) --name.fontSize;
            T(sub, rt, 16, photo + 34, w - 32, 22, 14, ProMuted);
            var pill = ProImage("Tour status", rt, w - tagWidth - 14, photo + 9, tagWidth, 24, proPill, bright ? ProBlue : ProPillColor, 64f / 12);
            T(tag, pill.transform, 0, 0, tagWidth, 24, 12, bright ? ink : ProMuted, true, TextAnchor.MiddleCenter);
            ProFinish(root, rt, button, title, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 2), null, null, clicked);
        }

        // At most four floor cards, like Block A. Taller blocks keep the first floor and share the rest between three cards.
        // Only the menu is grouped: the saved floors, videos and maps are unchanged.
        static CampusFloor[] ProFloors(CampusFloor[] floors)
        {
            if (floors.Length <= 4) return floors;
            var cards = new CampusFloor[4]; cards[0] = floors[0];
            int next = 1, rest = floors.Length - 1;
            for (int card = 0; card < 3; ++card)
            {
                int size = rest / 3 + (card < rest % 3 ? 1 : 0);
                var part = new CampusFloor[size]; Array.Copy(floors, next, part, 0, size); next += size;
                if (size == 1) { cards[card + 1] = part[0]; continue; }
                var places = new List<CampusLocation>();
                foreach (var item in part) places.AddRange(item.locations ?? Array.Empty<CampusLocation>());
                CampusFloor first = part[0], last = part[size - 1];
                cards[card + 1] = new CampusFloor
                {
                    id = first.id + "-" + last.id, name = "Floors " + first.id + " – " + last.id,
                    description = first.name + (size == 2 ? " and " : " to ") + last.name + " walkways",
                    thumbnail = first.thumbnail, locations = places.ToArray()
                };
            }
            return cards;
        }

        // With a clear background, dark labels sized to the words keep them readable against any room.
        void ProFitHeading()
        {
            if (proHeadingPlate == null) return;
            float width = Mathf.Min(Mathf.Max(heading.preferredWidth, subtitle.preferredWidth) + 84, 800);
            proHeadingPlate.sizeDelta = new Vector2(width, 122); proHeadingPlate.anchoredPosition = new Vector2(640 - width * .5f, -42);
        }
        void ProFitHint(Text words)
        {
            if (proHint == null || proHeadingPlate == null) return;
            float width = words.preferredWidth + 48;
            var plate = (RectTransform)proHint.transform;
            plate.sizeDelta = new Vector2(width, 34); plate.anchoredPosition = new Vector2(640 - width * .5f, -583);
        }

        // Every facility gets the same large picture card. The 360 label appears by itself once a place has a video.
        void ProFacilityTiles()
        {
            for (int i = page * 8; i < Mathf.Min(Catalog.facilities.Length, page * 8 + 8); ++i)
                ProFeature(Catalog.facilities[i], 64 + i % 4 * 292, 166 + i % 8 / 4 * 212, 276, 198);
        }
        void ProSection(string words, float y, Color color)
        {
            var label = T(words, content, 64, y, 400, 20, 14, color, true);
            float end = 64 + label.preferredWidth + 16;
            ProImage("Section line", content, end, y + 10, 1216 - end, 1, null, new Color(.6f, .8f, 1, .12f));
        }
        // Full picture card: the photo fills it and melts into navy behind the words.
        void ProFeature(CampusFacility item, float x, float y, float w, float h)
        {
            const float corner = 20;
            var root = R("Card - " + item.name, content, x, y, w, h);
            ProImage("Shadow", root, -24, -14, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
            var body = ProImage(item.name, root, 0, 0, w, h, proRound, ProCardColor, 36 / corner); var rt = body.rectTransform;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body;
            var picture = ProRounded(rt, w, h, corner, corner, corner, corner); picture.SetFade(h * .165f, h * .7f);
            var tour = FacilityTour(item);
            ProPicture(picture, item.art, ProFacilityPhoto(item, tour), w / h, item.photoFocus);
            if (tour != null)
            {
                var tag = ProImage("Tour status", rt, 14, 14, 56, 26, proPill, ProBlue, 64f / 12.8f);
                T("360°", tag.transform, 0, 0, 56, 26, 13, ink, true, TextAnchor.MiddleCenter);
            }
            var name = ProTitle(item.name, rt, 18, h - 74, w - 88, 34, 23, ink);
            while (name.fontSize > 15 && name.preferredWidth > w - 88) --name.fontSize;
            var words = T(item.description, rt, 18, h - 41, w - 88, 24, 15, ProSoft);
            words.horizontalOverflow = HorizontalWrapMode.Overflow; // Stays on one line at every window size.
            while (words.fontSize > 12 && words.preferredWidth > w - 88) --words.fontSize;
            var go = ProImage("Card action", rt, w - 60, h - 62, 44, 44, proPill, ProPillColor, 64f / 21.6f);
            T("→", go.transform, 0, 0, 44, 44, 21, ink, true, TextAnchor.MiddleCenter);
            ProFinish(root, rt, button, item.name, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 36 / corner), go, null, () => ShowFacility(item.id));
        }
        // Small card with a softened picture beside the words.
        void ProSoon(CampusFacility item, float x, float y, float w, float h)
        {
            const float corner = 18, photo = 96;
            var root = R("Card - " + item.name, content, x, y, w, h);
            ProImage("Shadow", root, -24, -14, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .6f));
            var body = ProImage(item.name, root, 0, 0, w, h, proRound, ProCardColor, 36 / corner); var rt = body.rectTransform;
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = body;
            var picture = ProRounded(rt, photo, h, corner, 0, 0, corner); var tour = FacilityTour(item);
            if (tour == null) picture.color = new Color(.72f, .78f, .86f);
            ProPicture(picture, item.art, ProFacilityPhoto(item, tour), photo / h, item.photoFocus);
            float left = photo + 16, width = w - left - 12, top = (h - 58) * .5f;
            var name = ProTitle(item.name, rt, left, top, width, 30, 18, ink);
            while (name.fontSize > 13 && name.preferredWidth > width) --name.fontSize;
            var words = T(item.description, rt, left, top + 30, width, 24, 14, ProMuted);
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (words.fontSize > 11 && words.preferredWidth > width) --words.fontSize;
            ProFinish(root, rt, button, item.name, ProImage("Card edge", root, 0, 0, w, h, proRing, Color.white, 36 / corner), null, null, () => ShowFacility(item.id));
        }

        static string ProFacilityPhoto(CampusFacility item, CampusLocation tour) => !string.IsNullOrEmpty(item.photo) ? item.photo : tour?.thumbnail;

        // One facility: words on the left, its photo melting in from the right, and other places to visit below.
        void ProFacilityPage()
        {
            Header("Campus Facilities", "Discover spaces for learning, wellbeing and creativity", "");
            const float w = 1152, h = 320, corner = 24, left = 40, width = 440;
            var tour = FacilityTour(facility);
            var root = R("Facility details", content, 64, 164, w, h);
            ProImage("Shadow", root, -24, -12, w + 48, h + 48, proShadow, new Color(0, .01f, .03f, .75f));
            var body = ProImage("Facility panel", root, 0, 0, w, h, proRound, ProCardColor, 36 / corner).transform;
            const float photo = 740;
            var picture = ProRounded(body, photo, h, 0, corner, corner, 0); picture.SetSideFade(0, 300);
            picture.rectTransform.anchoredPosition = new Vector2(w - photo, 0);
            ProPicture(picture, facility.art, ProFacilityPhoto(facility, tour), photo / h, facility.photoFocus);

            float tagWidth = tour != null ? 96 : 136;
            var tag = ProImage("Tour status", body, left, 28, tagWidth, 28, proPill, tour != null ? ProBlue : ProPillColor, 64f / 13.8f);
            T(tour != null ? "360° tour" : "Campus facility", tag.transform, 0, 0, tagWidth, 28, 14, ink, true, TextAnchor.MiddleCenter);
            var name = ProTitle(facility.name, body, left, 64, width, 54, 42, ink);
            while (name.fontSize > 26 && name.preferredWidth > width) --name.fontSize;
            T(facility.description, body, left, 118, width, 28, 19, ProCyan, true);
            string about = !string.IsNullOrEmpty(facility.about) ? facility.about : tour != null ? tour.description : "Discover " + facility.name + " at HELP University.";
            var intro = T(about, body, left, 156, 400, 76, 18, ProSoft, false, TextAnchor.UpperLeft);
            intro.lineSpacing = 1.12f; FitCardText(intro, 15);
            var action = Btn(tour != null ? "Enter tour  →" : "Back to facilities", body, left, 242, 230, 52,
                tour != null ? (UnityEngine.Events.UnityAction)(() => { if (CardEffectsOn) Feedback.Select(); EnterFacility(tour); }) : (() => OpenFacilities()), 19);
            if (tour != null) action.image.color = ProBlue;

            float right = w - 20;
            right = ProFact(body, right, h - 78, "GOOD FOR", !string.IsNullOrEmpty(facility.goodFor) ? facility.goodFor : tour?.purpose);
            ProFact(body, right, h - 78, "LOCATION", !string.IsNullOrEmpty(facility.location) ? facility.location : ProWhere(tour));
            ProImage("Panel edge", root, 0, 0, w, h, proRing, new Color(.6f, .8f, 1, .09f), 36 / corner);

            var others = Array.FindAll(Catalog.facilities, item => item != facility && FacilityTour(item) != null);
            if (others.Length == 0) return;
            int count = Mathf.Min(others.Length, 4); float each = (w + 16) / count - 16;
            ProSection(tour != null ? "MORE 360° TOURS" : "READY TO EXPLORE IN 360°", 494, ProCyan);
            for (int i = 0; i < count; ++i) ProSoon(others[i], 64 + i * (each + 16), 520, each, 86);
        }
        // Dark label over the photo, sized to its words and placed from the right. Returns where the next one ends.
        float ProFact(Transform parent, float right, float y, string label, string value)
        {
            if (string.IsNullOrEmpty(value)) return right;
            value = value.TrimEnd('.');
            var plate = ProImage(label, parent, 0, y, 10, 58, proRound, new Color(.027f, .078f, .176f, .97f), 36 / 14f);
            T(label, plate.transform, 16, 8, 200, 18, 12, ProCyan, true);
            var words = T(value, plate.transform, 16, 27, 320, 23, 15, ink);
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (words.fontSize > 12 && words.preferredWidth > 320) --words.fontSize;
            float width = Mathf.Max(words.preferredWidth, 72) + 42;
            plate.rectTransform.sizeDelta = new Vector2(width, 58); plate.rectTransform.anchoredPosition = new Vector2(right - width, -y);
            return right - width - 10;
        }
        string ProWhere(CampusLocation place)
        {
            if (place == null) return null;
            foreach (var item in Catalog.blocks)
                foreach (var level in item.floors ?? Array.Empty<CampusFloor>())
                    if (Array.Exists(level.locations ?? Array.Empty<CampusLocation>(), found => found.id == place.id)) return item.name + " · " + level.name;
            return null;
        }

        // Shared by every polished card: selection, highlight, movement, sound and the click itself.
        void ProFinish(RectTransform root, RectTransform rt, Button button, string title, Image ring, Image pill, Text arrow, UnityEngine.Events.UnityAction clicked)
        {
            var focus = rt.gameObject.AddComponent<CampusCardFocus>();
            focus.Initialize(this, title, button, root, ring); RegisterCard(focus);
            root.gameObject.AddComponent<FLHProfessionalCard>().Initialize(focus, ring, pill, arrow, ProPillColor, ProBlue, ProMuted, ProCyan);
            bool effects = CardEffectsOn;
            if (effects) root.gameObject.AddComponent<FLHCardEffects>().Initialize(this, focus, root);
            button.onClick.AddListener(() => { if (effects) Feedback.Select(); RememberCard(focus); clicked(); });
            Bind(rt, button);
        }

        static FLHRoundedPicture ProRounded(Transform parent, float w, float h, float topLeft, float topRight, float bottomRight, float bottomLeft)
        {
            var picture = R("Preview image", parent, 0, 0, w, h).gameObject.AddComponent<FLHRoundedPicture>();
            picture.raycastTarget = false; picture.SetCorners(topLeft, topRight, bottomRight, bottomLeft); return picture;
        }
        // Fill the space by trimming the edges, so buildings and rooms keep their true proportions.
        void ProPicture(RawImage image, int index, string thumbnail, float shape, float focusPoint = .5f)
        {
            var actual = string.IsNullOrEmpty(thumbnail) ? null : Resources.Load<Texture2D>(thumbnail);
            var source = actual != null ? actual : art; image.texture = source;
            if (source == null) return;
            var area = actual != null ? new Rect(0, 0, 1, 1) : new Rect((index % 5) / 5f, (2 - index / 5) / 3f, 1 / 5f, 1 / 3f);
            float sourceShape = area.width * source.width / (area.height * source.height);
            if (sourceShape > shape) { float width = area.width * shape / sourceShape; area.x += (area.width - width) * .5f; area.width = width; }
            else { float height = area.height * sourceShape / shape; area.y += (area.height - height) * (1 - focusPoint); area.height = height; }
            image.uvRect = area;
        }

        void ProWelcome(RectTransform panel, out RectTransform startLayer)
        {
            var logoLayer = WelcomeLayer("Welcome logo", panel, out welcomeLogo);
            var backing = ProImage("Logo backing", logoLayer, 522, 112, 236, 126, proRound, Color.white, 2);
            var logo = Resources.Load<Texture2D>("Campus/HELPUniversityLogo");
            if (logo != null)
            {
                float height = 212f * logo.height / logo.width;
                var image = R("HELP University logo", backing.transform, 12, (126 - height) * .5f, 212, height).gameObject.AddComponent<RawImage>();
                image.texture = logo; image.raycastTarget = false;
            }
            var textLayer = WelcomeLayer("Welcome text", panel, out welcomeText);
            if (welcomePhoto != null)
            {
                var glow = ProImage("Text shadow", panel, -1280, -360, 3840, 1440, proVeil, FLHStyle.Night);
                glow.transform.SetSiblingIndex(1);
                welcomeGlow = glow.gameObject.AddComponent<CanvasGroup>(); welcomeGlow.alpha = 0;
            }
            T("360° VIRTUAL CAMPUS TOUR", textLayer, 290, 263, 700, 26, 16, ProCyan, true, TextAnchor.MiddleCenter);
            ProTitle("Welcome to HELP University", textLayer, 90, 290, 1100, 80, 58, ink, TextAnchor.MiddleCenter);
            welcomeRed = Box("Red underline", textLayer, 596, 380, 0, 4, new Color(.93f, .1f, .15f), false);
            welcomeBlue = Box("Blue underline", textLayer, 648, 380, 0, 4, blue, false);

            startLayer = WelcomeLayer("Welcome start", panel, out welcomeStart);
            ProImage("Shadow", startLayer, 476, 424, 328, 116, proShadow, new Color(0, .01f, .03f, .6f));
            var firstRing = ProImage("Start ring", startLayer, 500, 436, 280, 68, proPillRing, ProCyan, 64f / 34);
            var secondRing = ProImage("Start ring", startLayer, 500, 436, 280, 68, proPillRing, ProCyan, 64f / 34);
            var start = Btn("Start Tour", startLayer, 500, 436, 280, 68, () => SkipWelcome(), 23);
            start.image.color = ProBlue;
            start.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(246, 68);
            var arrow = T("→", start.transform, 186, 0, 34, 68, 25, ink, true, TextAnchor.MiddleCenter);
            if (viewer.startButtonMotion) start.gameObject.AddComponent<FLHStartButtonMotion>().Initialize(viewer, arrow.rectTransform, firstRing, secondRing);
            else firstRing.enabled = secondRing.enabled = false;
            welcomeHint = T("", startLayer, 240, 522, 800, 28, 16, welcomePhoto != null ? ProSoft : ProMuted, false, TextAnchor.MiddleCenter);
        }

        void LoadProArt()
        {
            if (proRound != null) return;
            proRegular = Resources.Load<Font>("Fonts/Inter-Regular"); if (proRegular == null) proRegular = font;
            proSemi = Resources.Load<Font>("Fonts/Inter-SemiBold"); if (proSemi == null) proSemi = font;
            proTitle = Resources.Load<Font>("Fonts/PlusJakartaSans-Bold"); if (proTitle == null) proTitle = font;
            proRound = ProShape(96, 36, 0, 0); proRing = ProShape(96, 36, 4, 0);
            proPill = ProShape(132, 64, 0, 0); proPillRing = ProShape(132, 64, 3, 0);
            proShadow = ProShape(128, 18, 0, 24);
            // Bottom, middle and top of the shade: the campus photo is brighter than the reception photo.
            bool dim = viewer.menuBackground == MenuBackground.ReceptionPhoto;
            float low = .9f, middle = dim ? .55f : .62f, high = dim ? .82f : .86f;
            proWash = ProBlend(t => t > .55f ? Mathf.Lerp(middle, high, (t - .55f) / .45f) : Mathf.Lerp(low, middle, t / .55f), 2);
            proFade = ProBlend(t => 1 - t);
            proGlow = ProGlow();
            // Opening photo: clear sky at the top, deeper navy behind the words and the button.
            proVeil = ProBlend(t => t > .5f ? Mathf.Lerp(.72f, .08f, Mathf.SmoothStep(0, 1, (t - .5f) / .25f)) : Mathf.Lerp(.72f, .5f, (.5f - t) / .25f));
        }
        // Rounded rectangle, optional outline or soft blurred edge.
        internal static Sprite ProShape(int size, float radius, float line, float blur)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size]; float half = size * .5f, reach = half - blur - radius;
            for (int y = 0; y < size; ++y) for (int x = 0; x < size; ++x)
            {
                float dx = Mathf.Max(Mathf.Abs(x + .5f - half) - reach, 0), dy = Mathf.Max(Mathf.Abs(y + .5f - half) - reach, 0);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius, alpha;
                if (blur > 0) { alpha = Mathf.Clamp01(.5f - distance / (2 * blur)); alpha = alpha * alpha * (3 - 2 * alpha); }
                else { alpha = Mathf.Clamp01(.5f - distance); if (line > 0) alpha *= Mathf.Clamp01(distance + line + .5f); }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
            }
            texture.SetPixels32(pixels); texture.Apply();
            float border = Mathf.Min(half - 1, radius + blur * 2);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }
        // Vertical see-through blend, bottom to top, corrected for linear colour.
        static Sprite ProBlend(Func<float, float> strength, int layers = 1)
        {
            const int height = 128;
            var texture = new Texture2D(4, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[4 * height];
            for (int y = 0; y < height; ++y)
            {
                float alpha = 1 - Mathf.Pow(1 - Mathf.Clamp01(strength(y / (height - 1f))), 2.2f / layers);
                for (int x = 0; x < 4; ++x) pixels[y * 4 + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
            }
            texture.SetPixels32(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 4, height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }
        // Soft oval shadow: steady in the middle, clear at the edge.
        static Sprite ProGlow()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; ++y) for (int x = 0; x < size; ++x)
            {
                float dx = (x + .5f) / size * 2 - 1, dy = (y + .5f) / size * 2 - 1, distance = Mathf.Sqrt(dx * dx + dy * dy);
                float strength = distance < .45f ? Mathf.Lerp(.74f, .66f, distance / .45f) : Mathf.Lerp(.66f, 0, Mathf.SmoothStep(0, 1, (distance - .45f) / .55f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt((1 - Mathf.Pow(1 - strength, 2.2f)) * 255));
            }
            texture.SetPixels32(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        }
        // Campus photo behind the opening screen. It always fills the window and keeps its proportions.
        void ProCampusPhoto(Transform root)
        {
            var photo = viewer.campusPhoto ? Resources.Load<Texture2D>("Campus/WelcomeCampus") : null;
            if (photo == null) return;
            // Plain navy beyond the photo, only visible in the headset.
            var around = Box("Around the photo", root, -4000, -4000, 9280, 8720, WelcomeAround, false);
            welcomeAround = around.GetComponent<Image>(); around.SetSiblingIndex(0);
            welcomePhoto = ProBackdrop(root, "Campus photo", "Campus/WelcomeCampus", 1);
        }
        RawImage ProBackdrop(Transform root, string name, string resource, int order)
        {
            var photo = Resources.Load<Texture2D>(resource);
            if (photo == null) return null;
            var picture = R(name, root, 0, 0, 1280, 720); picture.SetSiblingIndex(order);
            var image = picture.gameObject.AddComponent<RawImage>(); image.texture = photo; image.raycastTarget = false;
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = photo.width / (float)photo.height; fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            return image;
        }
        void DestroyProArt()
        {
            foreach (var sprite in new[] { proRound, proRing, proPill, proPillRing, proShadow, proWash, proFade, proGlow, proVeil })
                if (sprite != null) { Destroy(sprite.texture); Destroy(sprite); }
        }
    }
}
