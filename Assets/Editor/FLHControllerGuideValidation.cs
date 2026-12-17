using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHControllerGuideValidation
    {
        const string Armed = "FLH27.ControllerGuideTest";
        static FLHControllerGuideValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test controller guide in Play Mode")]
        public static void Test()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene is open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHControllerGuideTestRunner>().viewer = viewer;
        }
        public static void Check(bool passed, string label)
        {
            if (!passed) throw new Exception("Controller guide check failed: " + label);
        }
    }

    public sealed class FLHControllerGuideTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        bool hadPreference, savedEnabled, savedVR, restored;
        int savedPreference;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo VR = typeof(FLHViewer).GetField("<IsVR>k__BackingField", Hidden);
        static readonly FieldInfo FirstRun = typeof(CampusMenu).GetField("firstRunControlsConsidered", Hidden);
        static readonly FieldInfo PageNumber = typeof(CampusMenu).GetField("page", Hidden);
        IEnumerator Start()
        {
            hadPreference = PlayerPrefs.HasKey(CampusMenu.ControlsSeenPreference);
            savedPreference = PlayerPrefs.GetInt(CampusMenu.ControlsSeenPreference, 0);
            savedEnabled = viewer.enabled; savedVR = viewer.IsVR;
            var stack = new Stack<IEnumerator>(); stack.Push(Run());
            try
            {
                while (stack.Count > 0)
                {
                    object next;
                    try
                    {
                        if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                        next = stack.Peek().Current;
                    }
                    catch (Exception ex) { Debug.LogError("FLH_CONTROLLER_GUIDE_TEST_FAILED: " + ex); yield break; }
                    if (next is IEnumerator nested) stack.Push(nested); else yield return next;
                }
            }
            finally { Restore(); }
        }
        IEnumerator Ready()
        {
            float end = Time.realtimeSinceStartup + 40;
            while ((!viewer.Ready || viewer.Seeking) && Time.realtimeSinceStartup < end) yield return null;
            Check(viewer.Ready && !viewer.Seeking, "Existing video ready");
        }
        static void Check(bool passed, string label) => FLHControllerGuideValidation.Check(passed, label);
        Button Button(string label) => viewer.Menu.Canvas.GetComponentsInChildren<Button>().Single(b => b.name == label);
        void Select(string label) => Button(label).GetComponent<FLHRayTarget>().Select(Vector3.zero);
        void Fit()
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in viewer.Menu.Canvas.GetComponentsInChildren<Text>())
            {
                Check(text.preferredHeight <= text.rectTransform.rect.height + 1, "No clipped text: " + text.text);
                Check(text.preferredWidth <= text.rectTransform.rect.width + 1 || text.text.Contains("\n"), "No unexpectedly wrapped text: " + text.text);
            }
        }
        IEnumerator Run()
        {
            yield return Ready(); viewer.enabled = false;
            var menu = viewer.Menu;
            Check(!CampusMenu.ShouldShowControllerGuide(false, false) && !CampusMenu.ShouldShowControllerGuide(true, true)
                && CampusMenu.ShouldShowControllerGuide(true, false), "First-run guide is Quest-only and acknowledged only once");
            Check(viewer.Action("Select").bindings.Any(b => b.path == "<XRController>{RightHand}/triggerPressed")
                && viewer.Action("Menu").bindings.Any(b => b.path == "<XRController>{RightHand}/secondaryButton")
                && viewer.Action("PlayPause").bindings.Any(b => b.path == "<XRController>{RightHand}/primaryButton")
                && viewer.Action("Reset").bindings.Any(b => b.path == "<XRController>{LeftHand}/primaryButton"), "Guide matches actual trigger/A/B/X bindings");
            menu.OpenMap(); menu.ChooseBlock("F"); menu.ChooseFloor("1");
            Check(!menu.Canvas.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("MAP  /") || t.text=="CAMPUS MAP"),"Breadcrumb removed without replacement");
            var controlsButton=Button("Controls");
            Check(controlsButton.GetComponentInChildren<FLHControlsIcon>()!=null,"Vector controller icon present");
            Canvas.ForceUpdateCanvases();
            Check(controlsButton.GetComponentInChildren<FLHControlsIcon>().canvasRenderer.GetMesh()?.vertexCount>70,"Controller icon has rendered geometry");
            var pointer=new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(controlsButton.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.2f);
            Check(controlsButton.GetComponent<FLHGlassCard>().Focus>.95f,"Mouse hover eases to blue highlight");
            ExecuteEvents.Execute(controlsButton.gameObject,pointer,ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(.2f);
            Check(controlsButton.GetComponent<FLHGlassCard>().Focus<.05f,"Mouse exit restores subtle border");
            Canvas.ForceUpdateCanvases();
            pointer.position=RectTransformUtility.WorldToScreenPoint(null,controlsButton.GetComponent<BoxCollider>().transform.TransformPoint(controlsButton.GetComponent<BoxCollider>().center));
            var hits=new List<RaycastResult>(); menu.Canvas.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
            Check(hits.Count>0 && hits[0].gameObject==controlsButton.gameObject,"Mouse hits the redesigned button, not its icon");
            Select("Controls"); yield return new WaitForSecondsRealtime(.25f);
            Check(menu.ScreenName == "Controls" && menu.IsOpen && !viewer.Playing, "Controls button opens paused help");
            Check(menu.Canvas.GetComponentInChildren<FLHControlsReveal>().GetComponent<CanvasGroup>().alpha>.99f,"Opening fade completes without moving the panel");
            Select("<  Back"); menu.Toggle(); menu.Toggle(); yield return new WaitForSecondsRealtime(.2f);
            var recovered=menu.Canvas.GetComponentInChildren<FLHControlsReveal>().GetComponent<CanvasGroup>();
            Check(menu.ScreenName=="Controls" && recovered.alpha>.99f && recovered.interactable,"B during closing fade safely restores usable help");
            Check(menu.Canvas.GetComponentsInChildren<FLHControllerDiagram>().Length == 2, "Two controller diagrams");
            Fit();
            foreach (var drawing in menu.Canvas.GetComponentsInChildren<FLHControllerDiagram>())
            {
                Check(drawing.canvasRenderer != null, "Controller drawing has a renderer");
                var mesh = drawing.canvasRenderer.GetMesh();
                Check(mesh != null && mesh.vertexCount > 400, "Controller illustration geometry is rendered");
                Vector2 stick=drawing.StickCentre,upper=drawing.UpperButtonCentre,lower=drawing.LowerButtonCentre,system=drawing.SystemButtonCentre;
                Check(stick.y<upper.y && upper.y<lower.y && lower.y<system.y,"Reference-matched vertical ordering");
                Check(drawing.rightHand ? upper.x<lower.x && lower.x<stick.x && system.x>lower.x :
                    stick.x<lower.x && lower.x<upper.x && system.x<lower.x,"Correct hand-specific joystick, diagonal letter cluster and system-button side");
                foreach(var letter in new[]{drawing.rightHand?"B":"Y",drawing.rightHand?"A":"X"})
                {
                    var label=drawing.GetComponentsInChildren<Text>().Single(t=>t.text==letter);
                    var rect=label.rectTransform;
                    Vector2 centre=new Vector2(rect.anchoredPosition.x+rect.sizeDelta.x*.5f,-rect.anchoredPosition.y+rect.sizeDelta.y*.5f);
                    Check(Vector2.Distance(centre,letter=="B"||letter=="Y"?upper:lower)<.01f,"Button glyph matches mesh centre: "+letter);
                }
                Check(drawing.GetComponentsInChildren<Text>().Any(t=>t.text==(drawing.rightHand?"Meta":"Menu")),"Correct system key label");
                if(drawing.rightHand)Check(drawing.GetComponentsInChildren<Text>().Any(t=>t.text=="Side view")&&drawing.GetComponentsInChildren<Text>().Any(t=>t.text=="Trigger"),"Index trigger is explicitly a side-view inset, not an invented face button");
            }
            string all = string.Join("\n", menu.Canvas.GetComponentsInChildren<Text>().Select(t => t.text));
            Check(all.Contains("30°") && all.Contains("Release it to pause") && all.Contains("RIGHT TRIGGER")
                && all.Contains("Show / hide menu"), "Controller inputs are explained");
            Check(!all.ToLowerInvariant().Contains("press to teleport") && !all.Contains("-2 sec"), "No unsupported free teleport or removed controls");
            menu.Back(); yield return null;
            Check(menu.ScreenName == "Locations" && menu.Canvas.GetComponentsInChildren<Text>().Any(t => t.text == "FSR 1.1"), "Back preserves Floor 1 location context");
            menu.OpenFacilities(); menu.ShowFacility("music");
            Select("Controls"); yield return null; menu.Back(); yield return null;
            Check(menu.ScreenName == "Facility", "Help preserves facility detail page");
            menu.OpenMap(); PageNumber.SetValue(menu, 2);
            menu.OpenControls(); yield return null; menu.Back(); yield return null;
            Check((int)PageNumber.GetValue(menu) == 2, "Help preserves pagination");
            menu.OpenMap(); menu.ChooseBlock("F"); menu.ChooseFloor("1");
            Check(menu.ChooseLocation("f1-fsr11"), "Existing FSR classroom still opens"); yield return Ready();
            viewer.ForwardStick(0); viewer.ForwardStick(1); yield return new WaitForSecondsRealtime(.4f);
            Check(viewer.Playing, "Tour plays before opening help");
            menu.OpenControls(); yield return new WaitForSecondsRealtime(.15f);
            double heldTime = viewer.TimeSeconds; viewer.ForwardStick(1); yield return new WaitForSecondsRealtime(.2f);
            Check(!viewer.Playing && Math.Abs(viewer.TimeSeconds - heldTime) < .12, "Help pauses video and blocks movement");
            Check(viewer.CurrentLocationId == "f1-fsr11", "Opening help does not change tour");
            menu.Toggle(); Check(!menu.IsOpen, "B/M hides help");
            menu.Toggle(); Check(menu.IsOpen && menu.ScreenName == "Controls", "B/M reopens the same help page");
            menu.Back(); yield return null;
            // Simulate VR canvas mode without claiming headset hardware validation.
            PlayerPrefs.SetInt(CampusMenu.ControlsSeenPreference, 0);
            FirstRun.SetValue(menu, false); VR.SetValue(viewer, true); menu.ConfigureMode(); yield return null;
            Check(menu.ScreenName == "Controls" && menu.IsOpen, "First unacknowledged VR launch shows guide");
            Check(menu.Canvas.renderMode == RenderMode.WorldSpace && menu.Canvas.transform.parent == viewer.viewCamera.transform,
                "Guide retains the original headset-following menu canvas");
            Physics.SyncTransforms();
            foreach (var button in menu.Canvas.GetComponentsInChildren<Button>())
            {
                var hitbox = button.GetComponent<BoxCollider>();
                Check(hitbox != null && hitbox.enabled, "VR hitbox: " + button.name);
                var centre = hitbox.transform.TransformPoint(hitbox.center);
                var ray = new Ray(viewer.viewCamera.transform.position, centre - viewer.viewCamera.transform.position);
                Check(hitbox.Raycast(ray, out var hit, 5), "Controller can target: " + button.name);
            }
            // Use the existing rendered controller ray to verify visual hover; no input bindings are changed.
            var controllerRay=viewer.ControllerRay; var line=controllerRay.GetComponent<LineRenderer>();
            bool beforeRay=controllerRay.enabled, beforeLine=line.enabled;
            Vector3 beforeStart=line.GetPosition(0),beforeEnd=line.GetPosition(1);
            try
            {
                controllerRay.enabled=false;
                var box=Button("Controls").GetComponent<BoxCollider>();
                Vector3 centre=box.transform.TransformPoint(box.center);
                line.enabled=true; line.SetPosition(0,viewer.viewCamera.transform.position); line.SetPosition(1,centre);
                yield return new WaitForSecondsRealtime(.2f);
                Check(Button("Controls").GetComponent<FLHGlassCard>().Focus>.95f,"Quest ray endpoint highlights Controls smoothly");
                line.enabled=false; yield return new WaitForSecondsRealtime(.2f);
                Check(Button("Controls").GetComponent<FLHGlassCard>().Focus<.05f,"Quest ray leaving restores button");
            }
            finally { line.SetPosition(0,beforeStart); line.SetPosition(1,beforeEnd); line.enabled=beforeLine; controllerRay.enabled=beforeRay; }
            Fit(); yield return new WaitForEndOfFrame(); Capture(false); Capture(true);
            Select("Got it  ·  Back to tour menu"); Select("Got it  ·  Back to tour menu");
            Check(menu.ScreenName=="Controls","Closing fade retains help until completion");
            yield return new WaitForSecondsRealtime(.2f);
            Check(menu.ScreenName == "Locations" && PlayerPrefs.GetInt(CampusMenu.ControlsSeenPreference, 0) == 1, "Acknowledgement saves and returns to previous menu");
            FirstRun.SetValue(menu, false); menu.ConfigureMode(); yield return null;
            Check(menu.ScreenName == "Locations", "Acknowledged startup does not reopen guide");
            VR.SetValue(viewer, false); menu.ConfigureMode();
            menu.OpenControls(); yield return new WaitForSecondsRealtime(.25f); Fit();
            Check(menu.Canvas.renderMode == RenderMode.ScreenSpaceOverlay && menu.Canvas.GetComponentsInChildren<BoxCollider>().All(b => !b.enabled), "Desktop help uses original flat overlay, no stale VR hitboxes");
            Debug.Log("FLH_CONTROLLER_GUIDE_TEST_OK: reference-matched Touch Plus hand layouts, glyph alignment, Menu/Meta locations, labelled right-trigger side inset; existing button/hover/fades, flat canvas/headset following, current bindings, acknowledgement, text fit, ray targets, pause/blocking, page memory and FSR regression passed. No APK built; physical Quest hardware untested.");
        }
        void Capture(bool fullScreen)
        {
            var camera = viewer.viewCamera; var beforeTarget = camera.targetTexture; var beforeActive = RenderTexture.active;
            var canvas = viewer.Menu.Canvas; var beforeMode = canvas.renderMode; float beforeDistance = canvas.planeDistance;
            Vector3 beforePosition=canvas.transform.position, beforeScale=canvas.transform.localScale; Quaternion beforeRotation=canvas.transform.rotation;
            var rt = new RenderTexture(1280, 720, 24); rt.Create();
            Texture2D image = null;
            try
            {
                camera.targetTexture = rt;
                if (fullScreen) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; }
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
                image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
                File.WriteAllBytes("C:/Users/ASUS/Documents/Codex/2026-10-10/referenced-chatgpt-conversation-this-is-an/outputs/FLH27-Controller-Guide" + (fullScreen ? ".png" : "-VR-Layout.png"), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = beforeTarget; RenderTexture.active = beforeActive;
                canvas.renderMode = beforeMode; canvas.planeDistance = beforeDistance; viewer.Menu.ConfigureMode();
                if(beforeMode==RenderMode.WorldSpace) { canvas.transform.SetPositionAndRotation(beforePosition,beforeRotation); canvas.transform.localScale=beforeScale; }
                if (image != null) Destroy(image); rt.Release(); Destroy(rt);
            }
        }
        void Restore()
        {
            if (restored) return; restored = true;
            if (hadPreference) PlayerPrefs.SetInt(CampusMenu.ControlsSeenPreference, savedPreference);
            else PlayerPrefs.DeleteKey(CampusMenu.ControlsSeenPreference);
            PlayerPrefs.Save();
            if (viewer == null) return;
            VR.SetValue(viewer, savedVR); viewer.Menu?.ConfigureMode(); viewer.PauseForMenu(); viewer.enabled = savedEnabled;
        }
        void OnDestroy() => Restore();
    }
}
