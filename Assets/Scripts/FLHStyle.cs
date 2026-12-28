using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27
{
    // One shared look for everything drawn over the 360 videos: menu, door pop-ups, floor plan and pointer.
    // Change a colour here and every part of the tour follows.
    internal static class FLHStyle
    {
        internal static readonly Color Card = new Color32(14, 31, 60, 255);
        internal static readonly Color Pill = new Color32(34, 66, 110, 255);
        internal static readonly Color Blue = new Color32(26, 118, 218, 255);
        internal static readonly Color Cyan = new Color32(104, 205, 255, 255);
        internal static readonly Color Ink = new Color32(245, 250, 255, 255);
        internal static readonly Color Soft = new Color32(214, 227, 241, 255);
        internal static readonly Color Muted = new Color32(186, 204, 224, 255);
        internal static readonly Color Night = new Color32(7, 20, 45, 255);
        internal static readonly Color Edge = new Color(.6f, .8f, 1, .12f);
        internal static readonly Color Shade = new Color(0, .01f, .03f, .7f);

        static Font regular, semi, title;
        internal static Font Regular => regular != null ? regular : regular = Face("Inter-Regular");
        internal static Font Semi => semi != null ? semi : semi = Face("Inter-SemiBold");
        internal static Font Title => title != null ? title : title = Face("PlusJakartaSans-Bold");
        static Font Face(string name)
        {
            var face = Resources.Load<Font>("Fonts/" + name);
            return face != null ? face : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Sprite round, ring, shadow, expand, close;
        const float SourceRadius = 36;
        static Sprite Round => round != null ? round : round = CampusMenu.ProShape(96, SourceRadius, 0, 0);
        static Sprite Ring => ring != null ? ring : ring = CampusMenu.ProShape(96, SourceRadius, 3, 0);
        static Sprite Shadow => shadow != null ? shadow : shadow = CampusMenu.ProShape(128, 18, 0, 24);
        internal static Sprite ExpandIcon => expand != null ? expand : expand = Icon(false);
        internal static Sprite CloseIcon => close != null ? close : close = Icon(true);

        internal static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        static Image Shape(string name, Transform parent, float x, float y, float w, float h, Sprite sprite, Color color, float radius)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false;
            if (sprite == null) return image;
            image.type = Image.Type.Sliced;
            // A hair under half the height: exactly half leaves a faint seam through the middle of a pill.
            image.pixelsPerUnitMultiplier = SourceRadius / Mathf.Min(radius, Mathf.Min(w, h) * .49f);
            return image;
        }
        internal static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color, float radius) =>
            Shape(name, parent, x, y, w, h, Round, color, radius);
        internal static Image Outline(string name, Transform parent, float x, float y, float w, float h, Color color, float radius) =>
            Shape(name, parent, x, y, w, h, Ring, color, radius);
        internal static Image Line(string name, Transform parent, float x, float y, float w, float h, Color color) =>
            Shape(name, parent, x, y, w, h, null, color, 0);
        // Soft shadow, solid card and thin light edge: the same surface as the menu cards.
        internal static RectTransform Surface(string name, Transform parent, float x, float y, float w, float h, float radius)
        {
            var drop = Rect("Shadow", parent, x - 24, y - 14, w + 48, h + 48).gameObject.AddComponent<Image>();
            drop.sprite = Shadow; drop.type = Image.Type.Sliced; drop.color = Shade; drop.raycastTarget = false;
            drop.pixelsPerUnitMultiplier = Mathf.Max(1, 128 / Mathf.Min(w + 48, h + 48));
            var body = Box(name, parent, x, y, w, h, Card, radius);
            Outline("Edge", body.transform, 0, 0, w, h, Edge, radius);
            return body.rectTransform;
        }
        internal static Text Label(string value, Transform parent, float x, float y, float w, float h, int size, Color color, Font face,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = Rect(value, parent, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = face; text.text = value; text.fontSize = size; text.color = color; text.alignment = align;
            text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }
        internal static void Fit(Text text, int minimum)
        {
            while (text.fontSize > minimum && text.preferredHeight > text.rectTransform.sizeDelta.y) --text.fontSize;
        }
        // Rounded button for mouse and controller ray, with a smooth highlight.
        internal static Button Button(string name, Transform parent, float x, float y, float w, float h, Color quiet, Color bright,
            FLHViewer viewer, UnityEngine.Events.UnityAction action)
        {
            var image = Box(name, parent, x, y, w, h, quiet, h * .5f); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.transition = Selectable.Transition.None; button.onClick.AddListener(action);
            image.gameObject.AddComponent<FLHRayTarget>().button = button;
            var box = image.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(w / 2, -h / 2, 0); box.size = new Vector3(w, h, 4); box.enabled = viewer.IsVR;
            image.gameObject.AddComponent<FLHButtonGlow>().Initialize(viewer, button, image, quiet, bright);
            return button;
        }
        // Small line icons, drawn here so they never depend on a font having the symbol.
        static Sprite Icon(bool cross)
        {
            const int size = 64; const float half = 3.2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; ++y) for (int x = 0; x < size; ++x)
            {
                // Both icons are symmetrical, so one corner is enough.
                var p = new Vector2(Mathf.Abs(x + .5f - size * .5f), Mathf.Abs(y + .5f - size * .5f));
                float distance = cross ? Segment(p, Vector2.zero, new Vector2(19, 19)) :
                    Mathf.Min(Segment(p, new Vector2(22, 22), new Vector2(8, 22)), Segment(p, new Vector2(22, 22), new Vector2(22, 8)));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(half + .5f - distance)));
            }
            texture.SetPixels32(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }
        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 line = b - a;
            return Vector2.Distance(p, a + line * Mathf.Clamp01(Vector2.Dot(p - a, line) / line.sqrMagnitude));
        }
        internal static bool RayOver(FLHViewer viewer, BoxCollider box, ref LineRenderer ray)
        {
            if (viewer == null || !viewer.IsVR || box == null || !box.enabled || viewer.ControllerRay == null) return false;
            if (ray == null) ray = viewer.ControllerRay.GetComponent<LineRenderer>();
            if (ray == null || !ray.enabled || ray.positionCount < 2) return false;
            Vector3 start = ray.GetPosition(0), reach = ray.GetPosition(1) - start;
            return reach.sqrMagnitude > .0001f && box.Raycast(new Ray(start, reach.normalized), out _, reach.magnitude + .002f);
        }
    }

    // Colour only: the button itself never moves, so aiming stays easy in the headset.
    public sealed class FLHButtonGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        FLHViewer viewer;
        Button button;
        Graphic surface;
        BoxCollider box;
        LineRenderer ray;
        Color quiet, bright;
        bool mouseOver;
        float amount;
        public void Initialize(FLHViewer owner, Button target, Graphic graphic, Color normal, Color highlighted)
        {
            viewer = owner; button = target; surface = graphic; quiet = normal; bright = highlighted;
            box = GetComponent<BoxCollider>();
        }
        void LateUpdate()
        {
            bool over = button != null && button.IsInteractable() && (mouseOver || FLHStyle.RayOver(viewer, box, ref ray));
            amount = Mathf.MoveTowards(amount, over ? 1 : 0, Time.unscaledDeltaTime * 7);
            if (surface != null) surface.color = Color.Lerp(quiet, bright, Mathf.SmoothStep(0, 1, amount));
        }
        public void OnPointerEnter(PointerEventData e) => mouseOver = true;
        public void OnPointerExit(PointerEventData e) => mouseOver = false;
        void OnDisable() { mouseOver = false; amount = 0; if (surface != null) surface.color = quiet; }
    }
}
