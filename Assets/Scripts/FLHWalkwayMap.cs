using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // A schematic minimap: the recording's timeline gives an approximate route position.
    public sealed class FLHWalkwayMap : MonoBehaviour
    {
        public FLHViewer viewer;
        Canvas canvas;
        BoxCollider mapHitbox;
        Text mapTitle;
        Image mapField, mapIcon;
        bool pro;
        RawImage floorArtwork;
        GameObject fallbackArtwork;
        CampusCatalog catalog;
        string mappedLocation;
        string mapHeading;
        int currentFloor;
        bool hasMap;
        bool maximized;
        RectTransform marker, viewCone;
        // Set to false to go back to plain floor plans without an arrow; the dark Block F map is not affected.
        public bool arrowOnFloorPlans = true;
        // Block F uses the same white floor plans as Blocks A and B. Set to false to go back to its dark map.
        public bool whitePlansOnBlockF = true;
        FLHMapRoute route;
        Image markerHalo, markerArrow;
        Shadow arrowShadow;
        FLHMapViewCone viewLight;
        Sprite planArrowSprite;
        Texture2D planArrowTexture;
        Texture2D markerTexture;
        Sprite markerSprite;
        Texture2D roundedTexture, haloTexture;
        Sprite roundedSprite, haloSprite;
        bool configuredVR;
        bool hasFloorPlan;
        float lastHeadYaw = 90f;
        const float MapWidth = 235, MapHeight = 340;
        const int TitleFontSize = 17;

        void Start()
        {
            catalog = CampusCatalog.Load();
            MakeSprites();
            var root = new GameObject("Walkway map", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>(); canvas.sortingOrder = 15;
            var panel = Rect("Walkway map panel", root.transform, new Vector2(255, 390));
            var panelImage = panel.gameObject.AddComponent<Image>(); panelImage.sprite = roundedSprite;
            pro = viewer.professionalLook;
            panelImage.type = Image.Type.Sliced; panelImage.color = new Color(.025f, .055f, .105f, .97f); panelImage.raycastTarget = true;
            var mapButton = panel.gameObject.AddComponent<Button>();
            mapButton.targetGraphic = panelImage; mapButton.transition = Selectable.Transition.None;
            mapButton.onClick.AddListener(ToggleMapSize);
            panel.gameObject.AddComponent<FLHRayTarget>().button = mapButton;
            mapHitbox = panel.gameObject.AddComponent<BoxCollider>();
            mapHitbox.center = Vector3.zero; mapHitbox.size = new Vector3(255, 390, 4);
            var border = panel.gameObject.AddComponent<Outline>(); border.effectColor = new Color(.13f, .59f, .88f, .55f);
            border.effectDistance = new Vector2(1.2f, -1.2f);
            var label = Rect("Floor label", panel, new Vector2(235, 35));
            label.anchoredPosition = new Vector2(0, 172);
            var text = mapTitle = label.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text = "BLOCK F  /  FLOOR 1    ⛶";
            text.fontSize = TitleFontSize; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.94f, .98f, 1); text.raycastTarget = false;
            var imageRect = Rect("Virtual walkway map", panel, new Vector2(MapWidth, MapHeight));
            imageRect.anchoredPosition = new Vector2(0, -13);
            imageRect.gameObject.AddComponent<RectMask2D>();
            var field = imageRect.gameObject.AddComponent<Image>(); field.sprite = roundedSprite; field.type = Image.Type.Sliced;
            field.color = new Color(.045f, .105f, .17f); field.raycastTarget = false;
            var plan = Rect("Floor plan", imageRect, new Vector2(180, MapHeight));
            floorArtwork = plan.gameObject.AddComponent<RawImage>();
            floorArtwork.raycastTarget = false; mapField = field;
            if (Resources.Load<Texture2D>("Campus/Floor1/WalkwayMapOverview") == null)
            {
                var fallback = Rect("Block F Floor 1 fallback", imageRect, imageRect.sizeDelta);
                fallbackArtwork = fallback.gameObject;
                Box("Walkway border", fallback, new Vector2(50, 270), Vector2.zero, new Color(.13f, .52f, .71f, .85f));
                Box("Walkway", fallback, new Vector2(44, 264), Vector2.zero, new Color(.09f, .23f, .32f));
                Room(fallback, "EDUCATION", new Vector2(-69, 115));
                Room(fallback, "FSR 1.2", new Vector2(69, -75));
                Room(fallback, "FSR 1.1", new Vector2(69, -120));
            }
            viewCone = Rect("Viewing direction light", imageRect, new Vector2(200, 200));
            viewCone.gameObject.AddComponent<CanvasRenderer>();
            var light = viewCone.gameObject.AddComponent<FLHMapViewCone>();
            light.color = new Color(.34f, .85f, 1f, .36f); light.raycastTarget = false; viewLight = light;
            marker = Rect("Approximate position", imageRect, new Vector2(33, 33));
            var halo = marker.gameObject.AddComponent<Image>(); halo.sprite = haloSprite;
            halo.color = new Color(.1f, .73f, 1, .75f); halo.raycastTarget = false; markerHalo = halo;
            markerTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                bool inside = y >= 4 && y <= 27 && Mathf.Abs(x - 15.5f) <= (27 - y) * .55f;
                markerTexture.SetPixel(x, y, inside ? new Color(.05f, .78f, 1) : Color.clear);
            }
            markerTexture.Apply();
            markerSprite = Sprite.Create(markerTexture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f));
            var dot = Rect("Direction arrow", marker, new Vector2(23, 23)).gameObject.AddComponent<Image>();
            dot.sprite = markerSprite; dot.raycastTarget = false;
            var shadow = dot.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, .12f, .25f, .8f);
            shadow.effectDistance = new Vector2(1, -1);
            markerArrow = dot; arrowShadow = shadow; MakePlanArrow();
            if (pro) MakePolished(panel, panelImage, border);
            ConfigureMode(); root.SetActive(false);
        }
        // The same card, fonts and buttons as the menu. The plan, its size and the arrow are unchanged.
        void MakePolished(RectTransform panel, Image panelImage, Outline border)
        {
            border.enabled = false; panelImage.enabled = true; panelImage.color = Color.clear;
            var surface = FLHStyle.Surface("Map card", panel, 0, 0, 255, 390, 20);
            surface.SetSiblingIndex(0); panel.Find("Shadow").SetSiblingIndex(0);
            mapTitle.font = FLHStyle.Title; mapTitle.fontStyle = FontStyle.Normal; mapTitle.color = FLHStyle.Ink;
            mapTitle.alignment = TextAnchor.MiddleLeft; mapTitle.rectTransform.anchoredPosition = new Vector2(4, 172);
            var button = FLHStyle.Box("Map size button", panel, 217, 8, 28, 28, FLHStyle.Pill, 14);
            mapIcon = FLHStyle.Rect("Icon", button.transform, 7, 7, 14, 14).gameObject.AddComponent<Image>();
            mapIcon.color = FLHStyle.Ink; mapIcon.raycastTarget = false;
            panel.gameObject.AddComponent<FLHButtonGlow>().Initialize(viewer, panel.GetComponent<Button>(), button, FLHStyle.Pill, FLHStyle.Blue);
        }
        // White plans need a deeper blue arrow with a white edge; the dark Block F map keeps its cyan one.
        void MakePlanArrow()
        {
            const int size = 96;
            planArrowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color blue = new Color(.02f, .36f, .9f);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                // Distance inside the triangle, in pixels: from the bottom edge and from the two sloping sides.
                float side = ((88f - y) * .5f - Mathf.Abs(x - 47.5f)) * .894f;
                float inside = Mathf.Min(side, y - 8f);
                Color pixel = Color.Lerp(Color.white, blue, Mathf.Clamp01(inside - 7f));
                pixel.a = Mathf.Clamp01(inside + .5f);
                planArrowTexture.SetPixel(x, y, pixel);
            }
            planArrowTexture.Apply();
            planArrowSprite = Sprite.Create(planArrowTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }
        void StyleMarker(bool onWhitePlan)
        {
            markerArrow.sprite = onWhitePlan ? planArrowSprite : markerSprite;
            markerArrow.rectTransform.sizeDelta = Vector2.one * (onWhitePlan ? 26 : 23);
            markerHalo.color = onWhitePlan ? new Color(.02f, .4f, .95f, .6f) : new Color(.1f, .73f, 1, .75f);
            arrowShadow.enabled = !onWhitePlan;
            viewLight.color = onWhitePlan ? new Color(.05f, .45f, 1f, .5f) : new Color(.34f, .85f, 1f, .36f);
            // The plan corridors are narrower than Block F's, so the marker is a little smaller there.
            marker.localScale = viewCone.localScale = Vector3.one * (onWhitePlan ? .78f : 1f);
        }
        void MakeSprites()
        {
            roundedTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            haloTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dx = Mathf.Max(16 - x, x - 47, 0), dy = Mathf.Max(16 - y, y - 47, 0);
                float corner = Mathf.Clamp01(16 - Mathf.Sqrt(dx * dx + dy * dy));
                roundedTexture.SetPixel(x, y, new Color(1, 1, 1, corner));
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                float alpha = radius > 31 ? 0 : radius > 25 ? .7f : radius > 17 ? .18f : .35f;
                haloTexture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
            roundedTexture.Apply(); haloTexture.Apply();
            roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
            haloSprite = Sprite.Create(haloTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
        }
        RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var rect = Rect(name, parent, size); rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = roundedSprite; image.type = Image.Type.Sliced;
            image.color = color; image.raycastTarget = false;
            return rect;
        }
        void Room(Transform parent, string name, Vector2 position)
        {
            var room = Box(name, parent, new Vector2(90, 34), position, new Color(.075f, .2f, .3f, .98f));
            var outline = room.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.16f, .58f, .79f, .5f);
            outline.effectDistance = new Vector2(.8f, -.8f);
            var text = Rect(name + " label", room, new Vector2(88, 30)).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text = name;
            text.fontSize = 12; text.fontStyle = FontStyle.Bold; text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(.87f, .94f, 1); text.raycastTarget = false;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size; return rect;
        }
        void ConfigureMode()
        {
            var rect = (RectTransform)canvas.transform;
            var panel = (RectTransform)rect.GetChild(0);
            configuredVR = viewer.IsVR;
            mapHitbox.enabled = viewer.IsVR;
            float mapScale = maximized ? 2f : 1f;
            panel.localScale = Vector3.one * mapScale;
            // Rasterise the title at its final size; the panel's scale would only stretch small letters.
            mapTitle.fontSize = Mathf.RoundToInt(TitleFontSize * mapScale);
            mapTitle.rectTransform.sizeDelta = new Vector2(235, 35) * mapScale;
            mapTitle.rectTransform.localScale = Vector3.one / mapScale;
            if (viewer.IsVR)
            {
                canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = viewer.viewCamera;
                canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2; // Sharper text in the headset.
                rect.SetParent(viewer.viewCamera.transform, false); rect.sizeDelta = new Vector2(255, 390);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f); panel.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one * .0018f; rect.localPosition = maximized ? new Vector3(0, 0, 2.3f) : new Vector3(.63f, .22f, 2.3f);
                rect.localRotation = Quaternion.identity;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; rect.SetParent(null, false);
                rect.localScale = Vector3.one;
                var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                panel.anchorMin = panel.anchorMax = panel.pivot = maximized ? new Vector2(.5f, .5f) : new Vector2(1, 1);
                panel.anchoredPosition = maximized ? Vector2.zero : new Vector2(-24, -24);
            }
        }
        void ToggleMapSize()
        {
            maximized = !maximized;
            UpdateMapTitle();
            ConfigureMode();
            if (viewer.IsVR) Physics.SyncTransforms();
        }
        void UpdateMapTitle()
        {
            if (pro)
            {
                // "BLOCK A / FLOOR 3" reads as "Block A · Floor 3" next to the menu titles.
                mapTitle.text = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                    mapHeading.ToLowerInvariant().Replace("  /  ", " · ").Replace(" / ", " · "));
                mapIcon.sprite = maximized ? FLHStyle.CloseIcon : FLHStyle.ExpandIcon;
                return;
            }
            mapTitle.text = mapHeading + (maximized ? "   ×" : "   ⛶");
        }
        static int WalkwayFloor(string id)
        {
            if (id == "f1-walkway") return 1;
            if (id == "f2-walkway") return 2;
            if (id == "f3-walkway") return 3;
            if (id == "f4-walkway") return 4;
            return 0;
        }
        void SelectMap(string locationId)
        {
            mappedLocation = locationId;
            currentFloor = WalkwayFloor(locationId);
            string resource;
            string whitePlan = "Campus/Floor" + currentFloor + "/WalkwayPlan";
            if (currentFloor > 0 && whitePlansOnBlockF && Resources.Load<Texture2D>(whitePlan) != null)
            {
                mapHeading = "BLOCK F / FLOOR " + currentFloor;
                resource = whitePlan;
                currentFloor = 0; // Handled like Blocks A and B from here on.
            }
            else if (currentFloor > 0)
            {
                mapHeading = "BLOCK F  /  FLOOR " + currentFloor;
                resource = "Campus/Floor" + currentFloor + "/WalkwayMapOverview";
            }
            else
            {
                resource = FindFloorPlan(locationId);
            }

            var texture = string.IsNullOrEmpty(resource) ? null : Resources.Load<Texture2D>(resource);
            hasFloorPlan = texture != null;
            hasMap = hasFloorPlan || (currentFloor == 1 && fallbackArtwork != null);
            floorArtwork.texture = texture;
            floorArtwork.gameObject.SetActive(hasFloorPlan);
            if (hasFloorPlan)
            {
                var artSize = new Vector2(texture.width, texture.height);
                float fit = Mathf.Min((MapWidth - 10) / artSize.x, (MapHeight - 8) / artSize.y);
                floorArtwork.rectTransform.sizeDelta = currentFloor > 0 ? new Vector2(180, MapHeight) : artSize * fit;
            }
            if (fallbackArtwork != null) fallbackArtwork.SetActive(currentFloor == 1 && !hasFloorPlan);

            // One clean white sheet behind the white plans instead of dark bars beside them.
            if (pro) mapField.color = hasFloorPlan && currentFloor == 0 ? Color.white : new Color(.045f, .105f, .17f);

            // The white plans follow FLHMapRoute; the dark Block F map follows its own calibration below.
            route = currentFloor == 0 && hasFloorPlan && arrowOnFloorPlans ? FLHMapRoute.Find(locationId) : null;
            StyleMarker(route != null);
            marker.gameObject.SetActive(currentFloor > 0 || route != null);
            viewCone.gameObject.SetActive(currentFloor > 0 || route != null);
            UpdateMapTitle();
        }

        string FindFloorPlan(string locationId)
        {
            foreach (var block in catalog.blocks ?? Array.Empty<CampusBlock>())
                foreach (var floor in block.floors ?? Array.Empty<CampusFloor>())
                    if (!string.IsNullOrEmpty(floor.floorPlan) &&
                        Array.Exists(floor.locations ?? Array.Empty<CampusLocation>(),
                            place => place.id == locationId && place.kind == "Walkway"))
                    {
                        mapHeading = (block.name + " / " + floor.name).ToUpperInvariant();
                        return floor.floorPlan;
                    }
            mapHeading = "";
            return null;
        }

        void LateUpdate()
        {
            if (canvas == null) return;
            if (configuredVR != viewer.IsVR) ConfigureMode();
            bool ready = viewer.Ready && !viewer.MenuOpen;
            if (ready && mappedLocation != viewer.CurrentLocationId) SelectMap(viewer.CurrentLocationId);
            canvas.gameObject.SetActive(ready && hasMap);
            if (!ready || !hasMap) return;
            if (route != null) { FollowRoute(); return; }
            if (currentFloor == 0) return;
            double time = viewer.TimeSeconds;
            double length = currentFloor == 1 ? 63.605 : System.Math.Max(viewer.Duration, .1);
            // In the current Floor 4 recording the camera reaches the far door at 47s
            // and finishes turning at 49s. Hold the marker there during the turn.
            double turnaround = currentFloor == 1 ? 31.8 : currentFloor == 4 ? 47.0 : length * .5;
            double returnStart = currentFloor == 4 ? 49.0 : turnaround;
            float progress = time <= turnaround ? Mathf.Clamp01((float)(time / turnaround)) :
                1f - Mathf.Clamp01((float)((time - returnStart) / System.Math.Max(length - returnStart, .1)));
            // Route position is an approximation based on video time, not tracked GPS.
            marker.anchoredPosition = hasFloorPlan
                ? Vector2.Lerp(new Vector2(-58.2f, 89.1f), new Vector2(13.8f, -121.7f), progress)
                : new Vector2(0, Mathf.Lerp(115, -120, progress));
            // Use the camera's horizontal world direction, so headset turning and snap
            // turning both rotate the arrow. The video-to-floor alignment is approximate.
            Vector3 direction = viewer.viewCamera.transform.forward;
            if (direction.x * direction.x + direction.z * direction.z > .0001f)
                lastHeadYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float baseline = hasFloorPlan ? -161.2f : 180f;
            if (currentFloor == 4)
            {
                // Bearings measured from the corridor in the video during the U-turn.
                float t = (float)time;
                baseline += 25f * Mathf.InverseLerp(46f, 47f, t)
                          + 90f * Mathf.InverseLerp(47f, 48f, t)
                          + 65f * Mathf.InverseLerp(48f, 49f, t);
            }
            else if (time > turnaround) baseline += 180f;
            marker.localRotation = Quaternion.Euler(0, 0, baseline - Mathf.DeltaAngle(90f, lastHeadYaw));
            viewCone.anchoredPosition = marker.anchoredPosition;
            viewCone.localRotation = marker.localRotation;

        }
        void FollowRoute()
        {
            Vector3 direction = viewer.viewCamera.transform.forward;
            if (direction.x * direction.x + direction.z * direction.z > .0001f)
                lastHeadYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            marker.anchoredPosition = route.PositionAt(viewer.TimeSeconds, floorArtwork.rectTransform.sizeDelta);
            marker.localRotation = Quaternion.Euler(0, 0, route.ArrowAngle(viewer.TimeSeconds, lastHeadYaw));
            viewCone.anchoredPosition = marker.anchoredPosition;
            viewCone.localRotation = marker.localRotation;
        }
        void OnDestroy()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            if (markerSprite != null) Destroy(markerSprite);
            if (markerTexture != null) Destroy(markerTexture);
            if (planArrowSprite != null) Destroy(planArrowSprite);
            if (planArrowTexture != null) Destroy(planArrowTexture);
            if (roundedSprite != null) Destroy(roundedSprite);
            if (roundedTexture != null) Destroy(roundedTexture);
            if (haloSprite != null) Destroy(haloSprite);
            if (haloTexture != null) Destroy(haloTexture);
        }
    }

    // A small translucent fan behind the marker; its mesh is generated only when needed.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FLHMapViewCone : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int segments = 20;
            const float halfAngle = 32f;
            const float distance = 94f;
            Color near = color;
            Color middle = color; middle.a *= .50f;
            Color far = color; far.a = 0;
            UIVertex v = UIVertex.simpleVert;
            v.position = Vector3.zero; v.color = near; vh.AddVert(v);
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                v.position = direction * (distance * .55f); v.color = middle; vh.AddVert(v);
                v.position = direction * distance; v.color = far; vh.AddVert(v);
            }
            for (int i = 0; i < segments; i++)
            {
                int inner = 1 + i * 2, outer = inner + 1;
                vh.AddTriangle(0, inner, inner + 2);
                vh.AddTriangle(inner, outer, inner + 2);
                vh.AddTriangle(outer, outer + 2, inner + 2);
            }
        }
    }
}
