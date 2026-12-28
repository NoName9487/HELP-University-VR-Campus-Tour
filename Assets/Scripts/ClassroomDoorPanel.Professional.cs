using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // The polished door pop-ups. Same places, timing and actions as the original; only the drawing differs.
    // Untick "Professional Look" on the viewer object to return to the original design.
    public sealed partial class ClassroomDoorPanel
    {
        bool pro;
        const float PanelWidth = 720, PanelHeight = 440;

        bool ProWanted => viewer.professionalLook && !(viewer.Menu != null && viewer.Menu.TestRunning);

        void EnsureLook()
        {
            if (Canvas == null || pro == ProWanted) return;
            foreach (var old in new[] { Canvas, ReturnCanvas }) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            Build();
        }

        void ProBuild()
        {
            Canvas = MakeCanvas("Classroom door information"); ProSharp(Canvas);
            var rt = (RectTransform)Canvas.transform;
            rt.sizeDelta = new Vector2(PanelWidth, PanelHeight); rt.localScale = Vector3.one * .0022f;
            ProDetail(null, null);

            ReturnCanvas = MakeCanvas("Return to walkway"); ProSharp(ReturnCanvas);
            var returnRect = (RectTransform)ReturnCanvas.transform; returnRect.sizeDelta = new Vector2(440, 96);
            FLHStyle.Surface("Exit doorway pop-up", returnRect, 50, 8, 340, 80, 40);
            ReturnButton = FLHStyle.Button("Exit Classroom", returnRect, 58, 16, 324, 64, FLHStyle.Pill, FLHStyle.Blue, viewer, () => ReturnToWalkway());
            var arrow = FLHStyle.Box("Exit icon", ReturnButton.transform, 10, 10, 44, 44, FLHStyle.Night, 22);
            FLHStyle.Label("←", arrow.transform, 0, 0, 44, 44, 23, FLHStyle.Cyan, FLHStyle.Semi, TextAnchor.MiddleCenter);
            returnLabel = FLHStyle.Label("Exit Classroom", ReturnButton.transform, 68, 0, 240, 64, 22, FLHStyle.Ink, FLHStyle.Semi);
        }

        // Draws letters with more detail than the canvas size, so they stay crisp in the headset.
        static void ProSharp(Canvas canvas) => canvas.gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.5f;

        // Built again for each door, so the panel is always exactly as large as its information.
        void ProDetail(CampusDoor door, CampusLocation room)
        {
            if (detail != null) { detail.gameObject.SetActive(false); Destroy(detail.gameObject); }
            if (marker != null) { marker.gameObject.SetActive(false); Destroy(marker.gameObject); }
            string name = room != null ? room.name : "Classroom";
            string kind = !string.IsNullOrEmpty(door?.roomTypeLabel) ? door.roomTypeLabel : room?.kind ?? "Room";
            bool canEnter = room != null && !string.IsNullOrEmpty(room.video);
            var picture = room != null && !string.IsNullOrEmpty(room.thumbnail) ? Resources.Load<Texture2D>(room.thumbnail) : null;
            bool withPhoto = canEnter && picture != null;

            var facts = new List<KeyValuePair<string, string>>();
            void Fact(string caption, string value) { if (!string.IsNullOrWhiteSpace(value)) facts.Add(new KeyValuePair<string, string>(caption, value)); }
            Fact("LOCATION", door?.locationLabel?.Replace(" / ", " · ")); Fact("PURPOSE", room?.purpose);
            Fact("OPENING HOURS", room?.openingHours); Fact("CAPACITY", room?.capacity); Fact("FACILITIES", room?.facilities);

            const float rowHeight = 66, header = 112;
            float width = withPhoto ? PanelWidth : 600;
            float height = withPhoto ? PanelHeight : Mathf.Min(PanelHeight, header + facts.Count * rowHeight + (canEnter ? 66 : 0) + 58);
            detail = FLHStyle.Rect("Room information", Canvas.transform, (PanelWidth - width) * .5f, (PanelHeight - height) * .5f, width, height);
            var body = FLHStyle.Surface("Panel", detail, 0, 0, width, height, 24);
            float left = 32, inside = width - 64;
            if (withPhoto)
            {
                const float photoWidth = 296;
                var image = FLHStyle.Rect("Photo", body, 0, 0, photoWidth, height).gameObject.AddComponent<FLHRoundedPicture>();
                image.raycastTarget = false; image.texture = picture; image.SetCorners(24, 0, 0, 24); photo = image;
                float shape = picture.width / (float)picture.height, wanted = photoWidth / height;
                image.uvRect = shape > wanted ? new Rect((1 - wanted / shape) * .5f, 0, wanted / shape, 1)
                    : new Rect(0, (1 - shape / wanted) * .5f, 1, shape / wanted);
                FLHStyle.Outline("Photo edge", body, 0, 0, width, height, FLHStyle.Edge, 24);
                left = photoWidth + 28; inside = width - left - 28;
            }

            roomType = FLHStyle.Label(kind.ToUpperInvariant(), body, left, 22, inside - 56, 22, 16, FLHStyle.Cyan, FLHStyle.Semi);
            title = FLHStyle.Label(name, body, left, 44, inside - 50, 60, 28, FLHStyle.Ink, FLHStyle.Title);
            title.lineSpacing = .9f; FLHStyle.Fit(title, 18);
            var shut = FLHStyle.Button("X", body, width - 64, 20, 44, 44, FLHStyle.Pill, FLHStyle.Blue, viewer, Dismiss);
            ProIcon(shut.transform, FLHStyle.CloseIcon, 12, 12, 20);

            float bottom = height - 58 - (canEnter ? 62 : 0);
            float step = facts.Count > 0 ? Mathf.Min(rowHeight + (withPhoto ? 4 : 0), (bottom - header) / facts.Count) : rowHeight;
            for (int i = 0; i < facts.Count; ++i)
            {
                float y = header + i * step;
                FLHStyle.Line("Divider", body, left, y, inside, 1, FLHStyle.Edge);
                FLHStyle.Label(facts[i].Key, body, left, y + 7, inside, 19, 14, FLHStyle.Cyan, FLHStyle.Semi);
                var value = FLHStyle.Label(facts[i].Value, body, left, y + 26, inside, step - 26, 19, FLHStyle.Ink, FLHStyle.Regular, TextAnchor.UpperLeft);
                value.lineSpacing = .95f;
                // One line when it can fit at a readable size, otherwise two.
                int full = value.fontSize;
                while (value.fontSize > 16 && value.preferredWidth > inside) --value.fontSize;
                if (value.preferredWidth > inside) { value.fontSize = full; FLHStyle.Fit(value, 15); }
            }

            string enter = !string.IsNullOrEmpty(door?.entryLabel) ? door.entryLabel : "Enter Classroom";
            EnterButton = FLHStyle.Button("Enter Classroom", body, left, bottom + 2, inside, 54, FLHStyle.Blue, new Color32(64, 156, 250, 255), viewer, () => Enter());
            enterLabel = FLHStyle.Label(enter + "  →", EnterButton.transform, 0, 0, inside, 54, 20, FLHStyle.Ink, FLHStyle.Semi, TextAnchor.MiddleCenter);
            EnterButton.gameObject.SetActive(canEnter); EnterButton.interactable = canEnter;
            var hint = FLHStyle.Label("Release the left stick to stop and read. Keep moving to pass this room.", body, left, height - 50, inside, 40, 15,
                FLHStyle.Muted, FLHStyle.Regular, withPhoto ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            FLHStyle.Fit(hint, 13);

            // The small label is as wide as the room name, up to the width of the pop-up.
            marker = FLHStyle.Rect("Collapsed room marker", Canvas.transform, 0, 180, PanelWidth, 80);
            markerLabel = FLHStyle.Label(name, marker, 0, 9, 520, 28, 22, FLHStyle.Ink, FLHStyle.Title);
            float words = Mathf.Clamp(markerLabel.preferredWidth + 6, 200, 520), wide = words + 106;
            var plate = FLHStyle.Surface("Marker plate", marker, (PanelWidth - wide) * .5f, 0, wide, 80, 40);
            var open = FLHStyle.Button(name, plate, 6, 6, wide - 12, 68, FLHStyle.Card, FLHStyle.Pill, viewer, Reopen);
            var icon = FLHStyle.Box("Information icon", open.transform, 9, 9, 50, 50, FLHStyle.Blue, 25);
            FLHStyle.Label("i", icon.transform, 0, 0, 50, 50, 27, FLHStyle.Ink, FLHStyle.Title, TextAnchor.MiddleCenter);
            markerLabel.transform.SetParent(open.transform, false);
            markerLabel.rectTransform.anchoredPosition = new Vector2(74, -9); markerLabel.rectTransform.sizeDelta = new Vector2(words, 28);
            FLHStyle.Fit(markerLabel, 13);
            FLHStyle.Label("View room details  →", open.transform, 74, 37, words, 22, 16, FLHStyle.Cyan, FLHStyle.Semi);
        }
        static void ProIcon(Transform parent, Sprite sprite, float x, float y, float size)
        {
            var image = FLHStyle.Rect("Icon", parent, x, y, size, size).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = FLHStyle.Ink; image.raycastTarget = false;
        }
    }
}
