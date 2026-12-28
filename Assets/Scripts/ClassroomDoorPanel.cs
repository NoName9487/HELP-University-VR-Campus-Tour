using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FLH27
{
    // The recorded route has no walkable geometry. Door proximity is authored on its timeline.
    public sealed partial class ClassroomDoorPanel : MonoBehaviour
    {
        public FLHViewer viewer;
        public Canvas Canvas { get; private set; }
        public Canvas ReturnCanvas { get; private set; }
        public Button EnterButton { get; private set; }
        public Button ReturnButton { get; private set; }
        public bool Visible => detail != null && Canvas.gameObject.activeSelf && detail.gameObject.activeSelf;
        public bool ReturnVisible => ReturnCanvas != null && ReturnCanvas.gameObject.activeSelf;
        public CampusDoor ActiveDoor { get; private set; }
        CampusCatalog catalog;
        CampusDoor returnDoor, exitDoor, dismissedDoor;
        double returnTime;
        RectTransform detail, marker;
        Text title, info, roomType, markerLabel, enterLabel, returnLabel;
        Text infoLocation, infoRoomType, infoPurpose, infoHours, infoAdditional;
        RawImage photo;
        Font font;
        Sprite rounded;
        readonly Color ink = new Color(.94f, .97f, 1);
        readonly Color muted = new Color(.68f, .79f, .89f);
        readonly Color blue = new Color(.15f, .65f, 1);

        void Start()
        {
            catalog = CampusCatalog.Load();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = MakeRounded();
            Build();
        }

        void Build()
        {
            pro = ProWanted; detail = marker = null; infoLocation = null;
            if (pro) ProBuild(); else BuildOriginal();
            ConfigureMode();
            Canvas.gameObject.SetActive(false); ReturnCanvas.gameObject.SetActive(false);
        }

        void BuildOriginal()
        {
            Canvas = MakeCanvas("Classroom door information");
            var rt = (RectTransform)Canvas.transform;
            rt.sizeDelta = new Vector2(720, 440); rt.localScale = Vector3.one * .0022f;
            detail = Box("Room information", rt, 0, 0, 720, 440, new Color(.025f, .075f, .13f, .97f));
            title = Label("FLH 2.7", detail, 25, 15, 610, 43, 32, ink, true);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 20; title.resizeTextMaxSize = 32;
            roomType = Label("Classroom", detail, 25, 61, 590, 25, 20, muted);
            MakeButton("X", detail, 652, 18, 44, 44, Dismiss, false);
            var imageFrame = Box("Real classroom preview", detail, 24, 102, 285, 212, new Color(.12f, .23f, .33f));
            var mask = imageFrame.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
            photo = Rect("Photo", imageFrame, 0, 0, 285, 212).gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            info = Label("", detail, 333, 99, 360, 219, 20, ink);
            info.resizeTextForBestFit = true; info.resizeTextMinSize = 14; info.resizeTextMaxSize = 20;
            // Information-only doorway panels use a fixed two-column grid.
            infoLocation = InfoCell(detail, 32, 110, 312, 92);
            infoPurpose = InfoCell(detail, 376, 110, 312, 92);
            infoRoomType = InfoCell(detail, 32, 228, 312, 92);
            infoHours = InfoCell(detail, 376, 228, 312, 92);
            infoAdditional = InfoCell(detail, 32, 333, 656, 48);

            EnterButton = MakeButton("Enter Classroom", detail, 24, 332, 672, 58, () => Enter(), true);
            enterLabel = EnterButton.GetComponentInChildren<Text>();
            Label("Release the left stick to stop and read. Keep moving to pass this room.",
                detail, 24, 399, 672, 28, 15, muted);
            marker = Rect("Collapsed room marker", rt, 160, 178, 400, 84);
            var markerButton = MakeButton("FLH 2.7", marker, 0, 0, 400, 84, Reopen, false);
            markerButton.transition = Selectable.Transition.None;
            markerButton.image.color = new Color(.025f, .085f, .15f, .97f);
            var markerEdge = markerButton.gameObject.AddComponent<Outline>();
            markerEdge.effectColor = new Color(.17f, .66f, .95f, .72f);
            markerEdge.effectDistance = new Vector2(1.4f, -1.4f);
            markerLabel = markerButton.GetComponentInChildren<Text>();
            markerLabel.rectTransform.anchoredPosition = new Vector2(72, -12);
            markerLabel.rectTransform.sizeDelta = new Vector2(307, 29);
            markerLabel.alignment = TextAnchor.MiddleLeft;
            markerLabel.resizeTextForBestFit = true; markerLabel.resizeTextMinSize = 15; markerLabel.resizeTextMaxSize = 22;
            var icon = Box("Information icon", markerButton.transform, 16, 19, 42, 46, new Color(.08f,.31f,.44f,1));
            Label("i", icon, 0, 0, 42, 46, 25, new Color(.45f,.86f,1), true).alignment = TextAnchor.MiddleCenter;
            Label("VIEW ROOM DETAILS   →", markerButton.transform, 72, 46, 300, 23, 14, new Color(.60f,.80f,.91f), true);
            markerButton.gameObject.AddComponent<RoomMarkerHover>().Initialize(viewer, markerButton);
            ReturnCanvas = MakeCanvas("Return to walkway");
            var returnRect = (RectTransform)ReturnCanvas.transform;
            returnRect.sizeDelta = new Vector2(440, 96);
            var exitFrame = Box("Exit doorway pop-up", returnRect, 0, 0, 440, 96, new Color(.025f, .075f, .13f, .97f));
            ReturnButton = MakeButton("Exit Classroom", exitFrame, 8, 8, 424, 80, () => ReturnToWalkway(), false);
            returnLabel = ReturnButton.GetComponentInChildren<Text>();
            Box("Exit accent", ReturnButton.transform, 0, 10, 4, 60, blue);
        }

        Canvas MakeCanvas(string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = viewer.viewCamera;
            canvas.sortingOrder = 20;
            return canvas;
        }

        public void ConfigureMode()
        {
            if (Canvas == null) return;
            foreach (var box in Canvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
            foreach (var box in ReturnCanvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
            // Both doorway pop-ups are fixed to the panorama, including desktop mouse selection.
            ReturnCanvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)ReturnCanvas.transform;
            rect.SetParent(null, false); rect.localScale = Vector3.one * .0022f;
        }

        void LateUpdate()
        {
            if (catalog == null) return;
            bool timelineKnown = viewer.Ready && (!viewer.Seeking || viewer.Rewinding);
            // Hide during decoder seeks without forgetting the current popup dismissal.
            // The settled frame decides whether the user actually left this room's approach.
            CampusDoor found = timelineKnown ? null : ActiveDoor;
            if (timelineKnown)
                foreach (var door in catalog.doors ?? Array.Empty<CampusDoor>())
                    if (door.Contains(viewer.CurrentLocationId, viewer.TimeSeconds)) { found = door; break; }
            if (found != ActiveDoor)
            {
                bool sameRoom = found != null && ActiveDoor != null &&
                    found.classroomId == ActiveDoor.classroomId && found.walkwayId == ActiveDoor.walkwayId;
                bool keepDismissed = sameRoom && dismissedDoor == ActiveDoor;
                ActiveDoor = found; dismissedDoor = keepDismissed ? found : null;
                if (found != null) Fill(found);
            }
            bool available = timelineKnown && ActiveDoor != null && !viewer.MenuOpen;
            Canvas.gameObject.SetActive(available);
            if (available)
            {
                detail.gameObject.SetActive(dismissedDoor != ActiveDoor);
                marker.gameObject.SetActive(dismissedDoor == ActiveDoor);
                // Follow the actual doorway as the recorded camera passes/turns beside it.
                // Head rotation has no influence: looking elsewhere leaves the panel at its door.
                var entryRotation = ActiveDoor.EntryRotationAt(viewer.TimeSeconds);
                var direction = entryRotation * Vector3.forward;
                Canvas.transform.position = viewer.viewCamera.transform.position + direction * 2.5f;
                Canvas.transform.rotation = entryRotation;
            }
            exitDoor = null;
            if (viewer.Ready && (!viewer.Seeking || viewer.Rewinding))
            {
                // A recording may pass the same room twice. Prefer the approach actually used
                // so exiting restores that exact walkway time rather than the first approach.
                if (returnDoor != null && returnDoor.ContainsExit(viewer.CurrentLocationId, viewer.TimeSeconds))
                    exitDoor = returnDoor;
                else
                    foreach (var door in catalog.doors ?? Array.Empty<CampusDoor>())
                        if (door.ContainsExit(viewer.CurrentLocationId, viewer.TimeSeconds)) { exitDoor = door; break; }
            }
            bool exitAvailable = exitDoor != null && !viewer.MenuOpen;
            ReturnCanvas.gameObject.SetActive(exitAvailable);
            if (exitAvailable)
            {
                returnLabel.text = !string.IsNullOrEmpty(exitDoor.exitLabel) ? exitDoor.exitLabel : "Exit Classroom";
                // Inside doors also move in the recording. Keep the exit button on its door,
                // independent of head direction and of which walkway approach was used to enter.
                var exitRotation = exitDoor.ExitRotationAt(viewer.TimeSeconds);
                var direction = exitRotation * Vector3.forward;
                ReturnCanvas.transform.position = viewer.viewCamera.transform.position + direction * 2.5f;
                ReturnCanvas.transform.rotation = exitRotation;
            }
        }

        void Fill(CampusDoor door)
        {
            var room = catalog.FindLocation(door.classroomId);
            EnsureLook();
            if (pro) { ProDetail(door, room); return; }
            title.text = room != null ? room.name : "Classroom";
            roomType.text = !string.IsNullOrEmpty(door.roomTypeLabel) ? door.roomTypeLabel : room?.kind ?? "Room";
            enterLabel.text = !string.IsNullOrEmpty(door.entryLabel) ? door.entryLabel : "Enter Classroom";
            markerLabel.text = title.text;
            info.text = BuildInfo(door, room);
            photo.texture = room != null && !string.IsNullOrEmpty(room.thumbnail) ? Resources.Load<Texture2D>(room.thumbnail) : null;
            bool canEnter = room != null && !string.IsNullOrEmpty(room.video);
            bool useGrid = !canEnter || photo.texture == null;
            photo.transform.parent.gameObject.SetActive(!useGrid);
            info.gameObject.SetActive(!useGrid);
            infoLocation.gameObject.SetActive(useGrid);
            infoRoomType.gameObject.SetActive(useGrid);
            infoPurpose.gameObject.SetActive(useGrid);
            infoHours.gameObject.SetActive(useGrid);
            infoAdditional.gameObject.SetActive(useGrid && room != null &&
                (!string.IsNullOrWhiteSpace(room.capacity) || !string.IsNullOrWhiteSpace(room.facilities)));
            if (useGrid)
            {
                infoLocation.text = "<b>Location</b>\n" + door.locationLabel;
                infoRoomType.text = "<b>Room type</b>\n" + roomType.text;
                infoPurpose.text = "<b>Purpose</b>\n" + (string.IsNullOrWhiteSpace(room?.purpose) ? "—" : room.purpose);
                infoHours.text = "<b>Operating hours</b>\n" + (string.IsNullOrWhiteSpace(room?.openingHours) ? "—" : room.openingHours);
                var extras = new StringBuilder();
                if (!string.IsNullOrWhiteSpace(room?.capacity)) extras.Append("Capacity: ").Append(room.capacity);
                if (!string.IsNullOrWhiteSpace(room?.facilities))
                {
                    if (extras.Length > 0) extras.Append("   ·   ");
                    extras.Append("Facilities: ").Append(room.facilities);
                }
                infoAdditional.text = extras.ToString();
            }
            if (photo.texture != null)
            {
                float sourceAspect = photo.texture.width / (float)photo.texture.height;
                float targetAspect = 285f / 212;
                photo.uvRect = sourceAspect > targetAspect
                    ? new Rect((1 - targetAspect / sourceAspect) / 2, 0, targetAspect / sourceAspect, 1)
                    : new Rect(0, (1 - sourceAspect / targetAspect) / 2, 1, sourceAspect / targetAspect);
            }
            EnterButton.gameObject.SetActive(canEnter);
            EnterButton.interactable = canEnter;
        }

        public static string BuildInfo(CampusDoor door, CampusLocation room)
        {
            var text = new StringBuilder("<b>Location</b>\n" + door.locationLabel + "\n\n");
            if (room == null) return text.Append("Tour unavailable").ToString();
            text.Append("<b>Room type</b>\n").Append(!string.IsNullOrEmpty(door.roomTypeLabel) ? door.roomTypeLabel : room.kind);
            // Optional facts are intentionally blank until confirmed by the project owner.
            AppendFact(text, "Purpose", room.purpose);
            AppendFact(text, "Capacity", room.capacity);
            AppendFact(text, "Facilities", room.facilities);
            AppendFact(text, "Opening hours", room.openingHours);
            if (string.IsNullOrEmpty(room.purpose) && string.IsNullOrEmpty(room.capacity) &&
                string.IsNullOrEmpty(room.facilities) && string.IsNullOrEmpty(room.openingHours))
                text.Append("\n\n<b>Tour</b>\n").Append(room.kind == "Classroom" ? "360° recorded classroom" : "360° recorded office tour");
            return text.ToString();
        }

        static void AppendFact(StringBuilder text, string caption, string value)
        {
            if (!string.IsNullOrWhiteSpace(value)) text.Append("\n\n<b>").Append(caption).Append("</b>\n").Append(value);
        }

        public bool Enter()
        {
            if (!Visible || !viewer.Ready || viewer.Seeking || viewer.MenuOpen || ActiveDoor == null ||
                !ActiveDoor.Contains(viewer.CurrentLocationId, viewer.TimeSeconds)) return false;
            var room = catalog.FindLocation(ActiveDoor.classroomId);
            if (room == null || string.IsNullOrEmpty(room.video)) return false;
            returnDoor = ActiveDoor; returnTime = viewer.TimeSeconds;
            viewer.LoadLocation(room);
            Debug.Log("FLH_DOOR_ENTER: " + room.id);
            return true;
        }

        public bool ReturnToWalkway()
        {
            if (!ReturnVisible || !viewer.Ready || viewer.Seeking || viewer.MenuOpen || exitDoor == null ||
                !exitDoor.ContainsExit(viewer.CurrentLocationId, viewer.TimeSeconds)) return false;
            var walkway = catalog.FindLocation(exitDoor.walkwayId);
            if (walkway == null || string.IsNullOrEmpty(walkway.video)) return false;
            // Preserve the exact entry point. Direct menu entry has no history, so use the linked doorway.
            double target = returnDoor == exitDoor ? returnTime : exitDoor.walkwayReturnSeconds;
            viewer.LoadLocation(walkway, target);
            Debug.Log("FLH_DOOR_RETURN: " + target.ToString("F3"));
            return true;
        }

        public void OnLocationChanging(string nextId)
        {
#if UNITY_EDITOR
            // The Editor can reimport the catalog while the tour is running.
            // Resolve doors from the new data when the user re-enters a tour.
            catalog = CampusCatalog.Load();
#endif
            if (returnDoor != null && nextId != returnDoor.classroomId) returnDoor = null;
            ActiveDoor = null; exitDoor = null; dismissedDoor = null;
            EnsureLook();
            if (Canvas != null) Canvas.gameObject.SetActive(false);
            if (ReturnCanvas != null) ReturnCanvas.gameObject.SetActive(false);
        }
        public void Dismiss() { if (ActiveDoor != null) { dismissedDoor = ActiveDoor; detail.gameObject.SetActive(false); marker.gameObject.SetActive(true); } }
        public void Reopen() { dismissedDoor = null; if (ActiveDoor != null) { detail.gameObject.SetActive(true); marker.gameObject.SetActive(false); } }

        RectTransform Box(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var rect = Rect(name, parent, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = rounded;
            image.type = Image.Type.Sliced; image.color = color; image.raycastTarget = false;
            return rect;
        }
        Button MakeButton(string caption, Transform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction action, bool primary)
        {
            var rect = Box(caption, parent, x, y, w, h, primary ? blue : new Color(.08f, .18f, .28f, .98f));
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true; button.onClick.AddListener(action);
            var colors = button.colors; colors.highlightedColor = new Color(.7f, .9f, 1); button.colors = colors;
            Label(caption, rect, 0, 0, w, h, 22, ink, true).alignment = TextAnchor.MiddleCenter;
            rect.gameObject.AddComponent<FLHRayTarget>().button = button;
            var box = rect.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(w / 2, -h / 2, 0); box.size = new Vector3(w, h, 4);
            return button;
        }
        Text InfoCell(Transform parent, float x, float y, float w, float h)
        {
            var cell = Label("", parent, x, y, w, h, 20, ink);
            cell.resizeTextForBestFit = true; cell.resizeTextMinSize = 17; cell.resizeTextMaxSize = 20;
            cell.gameObject.SetActive(false);
            return cell;
        }
        Text Label(string value, Transform parent, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var text = Rect(value, parent, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font; text.text = value; text.fontSize = size; text.color = color;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = TextAnchor.UpperLeft; return text;
        }
        static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        static Sprite MakeRounded()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; ++y) for (int x = 0; x < 64; ++x)
            {
                float dx = Mathf.Max(16 - x, x - 47, 0), dy = Mathf.Max(16 - y, y - 47, 0);
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(16 - Mathf.Sqrt(dx * dx + dy * dy))));
            }
            texture.Apply(); texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
        }
        void OnDestroy()
        {
            if (Canvas != null) Destroy(Canvas.gameObject);
            if (ReturnCanvas != null) Destroy(ReturnCanvas.gameObject);
            if (rounded != null) { Destroy(rounded.texture); Destroy(rounded); }
        }
    }

    // Visual feedback for both mouse pointers and the project's existing controller ray.
    public sealed class RoomMarkerHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        FLHViewer viewer;
        Button button;
        BoxCollider hitbox;
        bool mouseHover;
        float focus;
        public void Initialize(FLHViewer owner, Button target)
        { viewer = owner; button = target; hitbox = GetComponent<BoxCollider>(); }
        public void OnPointerEnter(PointerEventData eventData) { mouseHover = true; }
        public void OnPointerExit(PointerEventData eventData) { mouseHover = false; }
        void LateUpdate()
        {
            bool controllerHover = false;
            if (viewer != null && viewer.IsVR && hitbox != null && hitbox.enabled && viewer.ControllerRay != null)
            {
                var ray = viewer.ControllerRay.GetComponent<LineRenderer>();
                if (ray != null && ray.enabled && ray.positionCount >= 2)
                {
                    Vector3 start = ray.GetPosition(0), delta = ray.GetPosition(1) - start;
                    if (delta.sqrMagnitude > .0001f)
                        controllerHover = hitbox.Raycast(new Ray(start, delta.normalized), out _, delta.magnitude + .002f);
                }
            }
            float target = button != null && button.IsInteractable() && (mouseHover || controllerHover) ? 1f : 0f;
            focus = Mathf.MoveTowards(focus, target, Time.unscaledDeltaTime * 7f);
            if (button != null)
                button.image.color = Color.Lerp(new Color(.025f,.085f,.15f,.97f), new Color(.05f,.23f,.34f,1), focus);
        }
        void OnDisable() { mouseHover = false; focus = 0; }
    }
}
