using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FLH27
{
    // Optional opening screen. Untick "Welcome Screen" on the viewer object to go straight to the menu.
    // It sits above the untouched menu and removes itself afterwards. Opacity only: no artificial motion.
    public sealed partial class CampusMenu
    {
        const float WelcomeDistance = 2.6f; // Just in front of the 2.7 m menu, at the same apparent size.
        Canvas welcomeCanvas;
        CanvasGroup menuGroup, welcomeLogo, welcomeText, welcomeStart;
        Image welcomeFade, welcomeAround;
        RawImage welcomePhoto;
        CanvasGroup welcomeGlow;
        RectTransform welcomeRed, welcomeBlue;
        Text welcomeHint;
        bool welcomeVR, welcomeFinishing;
        FLHDesignFeedback feedback;
        static readonly Color WelcomeShade = new Color(.015f, .045f, .095f, .62f);
        static readonly Color WelcomeProShade = new Color(.024f, .059f, .13f, .93f);
        static readonly Color WelcomePhotoShade = new Color32(7, 20, 45, 45), WelcomeAround = new Color32(7, 20, 45, 255);

        public bool WelcomeShowing => welcomeCanvas != null;

        // The project's own Play mode tests check the original design, so design extras stay off for them.
        internal bool TestRunning
        {
            get
            {
#if UNITY_EDITOR
                foreach (var part in viewer.GetComponents<MonoBehaviour>())
                    if (part != null && part.GetType().Namespace == "FLH27.Editor") return true;
#endif
                return Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") >= 0;
            }
        }

        bool CardEffectsOn => viewer.cardEffects && !TestRunning;
        FLHDesignFeedback Feedback
        {
            get
            {
                if (feedback == null) feedback = FLHDesignFeedback.Create(viewer);
                return feedback;
            }
        }
        internal bool IsPointedAt(CampusCardFocus focus) => hoveredCard == focus;

        void BeginWelcome()
        {
            if (!viewer.welcomeScreen || TestRunning) return;
            menuGroup = Canvas.gameObject.AddComponent<CanvasGroup>();
            menuGroup.alpha = 0; menuGroup.interactable = false; menuGroup.blocksRaycasts = false;

            var root = new GameObject("Welcome screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            welcomeCanvas = root.GetComponent<Canvas>(); welcomeCanvas.sortingOrder = 40;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var panel = R("Welcome", root.transform, 0, 0, 1280, 720);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f); panel.anchoredPosition = Vector2.zero;

            // Much larger than the panel so the opening fade fills the whole headset view.
            var fade = Box("Welcome fade", panel, -4000, -4000, 9280, 8720, Color.black, false);
            welcomeFade = fade.GetComponent<Image>();

            RectTransform startLayer;
            if (pro) { ProCampusPhoto(root.transform); ProWelcome(panel, out startLayer); }
            else
            {
                var logoLayer = WelcomeLayer("Welcome logo", panel, out welcomeLogo);
                var backing = Box("Logo backing", logoLayer, 497, 138, 286, 150, new Color(1, 1, 1, .98f));
                var logo = Resources.Load<Texture2D>("Campus/HELPUniversityLogo");
                if (logo != null)
                {
                    float height = 270f * logo.height / logo.width;
                    var image = R("HELP University logo", backing, 8, (150 - height) * .5f, 270, height).gameObject.AddComponent<RawImage>();
                    image.texture = logo; image.raycastTarget = false;
                }
                else T("HELP University", backing, 8, 0, 270, 150, 30, new Color(.05f, .07f, .1f), true, TextAnchor.MiddleCenter);

                var textLayer = WelcomeLayer("Welcome text", panel, out welcomeText);
                T("Welcome to HELP University", textLayer, 140, 318, 1000, 66, 48, ink, true, TextAnchor.MiddleCenter);
                welcomeRed = Box("Red underline", textLayer, 580, 400, 0, 4, new Color(.93f, .1f, .15f), false);
                welcomeBlue = Box("Blue underline", textLayer, 652, 400, 0, 4, blue, false);
                T("Explore our campus in 360°", textLayer, 140, 420, 1000, 40, 24, ink, false, TextAnchor.MiddleCenter);

                startLayer = WelcomeLayer("Welcome start", panel, out welcomeStart);
                var start = Btn("Start Tour  →", startLayer, 500, 496, 280, 70, () => SkipWelcome(), 25);
                start.image.color = new Color(.13f, .45f, .75f, 1);
                welcomeHint = T("", startLayer, 240, 584, 800, 34, 18, ink, false, TextAnchor.MiddleCenter);
            }
            welcomeStart.interactable = false;

            ConfigureWelcome();
            StartCoroutine(RunWelcome());
        }

        RectTransform WelcomeLayer(string name, Transform parent, out CanvasGroup group)
        {
            var layer = R(name, parent, 0, 0, 1280, 720);
            group = layer.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            return layer;
        }

        void ConfigureWelcome()
        {
            welcomeVR = viewer.IsVR;
            welcomeCanvas.renderMode = welcomeVR ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            welcomeCanvas.worldCamera = viewer.viewCamera;
            var rect = (RectTransform)welcomeCanvas.transform;
            if (welcomeVR)
            {
                rect.SetParent(viewer.viewCamera.transform, false);
                rect.sizeDelta = new Vector2(1280, 720); welcomeCanvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 1.5f;
                rect.localScale = Vector3.one * (.00235f * WelcomeDistance / 2.7f);
                rect.localPosition = new Vector3(0, -.1f, WelcomeDistance);
                rect.localRotation = Quaternion.identity;
            }
            else { rect.SetParent(null, false); rect.localScale = Vector3.one; }
            foreach (var box in welcomeCanvas.GetComponentsInChildren<BoxCollider>(true)) box.enabled = welcomeVR;
            welcomeHint.text = welcomeVR ? "Point at Start Tour, then squeeze the right trigger" : pro ? "" : "Click Start Tour or press Enter";
        }

        // Start button, Enter, and the existing menu buttons all lead here. Returns true if it used the press.
        public bool SkipWelcome()
        {
            if (!WelcomeShowing) return false;
            if (!welcomeFinishing) { welcomeFinishing = true; Feedback.Select(); }
            return true;
        }

        IEnumerator RunWelcome()
        {
            float time = 0;
            while (!welcomeFinishing)
            {
                if (TestRunning) { EndWelcome(); yield break; }
                if (viewer.IsVR != welcomeVR) ConfigureWelcome();
                // Loading hitches must not skip the opening.
                time += Mathf.Min(Time.unscaledDeltaTime, .05f);
                welcomeFade.color = Color.Lerp(Color.black, !pro ? WelcomeShade : welcomePhoto != null ? WelcomePhotoShade : WelcomeProShade, Ease(time, 0, 1.4f));
                welcomeLogo.alpha = Ease(time, .5f, .8f);
                welcomeText.alpha = Ease(time, 1.1f, .8f);
                if (welcomeGlow != null) welcomeGlow.alpha = Ease(time, .7f, 1);
                float line = Ease(time, 1.4f, .7f);
                welcomeRed.sizeDelta = new Vector2((pro ? 52 : 72) * line, 4);
                welcomeBlue.sizeDelta = new Vector2((pro ? 36 : 48) * line, 4);
                welcomeStart.alpha = Ease(time, 1.9f, .6f);
                welcomeStart.interactable = welcomeStart.alpha > .5f;
                var keyboard = Keyboard.current;
                if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) SkipWelcome();
                yield return null;
            }
            Color shade = welcomeFade.color;
            float logoAlpha = welcomeLogo.alpha, textAlpha = welcomeText.alpha, startAlpha = welcomeStart.alpha;
            welcomeStart.interactable = false;
            for (float leaving = 0; leaving < .45f; leaving += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                float remaining = 1 - Ease(leaving, 0, .45f);
                welcomeFade.color = new Color(shade.r, shade.g, shade.b, shade.a * remaining);
                welcomeLogo.alpha = logoAlpha * remaining;
                welcomeText.alpha = textAlpha * remaining;
                if (welcomeGlow != null) welcomeGlow.alpha = Mathf.Min(welcomeGlow.alpha, remaining);
                if (welcomePhoto != null)
                {
                    welcomePhoto.color = new Color(1, 1, 1, remaining);
                    welcomeAround.color = new Color(WelcomeAround.r, WelcomeAround.g, WelcomeAround.b, remaining);
                }
                welcomeStart.alpha = startAlpha * remaining;
                menuGroup.alpha = 1 - remaining;
                yield return null;
            }
            EndWelcome();
        }

        static float Ease(float time, float begin, float duration) => Mathf.SmoothStep(0, 1, (time - begin) / duration);

        void EndWelcome()
        {
            if (menuGroup != null)
            {
                menuGroup.alpha = 1; menuGroup.interactable = true; menuGroup.blocksRaycasts = true;
                Destroy(menuGroup); menuGroup = null;
            }
            if (welcomeCanvas != null) { Destroy(welcomeCanvas.gameObject); welcomeCanvas = null; }
        }
    }
}
