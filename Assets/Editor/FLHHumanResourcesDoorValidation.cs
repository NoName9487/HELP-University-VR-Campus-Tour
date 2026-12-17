using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHHumanResourcesDoorValidation
    {
        const string Armed = "FLH27.HumanResourcesDoorTest";
        static FLHHumanResourcesDoorValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test Human Resources doorway in Play Mode")]
        public static void Test()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            FLHCentreValidation.PrepareAndValidate();
            var catalog = CampusCatalog.Load();
            var door = catalog.doors.Single(d => d.id == "f4-human-resources-door");
            FLHDoorValidation.Check(door.startSeconds == 8.5f && door.endSeconds == 16f && !door.entryOnly, "Human Resources entry/exit configured");
            FLHDoorValidation.Check(door.exitLabel == "Exit Office" && door.exitStartSeconds == 4 && door.exitUntilEnd, "Confirmed inside doorway exit through video end");
            FLHDoorValidation.Check(door.entryLabel == "Enter Office" && door.roomTypeLabel == "Office", "Correct office labels");
            FLHDoorValidation.Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHHumanResourcesDoorTestRunner>().viewer = viewer;
        }
    }

    public sealed class FLHHumanResourcesDoorTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        // Shared doorway checks; defaults retain the Human Resources regression route.
        public string FloorId = "4", WalkwayId = "f4-walkway", OfficeId = "f4-human-resources", DoorId = "f4-human-resources-door";
        public string LogPrefix = "FLH_HR", PreviewPrefix = "FLH27-HR";
        public int NativeWidth = 5760;
        public double EntryStart = 8.5, EntryEnd = 16, EntrySample = 11, ReturnFallback = 11, ExitStart = 4, ExitSample = 6;
        public float EntryYaw = 39, ExitYaw = -125;
        public string EntryCaption = "Enter Office", ExitCaption = "Exit Office", RoomType = "Office";
        public double EntryOffset1 = 1.2, EntryOffset2 = 2.3;
        bool AtTestDoor => viewer.Doors.Visible && viewer.Doors.ActiveDoor?.id == DoorId;
        bool savedOverride;
        FieldInfo inputOverride;
        static void Check(bool passed, string label) => FLHDoorValidation.Check(passed, label);
        IEnumerator Start()
        {
            Application.runInBackground = true;
            inputOverride = typeof(FLHViewer).GetField("smokeTesting", BindingFlags.Instance | BindingFlags.NonPublic);
            savedOverride = (bool)inputOverride.GetValue(viewer); inputOverride.SetValue(viewer, true);
            // Flatten nested iterators so every assertion failure restores input and is reported.
            var stack = new Stack<IEnumerator>(); stack.Push(Run());
            while (stack.Count > 0)
            {
                object next;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    next = stack.Peek().Current;
                }
                catch (Exception error) { Debug.LogError(LogPrefix + "_DOOR_TEST_FAILED: " + error); Restore(); yield break; }
                if (next is IEnumerator nested) stack.Push(nested); else yield return next;
            }
            Restore();
        }
        IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 40;
            while ((!viewer.Ready || viewer.Seeking || !viewer.SmoothReverse.Prepared) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(viewer.Ready && !viewer.Seeking && viewer.SmoothReverse.Prepared, "Forward/reverse ready");
            yield return new WaitForEndOfFrame();
        }
        IEnumerator Select(string floor, string id)
        {
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor(floor);
            Check(viewer.Menu.ChooseLocation(id), "Menu selects " + id);
            yield return Ready();
        }
        IEnumerator Seek(double seconds)
        {
            viewer.ForwardStick(0); viewer.PauseForMenu();
            yield return null;
            viewer.Seek(seconds);
            yield return Ready();
            float deadline = Time.realtimeSinceStartup + 5;
            while (Math.Abs(viewer.TimeSeconds - seconds) >= .12 && Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForEndOfFrame();
            Check(Math.Abs(viewer.TimeSeconds - seconds) < .12, "Seek to " + seconds + "; actual=" + viewer.TimeSeconds + "; status=" + viewer.Status + "; menu=" + viewer.MenuOpen);
        }
        IEnumerator Transition(string id, double expected)
        {
            int count = viewer.LocationPresentations;
            var held = RenderSettings.skybox.GetTexture("_MainTex");
            Check(viewer.LoadingLocation && held != viewer.videoTexture, "Keep old image while destination decodes");
            float deadline = Time.realtimeSinceStartup + 40;
            while (viewer.LoadingLocation && Time.realtimeSinceStartup < deadline)
            {
                Check(viewer.LocationPresentations == count && RenderSettings.skybox.GetTexture("_MainTex") == held, "No intermediate/black panorama shown");
                yield return null;
            }
            yield return Ready();
            Check(viewer.CurrentLocationId == id && !viewer.Playing && viewer.LocationPresentations == count + 1 && Math.Abs(viewer.PresentedLocationTime - expected) < .12, "One correct paused destination presentation");
        }
        void CheckHitbox(Button button)
        {
            var collider = button.GetComponent<BoxCollider>(); collider.enabled = true;
            Physics.SyncTransforms();
            Vector3 centre = collider.transform.TransformPoint(collider.center);
            Check(collider.Raycast(new Ray(centre - collider.transform.forward * .15f, collider.transform.forward), out _, .3f), "Controller hitbox matches button");
            collider.enabled = viewer.IsVR;
        }
        string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        IEnumerator CheckOffice(bool original)
        {
            int width = original && WalkwayId != "f4-walkway" ? NativeWidth : 3840;
            Check(viewer.UsingOriginal == original && viewer.Player.width == width, "Correct walkway source size");
            yield return Seek(EntryStart > 0 ? EntryStart - 2 : EntryEnd + 2);
            Check(!AtTestDoor, "This room's panel hidden away from linked doorway");
            if (EntryStart > 0) { yield return Seek(EntryStart - .1); Check(!AtTestDoor, "This room's panel hidden before approach"); }
            yield return Seek(EntryStart + .05); Check(AtTestDoor, "Correct panel appears at room approach");
            yield return Seek(EntrySample);
            Check(viewer.Doors.ActiveDoor.id == DoorId && Caption(viewer.Doors.EnterButton) == EntryCaption, "Correct entry caption and destination");
            var labels = viewer.Doors.Canvas.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
            Check(labels.Contains(viewer.Menu.Catalog.FindLocation(OfficeId).name) && labels.Contains(RoomType), "Real title and room subtitle");
            var info = ClassroomDoorPanel.BuildInfo(viewer.Doors.ActiveDoor, viewer.Menu.Catalog.FindLocation(OfficeId));
            Check(info.Contains("Block F / Floor " + FloorId) && info.Contains(RoomType) && !info.Contains("Capacity") && !info.Contains("Opening hours") && (RoomType == "Classroom" ? !info.Contains("recorded office") : !info.Contains("recorded classroom")), "Accurate room information only");
            foreach (var text in viewer.Doors.Canvas.GetComponentsInChildren<Text>())
                Check(text.preferredHeight <= text.rectTransform.rect.height + .5f, "Door panel text fits: " + text.text);
            CheckHitbox(viewer.Doors.EnterButton);
            if (original)
            {
                float popupYaw = viewer.Doors.Canvas.transform.eulerAngles.y;
                SetYaw(popupYaw); yield return new WaitForEndOfFrame(); Capture(PreviewPrefix + "-Door-Panel.png");
                Vector3 position = viewer.Doors.Canvas.transform.position;
                SetYaw(EntryYaw + 90); yield return new WaitForEndOfFrame();
                Check(Vector3.Distance(position, viewer.Doors.Canvas.transform.position) < .001f, "Panel stays at doorway when looking away");
                SetYaw(EntryYaw);
            }
            viewer.Doors.Dismiss(); yield return new WaitForEndOfFrame();
            Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Dismiss blocks stale entry");
            viewer.Doors.Reopen(); yield return new WaitForEndOfFrame();
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Menu blocks office entry");
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            Check(viewer.Doors.Visible, "Panel returns after menu closes");
            yield return Seek(Math.Min(EntryEnd - .1, viewer.Duration - .15)); Check(AtTestDoor, "Correct panel while passing room door");
            if (EntryEnd < viewer.Duration)
            {
                yield return Seek(EntryEnd + .05); Check(!AtTestDoor, "This room's panel hidden after passing");
            }
            else
            {
                yield return Seek(viewer.Duration - .15); viewer.TogglePlay();
                yield return new WaitForSecondsRealtime(.6f);
                Check(!viewer.Playing && AtTestDoor, "Final doorway panel stays available when walkway finishes");
            }
            viewer.ForwardStick(0); viewer.ForwardStick(-1); yield return Ready();
            float deadline = Time.realtimeSinceStartup + 2;
            while (viewer.TimeSeconds > EntryEnd - .8 && Time.realtimeSinceStartup < deadline) { viewer.ForwardStick(-1); yield return null; }
            Check(viewer.Rewinding && viewer.TimeSeconds < EntryEnd - .1 && AtTestDoor, "Smooth backward playback restores correct room panel");
            double enteredAt = EntryStart + (original ? EntryOffset1 : EntryOffset2);
            viewer.ForwardStick(0); yield return Seek(enteredAt);
            enteredAt = viewer.TimeSeconds;
            var target = viewer.Doors.EnterButton.GetComponent<FLHRayTarget>();
            target.Select(viewer.Doors.EnterButton.transform.position);
            viewer.ForwardStick(1); Check(!viewer.Playing, "Held movement blocked during entry");
            yield return Transition(OfficeId, 0);
            Check(viewer.Player.width == NativeWidth && !viewer.Doors.Visible && !viewer.Doors.ReturnVisible, "Real native office loads paused; exit waits for doorway approach");
            yield return CheckExit(original, enteredAt);
            Debug.Log(LogPrefix + "_DOOR_SOURCE_OK: " + (original ? "native" : "compatible") + "; timing, info, hitbox, reverse, menu blocking and office entry passed.");
        }
        IEnumerator CheckExit(bool original, double returnTime)
        {
            if (!original)
            {
                typeof(FLHViewer).GetField("usingOriginal", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, false);
                viewer.Player.url = Path.Combine(Application.streamingAssetsPath, viewer.videoFile); viewer.Reload();
                yield return Ready();
            }
            Check(viewer.UsingOriginal == original && viewer.Player.width == (original ? NativeWidth : 3840), "Office exit uses native/compatible source");
            yield return Seek(ExitStart - .2);
            Check(!viewer.Doors.ReturnVisible && !viewer.Doors.ReturnToWalkway(), "Exit hidden before approach");
            yield return Seek(ExitStart + .05);
            Check(viewer.Doors.ReturnVisible && Caption(viewer.Doors.ReturnButton) == ExitCaption, "Correct room exit appears on approach");
            Check(!viewer.Doors.Visible && viewer.Doors.ReturnCanvas.GetComponentsInChildren<Button>().Length == 1, "Only exit button, no office info panel");
            CheckHitbox(viewer.Doors.ReturnButton);
            yield return Seek(ExitSample); SetYaw(ExitYaw); yield return new WaitForEndOfFrame();
            if (original) Capture(PreviewPrefix + (RoomType == "Classroom" ? "-Classroom-Exit.png" : "-Office-Exit.png"));
            Vector3 position = viewer.Doors.ReturnCanvas.transform.position;
            SetYaw(ExitYaw + 90); yield return new WaitForEndOfFrame();
            Check(Vector3.Distance(position, viewer.Doors.ReturnCanvas.transform.position) < .001f, "Exit remains anchored at the inside door");
            SetYaw(ExitYaw);
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            Check(!viewer.Doors.ReturnVisible && !viewer.Doors.ReturnToWalkway(), "Menu blocks office exit");
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            Check(viewer.Doors.ReturnVisible, "Closing menu restores office exit");
            yield return Seek(ExitStart + .7); viewer.ForwardStick(0); viewer.ForwardStick(-1); yield return Ready();
            float deadline = Time.realtimeSinceStartup + 2;
            while (viewer.TimeSeconds > ExitStart - .2 && Time.realtimeSinceStartup < deadline) { viewer.ForwardStick(-1); yield return null; }
            Check(viewer.Rewinding && viewer.TimeSeconds < ExitStart && !viewer.Doors.ReturnVisible, "Reversing away hides exit");
            viewer.ForwardStick(0); yield return Seek(ExitSample);
            Check(viewer.Doors.ReturnVisible, "Returning to door restores exit");
            yield return Seek(viewer.Duration - .2); viewer.TogglePlay();
            yield return new WaitForSecondsRealtime(.7f);
            Check(!viewer.Playing && viewer.TimeSeconds > viewer.Duration - .15 && viewer.Doors.ReturnVisible, "Exit stays available through video end");
            viewer.Doors.ReturnButton.GetComponent<FLHRayTarget>().Select(viewer.Doors.ReturnButton.transform.position);
            yield return Transition(WalkwayId, returnTime);
            Check(Math.Abs(viewer.TimeSeconds - returnTime) < .12 && AtTestDoor && Caption(viewer.Doors.EnterButton) == EntryCaption, "Exit restores exact entry spot paused with correct room entry panel");
            Debug.Log(LogPrefix + "_OFFICE_EXIT_SOURCE_OK: " + (original ? "native" : "compatible") + "; end/reverse/menu, hitbox, single presentation and remembered walkway time=" + returnTime);
        }
        IEnumerator Run()
        {
            yield return Ready();
            yield return Select(FloorId, WalkwayId); yield return CheckOffice(true);
            yield return Select(FloorId, WalkwayId);
            typeof(FLHViewer).GetField("usingOriginal", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, false);
            viewer.Player.url = Path.Combine(Application.streamingAssetsPath, viewer.videoFile); viewer.Reload();
            yield return Ready(); yield return CheckOffice(false);
            yield return Select(FloorId, OfficeId); yield return Seek(ExitSample);
            Check(viewer.Doors.ReturnVisible && Caption(viewer.Doors.ReturnButton) == ExitCaption, "Direct menu entry also gets correct room exit");
            Check(viewer.Doors.ReturnToWalkway(), "Direct office entry can exit"); yield return Transition(WalkwayId, ReturnFallback);
            // Shared panel labels must revert for the existing FLH 2.7 classroom.
            var flhDoor = viewer.Menu.Catalog.doors.Single(d => d.id == "f2-flh27-door");
            yield return Select("2", "f2-walkway"); yield return Seek(flhDoor.walkwayReturnSeconds);
            Check(viewer.Doors.Visible && Caption(viewer.Doors.EnterButton) == "Enter Classroom", "Existing classroom caption restored");
            Check(viewer.Doors.Canvas.GetComponentsInChildren<Text>().Any(t => t.text == "Classroom"), "Existing classroom subtitle restored");
            Check(viewer.Doors.Enter(), "Existing classroom entry works"); yield return Transition("flh27", 0);
            yield return Seek(12); Check(viewer.Doors.ReturnVisible && Caption(viewer.Doors.ReturnButton) == "Exit Classroom", "Existing classroom exit preserved");
            Check(viewer.Doors.ReturnToWalkway(), "Existing classroom return works"); yield return Transition("f2-walkway", flhDoor.walkwayReturnSeconds);
            if (OfficeId != "f4-human-resources")
            {
                yield return Select("4", "f4-human-resources"); yield return Seek(6);
                Check(viewer.Doors.ReturnVisible && Caption(viewer.Doors.ReturnButton) == "Exit Office", "Human Resources exit remains linked");
                var hrDoor = viewer.Menu.Catalog.doors.Single(d => d.id == "f4-human-resources-door");
                Check(viewer.Doors.ReturnToWalkway(), "Human Resources exit still works");
                yield return Transition("f4-walkway", hrDoor.walkwayReturnSeconds);
                Check(viewer.Doors.ActiveDoor?.id == "f4-human-resources-door", "Human Resources entry still linked");
            }
            yield return Select(FloorId, WalkwayId); yield return Seek(EntrySample); SetYaw(EntryYaw);
            yield return new WaitForEndOfFrame(); Capture(PreviewPrefix + "-Door-Panel.png");
            yield return Select(FloorId, OfficeId); yield return Seek(ExitSample); SetYaw(ExitYaw);
            yield return new WaitForEndOfFrame(); Capture(PreviewPrefix + (RoomType == "Classroom" ? "-Classroom-Exit.png" : "-Office-Exit.png"));
            Debug.Log(LogPrefix + "_DOOR_TEST_OK: native/compatible " + RoomType.ToLowerInvariant() + " entry/exit, timing through end, panorama anchoring, reverse, dismissal, menu blocking, single presentation, exact walkway return, direct-entry fallback and existing doors passed. No APK built; Quest hardware untested.");
        }
        void SetYaw(float yaw)
        {
            typeof(FLHViewer).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, yaw);
            typeof(FLHViewer).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, 0f);
        }
        void Capture(string name)
        {
            var camera = viewer.viewCamera; var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24); target.Create();
            camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine("C:/Users/ASUS/Documents/Codex/2026-10-10/referenced-chatgpt-conversation-this-is-an/outputs", name), image.EncodeToPNG());
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive; Destroy(image); target.Release(); Destroy(target);
        }
        void Restore()
        {
            if (viewer == null) return;
            if (viewer.Player != null && viewer.Player.isActiveAndEnabled) viewer.PauseForMenu();
            inputOverride?.SetValue(viewer, savedOverride);
        }
        void OnDestroy() => Restore();
    }
}
