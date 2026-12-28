using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FLH27
{
    public sealed partial class CampusMenu : MonoBehaviour
    {
        public FLHViewer viewer;
        public Canvas Canvas { get; private set; }
        public bool IsOpen { get; private set; } = true;
        public string ScreenName => screen.ToString();
        public CampusCatalog Catalog { get; private set; }
        enum Page { Blocks, Floors, Locations, Facilities, Facility, Controls }
        Page screen;
        CampusBlock block;
        CampusFloor floor;
        CampusFacility facility;
        RectTransform content, shell, navigation;
        Text heading, subtitle;
        Font font;
        Texture2D art;
        Sprite rounded, outline;
        int page;
        Button mapTab, facilitiesTab;
        readonly Color ink = new Color(.96f, .98f, 1);
        readonly Color muted = new Color(.7f, .8f, .9f);
        readonly Color blue = new Color(.2f, .68f, 1);
        readonly Color card = new Color(.055f, .105f, .18f, .96f);

        void Start()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Event system", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(viewer.transform, false);
            }
            Catalog = CampusCatalog.Load();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = Shape(false); outline = Shape(true);
            art = Resources.Load<Texture2D>("Campus/CardAtlas");
            var root = new GameObject("Campus menu - Map and Facilities", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas = root.GetComponent<Canvas>(); Canvas.sortingOrder = 30;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            shell = R("Campus menu", root.transform, 0, 0, 1280, 720);
            shell.anchorMin = shell.anchorMax = shell.pivot = new Vector2(.5f, .5f); shell.anchoredPosition = Vector2.zero;
            // Keep the real tour visible behind the menu; no decorative lobby photograph.
            var shade = R("Readable background", shell, 0, 0, 1280, 720).gameObject.AddComponent<Image>();
            shade.color = new Color(.015f, .045f, .095f, .65f); shade.raycastTarget = false;
            // Use the supplied, unmodified logo. Its dark lettering needs a light backing.
            var masthead = Box("Brand", shell, 40, 25, 190, 100, new Color(1,1,1,.98f));
            var logo = Resources.Load<Texture2D>("Campus/HELPUniversityLogo");
            if (logo != null)
            {
                float logoHeight = 180f * logo.height / logo.width;
                var image = R("HELP University logo", masthead, 5, (100-logoHeight)*.5f, 180, logoHeight).gameObject.AddComponent<RawImage>();
                image.texture = logo; image.raycastTarget = false;
            }
            else
            {
                T("HELP", masthead, 15, 14, 160, 35, 29, new Color(.05f,.07f,.1f), true);
                T("UNIVERSITY", masthead, 16, 51, 160, 22, 14, new Color(.15f,.18f,.22f));
            }
            heading = T("", shell, 255, 55, 770, 54, 36, ink, true, TextAnchor.MiddleCenter);
            subtitle = T("", shell, 245, 112, 790, 38, 18, ink, false, TextAnchor.MiddleCenter);
            Box("Red underline", shell, 600, 161, 48, 3, new Color(.93f,.1f,.15f), false);
            Box("Blue underline", shell, 648, 161, 32, 3, blue, false);
            content = R("Menu content", shell, 0, 0, 1280, 720);
            CreateControlsButton();
            var nav = navigation = Box("Navigation", shell, 445, 624, 390, 72, new Color(.025f,.055f,.105f,.96f));
            mapTab = Btn("Map", nav, 10, 8, 180, 56, OpenMap, 21);
            facilitiesTab = Btn("Facilities", nav, 200, 8, 180, 56, OpenFacilities, 21);
            ConfigureMode();
            OpenMap();
            menuReady = true;
            MaybeShowFirstRunControls();
            BeginWelcome();
        }

        public void ConfigureMode()
        {
            if (Canvas == null) return;
            Canvas.renderMode = viewer.IsVR ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            Canvas.worldCamera = viewer.viewCamera;
            var rect = (RectTransform)Canvas.transform;
            if (viewer.IsVR) { rect.sizeDelta = new Vector2(1280,720); rect.localScale = Vector3.one * .00235f; Canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.5f; PlaceInFront(); }
            else
            {
                rect.SetParent(null, false);
                rect.localScale = Vector3.one;
            }
            foreach (var box in Canvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
            ProCanvas();
            ProFitShade();
            if (menuReady) MaybeShowFirstRunControls();
        }
        public void PlaceInFront()
        {
            if (Canvas == null || !viewer.IsVR) return;
            if (pro) StandInFront(); else AttachToHead();
        }
        internal void AttachToHead()
        {
            // Keep the menu below eye level to give the header more room in the headset.
            Canvas.transform.SetParent(viewer.viewCamera.transform, false);
            Canvas.transform.localPosition = new Vector3(0, -.15f, 2.7f);
            Canvas.transform.localRotation = Quaternion.identity;
        }
        void Open()
        {
            // Changing page keeps a menu that is already standing in the room where it is.
            bool standing = pro && IsOpen && Canvas.gameObject.activeSelf;
            IsOpen = true; Canvas.gameObject.SetActive(true);
            viewer.PauseForMenu(); if (!standing) PlaceInFront();
        }
        public void OpenMap() { Open(); screen = Page.Blocks; page = 0; Draw(); }
        public void OpenFacilities() { Open(); screen = Page.Facilities; page = 0; Draw(); }
        public void Toggle()
        {
            if (Canvas == null) return;
            if (IsOpen)
            {
                IsOpen = false; Canvas.gameObject.SetActive(false);
                viewer.PauseForMenu();
            }
            else Open();
        }
        public void ChooseBlock(string id)
        {
            block = Array.Find(Catalog.blocks, item => item.id == id);
            if (block == null) return;
            screen = Page.Floors; page = 0; Draw();
        }
        public void ChooseFloor(string id)
        {
            if (block == null) return;
            floor = Array.Find(block.floors, item => item.id == id);
            if (floor == null) return;
            screen = Page.Locations; page = 0; Draw();
        }
        void OpenFloor(CampusFloor item) { floor = item; screen = Page.Locations; page = 0; Draw(); }
        public bool ChooseLocation(string id)
        {
            if (floor == null) return false;
            var location = Array.Find(floor.locations, item => item.id == id);
            if (location == null || string.IsNullOrEmpty(location.video)) return false;
            viewer.LoadLocation(location);
            IsOpen = false; Canvas.gameObject.SetActive(false);
            return true;
        }
        public void Back()
        {
            if (!IsOpen) { OpenMap(); return; }
            if (screen == Page.Controls) { CloseControls(false); return; }
            if (screen == Page.Locations) screen = Page.Floors;
            else if (screen == Page.Floors) screen = Page.Blocks;
            else if (screen == Page.Facility) screen = Page.Facilities;
            else return;
            page = 0; Draw();
        }
        public void ShowFacility(string id)
        {
            facility = Array.Find(Catalog.facilities, item => item.id == id);
            if (facility == null) return;
            if (pro) cardChoices[Page.Facilities + "/" + Array.IndexOf(Catalog.facilities, facility) / 8] = facility.name; // Back returns to this one.
            screen = Page.Facility; Draw();
        }
        void Clear()
        {
            ClearCardFocus();
            for (int i = content.childCount-1; i >= 0; --i)
            { var child = content.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
        }
        void Draw()
        {
            Clear();
            ApplyLook();
            if (proHint != null) proHint.SetActive(false);
            navigation.gameObject.SetActive(screen != Page.Controls);
            controlsTopButton.gameObject.SetActive(screen != Page.Controls);
            controlsTopBack.gameObject.SetActive(screen == Page.Controls);
            if (screen == Page.Controls)
            {
                DrawControls();
                foreach (var box in Canvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
                return;
            }
            bool facilities = screen == Page.Facilities || screen == Page.Facility;
            mapTab.image.color = facilities ? Color.clear : new Color(.12f,.35f,.57f);
            facilitiesTab.image.color = facilities ? new Color(.12f,.35f,.57f) : Color.clear;
            if (pro) ProTabs(facilities);
            if (pro && screen != Page.Blocks && screen != Page.Facilities) ControlsButton("‹  Back", content, 1055, 106, 180, 44, Back, 17);
            else if (screen != Page.Blocks && screen != Page.Facilities) Btn("<  Back", content, 1050, 176, 160, 35, Back, 16);
            if (screen == Page.Blocks)
            {
                Header("Explore the Campus Map", "Select a block to start your virtual tour", "CAMPUS MAP");
                int total = Catalog.blocks.Length;
                if (pro) ProBlockSlider();
                for (int i = page*5; !pro && i < Mathf.Min(total,page*5+5); ++i)
                {
                    var item = Catalog.blocks[i];
                    Card(item.name, item.description, item.art, null, 60+(i%5)*236, 223, 216, 340, "View floors  →", () => ChooseBlock(item.id));
                }
                if (!pro) Pagination(total, 5);
                Footer("Choose a block, then a floor, then a classroom or walkway.");
            }
            else if (screen == Page.Floors)
            {
                Header(block.name + " · Choose a Floor", "Select the floor you want to explore", "MAP  /  " + block.name.ToUpperInvariant());
                var floors = block.floors ?? Array.Empty<CampusFloor>();
                if (floors.Length == 0) Empty("Floor details are not available yet", "This block's floor and room list has not been added.");
                if (pro) floors = ProFloors(floors);
                if (pro) ProFloorSlider(floors);
                for (int i = page*4; !pro && i < Mathf.Min(floors.Length,page*4+4); ++i)
                {
                    var item = floors[i];
                    int count = Array.FindAll(item.locations ?? Array.Empty<CampusLocation>(), place => !string.IsNullOrEmpty(place.video)).Length;
                    bool spacious = item.spaciousCard || pro;
                    string text = spacious ? item.description : item.description + "\n" + count + " places to explore";
                    string badge = spacious ? count + (count == 1 ? " place" : " places") : null;
                    Card(item.name, text, block.art, item.thumbnail, 85+(i%4)*283, 232, 260, 340, "Choose floor →", () => OpenFloor(item), badge: badge);
                }
                if (!pro) Pagination(floors.Length, 4);
                Footer("Every added classroom and walkway on this floor appears in the next step.");
            }
            else if (screen == Page.Locations)
            {
                Header(block.name + " · " + floor.name, "Choose a place to explore", "MAP  /  " + block.name.ToUpperInvariant() + "  /  " + floor.name.ToUpperInvariant());
                var places = Array.FindAll(floor.locations ?? Array.Empty<CampusLocation>(), place => !string.IsNullOrEmpty(place.video));
                if (places.Length == 0) Empty("No places have been added yet", "Classrooms and walkways will appear here when available.");
                if (pro) ProPlaceSlider(places);
                for (int i = page*4; !pro && i < Mathf.Min(places.Length,page*4+4); ++i)
                {
                    var item = places[i];
                    Card(item.name, item.kind + "\n360° recorded tour", item.art, item.thumbnail, 85+(i%4)*283, 232, 260, 340,
                        "Enter tour  →", () => ChooseLocation(item.id));
                }
                if (!pro) Pagination(places.Length,4); Footer("In the tour: hold the left stick up / down to move; release it to pause.");
            }
            else if (screen == Page.Facilities)
            {
                Header("Campus Facilities", "Discover spaces for learning, wellbeing and creativity", "FACILITIES");
                if (pro) ProFacilityTiles();
                for (int i = page*8; !pro && i < Mathf.Min(Catalog.facilities.Length,page*8+8); ++i)
                {
                    var item = Catalog.facilities[i]; int slot = i%8;
                    Card(item.name, item.description, item.art, FacilityTour(item)?.thumbnail, 64+(slot%4)*290, 219+(slot/4)*180, 276, 166, "", () => ShowFacility(item.id));
                }
                Pagination(Catalog.facilities.Length,8); Footer(pro ? "Choose a small photo to see that facility." : "Select a facility to view its details.");
            }
            else if (pro) ProFacilityPage();
            else
            {
                Header(facility.name, facility.description, "FACILITIES  /  " + facility.name.ToUpperInvariant());
                var detail = Box("Facility details", content, 130, 230, 1020, 335, card);
                var target = FacilityTour(facility);
                Photo(detail, 0, 0, 490, 335, facility.art, target?.thumbnail);
                T(facility.name, detail, 525, 35, 460, 50, 30, ink, true);
                T(facility.description, detail, 525, 91, 460, 55, 20, muted);
                T(target == null ? "360° tour not available yet" : "Explore this facility in 360°", detail, 525, 177, 460, 70, 20, ink);
                Btn(target == null ? "Back to facilities" : "Enter tour  →", detail, 525, 266, 440, 47,
                    target == null ? (UnityEngine.Events.UnityAction)(() => OpenFacilities()) : (() => EnterFacility(target)), 18);
            }
            FinishCardFocus();
            foreach (var box in Canvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = viewer.IsVR;
        }
        CampusLocation FacilityTour(CampusFacility item)
        {
            var location = item.tour;
            if (string.IsNullOrEmpty(location?.video) && !string.IsNullOrEmpty(item.locationId))
                location = Catalog.FindLocation(item.locationId);
            return string.IsNullOrEmpty(location?.video) ? null : location;
        }
        void EnterFacility(CampusLocation location)
        {
            viewer.LoadLocation(location); IsOpen = false; Canvas.gameObject.SetActive(false);
        }
        void Header(string title, string sub, string trail) { heading.text = title; subtitle.text = sub; ProFitHeading(); }
        void Footer(string text)
        {
            if (proHint != null) proHint.SetActive(true);
            ProFitHint(T(text, content, 190, 587, 900, 25, pro ? 16 : 14, muted, false, TextAnchor.MiddleCenter));
        }
        void Empty(string title, string text)
        {
            var box = Box("No floor information", content, 280, 265, 720, 230, card);
            T(title, box, 35, 38, 650, 48, 28, ink, true, TextAnchor.MiddleCenter);
            T(text, box, 45, 101, 630, 52, 18, muted, false, TextAnchor.MiddleCenter);
            Btn("Back", box, 235, 168, 250, 42, Back, 17);
        }
        void Pagination(int count, int capacity)
        {
            int pages = Mathf.CeilToInt(count/(float)capacity);
            if (pages < 2) return;
            if (page > 0) Btn("‹", content, 9, 370, 40, 52, () => { --page; Draw(); }, 28);
            if (page+1 < pages) Btn("›", content, 1231, 370, 40, 52, () => { ++page; Draw(); }, 28);
        }
        void Card(string title, string sub, int index, string thumbnail, float x, float y, float w, float h, string action,
            UnityEngine.Events.UnityAction clicked, bool available = true, string badge = null)
        {
            if (pro) { ProCard(title, sub, index, thumbnail, x, y, w, h, action, clicked, available, badge); return; }
            // Original flat card hierarchy, dimensions, colours and image padding.
            var edge = Box("Card glow",content,x-3,y-3,w+6,h+6,new Color(.15f,.55f,.8f,.45f));
            var rt = Box(title,edge,3,3,w,h,card);
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = rt.GetComponent<Image>(); button.interactable = available;
            var focus = rt.gameObject.AddComponent<CampusCardFocus>();
            focus.Initialize(this,title,button,edge,edge.GetComponent<Image>());
            RegisterCard(focus);
            bool effects = CardEffectsOn;
            if (effects) edge.gameObject.AddComponent<FLHCardEffects>().Initialize(this,focus,edge);
            button.onClick.AddListener(() => { if (effects) Feedback.Select(); RememberCard(focus); clicked(); });
            Bind(rt,button);
            float photoHeight = h < 200 ? 98 : 168;
            Photo(rt, 0, 0, w, photoHeight, index, thumbnail);
            if (h < 200)
            {
                T(title, rt, 15, 105, w-47, 25, 18, ink, true);
                FitCardText(T(sub, rt, 15, 131, w-45, 28, 13, muted), 11);
                T("→", rt, w-35, 109, 29, 35, 23, ink, false, TextAnchor.MiddleCenter);
            }
            else
            {
                bool longTitle = title.Length > 20;
                if (badge != null)
                {
                    var tag = Box("Place count", rt, w-98, 12, 86, 28, new Color(.025f,.055f,.105f,.9f));
                    T(badge, tag, 0, 0, 86, 28, 14, ink, true, TextAnchor.MiddleCenter);
                    T(title, rt, 17, photoHeight+14, w-34, 34, 24, ink, true);
                    var details = T(sub, rt, 17, photoHeight+60, w-34, 48, 16, muted, false, TextAnchor.UpperLeft);
                    details.lineSpacing = 1.15f; FitCardText(details, 14);
                }
                else
                {
                    T(title, rt, 17, photoHeight+11, w-30, longTitle ? 52 : 37, longTitle ? 20 : 24, ink, true);
                    FitCardText(T(sub, rt, 17, photoHeight+(longTitle ? 68 : 53), w-34, h-photoHeight-(longTitle ? 120 : 105), 16, muted), 14);
                }
                var pill = Box("Card action",rt,15,h-55,w-30,39,new Color(.16f,.26f,.4f,.7f));
                T(action,pill,6,0,w-42,39,16,ink,false,TextAnchor.MiddleCenter);
            }
        }
        void Photo(Transform parent, float x, float y, float w, float h, int index, string thumbnail)
        {
            var clip = Box("Image mask", parent, x, y, w, h, Color.white);
            var mask = clip.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
            var image = R("Preview image", clip, 0, 0, w, h).gameObject.AddComponent<RawImage>(); image.raycastTarget = false;
            var actual = string.IsNullOrEmpty(thumbnail) ? null : Resources.Load<Texture2D>(thumbnail);
            image.texture = actual != null ? actual : art;
            if (actual == null) image.uvRect = new Rect((index%5)/5f, (2-index/5)/3f,1/5f,1/3f);
            if (pro) ProPicture(image, index, thumbnail, w / h);
        }
        Button Btn(string text, Transform parent, float x, float y, float w, float h, UnityEngine.Events.UnityAction action, int size)
        {
            var rt = Box(text,parent,x,y,w,h,new Color(.1f,.2f,.33f,.94f));
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = rt.GetComponent<Image>(); button.onClick.AddListener(action);
            var colors = button.colors; colors.highlightedColor = new Color(.55f,.8f,1); colors.pressedColor = new Color(.3f,.6f,.9f); button.colors = colors;
            T(text,rt,0,0,w,h,size,ink,false,TextAnchor.MiddleCenter); if (pro) ProButton(button,h); Bind(rt,button); return button;
        }
        void Bind(RectTransform rt, Button button)
        {
            button.targetGraphic.raycastTarget = true;
            var target = rt.gameObject.AddComponent<FLHRayTarget>(); target.button = button;
            var collider = rt.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(rt.sizeDelta.x/2,-rt.sizeDelta.y/2,0); collider.size = new Vector3(rt.sizeDelta.x,rt.sizeDelta.y,4);
        }
        RectTransform Box(string name, Transform parent,float x,float y,float w,float h,Color color,bool soft=true)
        {
            var rt=R(name,parent,x,y,w,h); var image=rt.gameObject.AddComponent<Image>(); image.color=color;
            image.raycastTarget=false; if (soft) { image.sprite=rounded; image.type=Image.Type.Sliced; }
            return rt;
        }
        Text T(string value,Transform parent,float x,float y,float w,float h,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var t=R(value,parent,x,y,w,h).gameObject.AddComponent<Text>(); t.font=font; t.text=value; t.fontSize=size;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal; t.color=color; t.alignment=align; t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Truncate; if (pro) ProText(t,bold); return t;
        }
        static RectTransform R(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static Sprite Shape(bool hollow)
        {
            const int size=64; var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            for(int y=0;y<size;++y)for(int x=0;x<size;++x)
            {
                float dx=Mathf.Max(16-x,x-47),dy=Mathf.Max(16-y,y-47);
                float distance=Mathf.Sqrt(Mathf.Max(dx,0)*Mathf.Max(dx,0)+Mathf.Max(dy,0)*Mathf.Max(dy,0));
                float alpha=Mathf.Clamp01(16-distance);if(hollow)alpha*=1-Mathf.Clamp01(13-distance);
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();texture.wrapMode=TextureWrapMode.Clamp;
            return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(18,18,18,18));
        }
        void OnDestroy()
        {
            if(Canvas!=null)Destroy(Canvas.gameObject);
            if(welcomeCanvas!=null)Destroy(welcomeCanvas.gameObject);
            DestroyProArt();
            if(rounded!=null){Destroy(rounded.texture);Destroy(rounded);}if(outline!=null){Destroy(outline.texture);Destroy(outline);}
        }
    }
}
