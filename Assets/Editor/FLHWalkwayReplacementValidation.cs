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
    public static class FLHWalkwayReplacementValidation
    {
        const string Armed = "FLH27.Walkways20261026";
        const string PopupOnly = "FLH27.CICPopupOnly";
        const string ExitsOnly = "FLH27.DoorAnchoredExitsOnly";
        static FLHWalkwayReplacementValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test door-anchored classroom and office exits")]
        public static void TestExits()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            SessionState.SetBool(ExitsOnly, true); Test();
        }
        [MenuItem("FLH 2.7/Test CIC door-anchored panel")]
        public static void TestPopup()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            SessionState.SetBool(PopupOnly, true); Test();
        }
        [MenuItem("FLH 2.7/Test updated walkways and all door links")]
        public static void Test()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            AssetDatabase.Refresh();
            var catalog = CampusCatalog.Load();
            var floors = catalog.blocks.Single(b => b.id == "F").floors;
            Check(string.Join(",", floors.Select(f => f.id)) == "1,2,3,4", "Floors 1,2,3,4 in order");
            Check(floors.Single(f => f.id == "3").locations.Length == 1 && floors.Single(f => f.id == "3").locations[0].id == "f3-walkway", "Floor 3 walkway only, no invented room tours");
            foreach (int floor in new[] { 1, 2, 3 })
            {
                var location = catalog.FindLocation("f" + floor + "-walkway");
                foreach (var resource in new[] { location.poster, location.thumbnail })
                {
                    string path = "Assets/Resources/" + resource + ".png";
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    Check(importer != null, "Real walkway preview exists: " + path);
                    importer.maxTextureSize = 4096; importer.npotScale = TextureImporterNPOTScale.None;
                    importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                var poster = Resources.Load<Texture2D>(location.poster);
                Check(poster.width == 3840 && poster.height == 1920, "Full-resolution poster: " + location.id);
                foreach (string path in new[] { "SourceFootage/" + location.original, "SourceFootage/f" + floor + "-walkway-reverse-original.mp4", "Assets/StreamingAssets/" + location.video, "Assets/StreamingAssets/f" + floor + "-walkway-reverse.mp4" })
                    Check(File.Exists(path), "Forward/reverse file: " + path);
            }
            foreach (var group in catalog.doors.GroupBy(d => d.walkwayId))
            {
                var doors = group.OrderBy(d => d.startSeconds).ToArray();
                for (int i = 1; i < doors.Length; i++) Check(doors[i - 1].endSeconds <= doors[i].startSeconds, "No overlapping entrance panels: " + group.Key);
            }
            Check(catalog.doors.Count(d => d.walkwayId == "f1-walkway") == 6, "Floor 1 rooms linked on both passes");
            Check(catalog.doors.Count(d => d.walkwayId == "f2-walkway") == 4, "Floor 2 rooms linked on both passes");
            foreach (var door in catalog.doors)
            {
                Check(door.entryTrack != null && door.entryTrack.Length >= 2, "Measured doorway track: " + door.id);
                Check(door.entryTrack[0].seconds <= door.startSeconds && door.entryTrack.Last().seconds >= door.endSeconds - .001f,
                    "Door track covers whole approach: " + door.id);
                for (int i = 0; i < door.entryTrack.Length; i++)
                {
                    var key = door.entryTrack[i];
                    Check(!float.IsNaN(key.yaw) && !float.IsInfinity(key.yaw) && !float.IsNaN(key.pitch) &&
                        !float.IsInfinity(key.pitch) && Mathf.Abs(key.pitch) < 70 && (i == 0 || key.seconds > door.entryTrack[i - 1].seconds),
                        "Finite, ordered doorway keys: " + door.id);
                }
                Check(door.exitTrack != null && door.exitTrack.Length >= 2 && door.exitTrack[0].seconds <= door.exitStartSeconds,
                    "Inside exit has measured door bearings: " + door.id);
                for (int i = 0; i < door.exitTrack.Length; i++)
                {
                    var key = door.exitTrack[i];
                    Check(!float.IsNaN(key.yaw) && !float.IsInfinity(key.yaw) && !float.IsNaN(key.pitch) &&
                        !float.IsInfinity(key.pitch) && Mathf.Abs(key.pitch) < 70 && (i == 0 || key.seconds > door.exitTrack[i - 1].seconds),
                        "Finite, ordered exit door keys: " + door.id);
                }
            }
            foreach (var group in catalog.doors.GroupBy(d => d.classroomId))
                Check(group.Select(d => JsonUtility.ToJson(new ExitKeys { keys = d.exitTrack })).Distinct().Count() == 1,
                    "Same inside door regardless of entry approach: " + group.Key);
            var seam = new CampusDoor { entryTrack = new[] { new CampusDoorPose { seconds = 0, yaw = 350 }, new CampusDoorPose { seconds = 1, yaw = 10 } } };
            Check(Quaternion.Angle(seam.EntryRotationAt(.5), Quaternion.identity) < .01f, "Door bearing interpolates across the panorama seam without spinning");
            seam.exitTrack = seam.entryTrack;
            Check(Quaternion.Angle(seam.ExitRotationAt(.5), Quaternion.identity) < .01f, "Exit bearing also interpolates the panorama seam");
            FLHDoorValidation.Validate();
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            var runner = viewer.gameObject.AddComponent<FLHWalkwayReplacementTestRunner>();
            runner.viewer = viewer; runner.PopupOnly = SessionState.GetBool(PopupOnly, false); SessionState.EraseBool(PopupOnly);
            runner.ExitsOnly = SessionState.GetBool(ExitsOnly, false); SessionState.EraseBool(ExitsOnly);
        }
        [Serializable] sealed class ExitKeys { public CampusDoorPose[] keys; }
        public static void Check(bool passed, string message) { if (!passed) throw new Exception("Updated walkways: " + message); }
    }
    public sealed class FLHWalkwayReplacementTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        public bool PopupOnly;
        public bool ExitsOnly;
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo InputOverride = typeof(FLHViewer).GetField("smokeTesting", Hidden);
        static readonly FieldInfo Original = typeof(FLHViewer).GetField("usingOriginal", Hidden);
        const string PreviewDir = "C:/Users/ASUS/Documents/Codex/2026-10-10/referenced-chatgpt-conversation-this-is-an/outputs/Door-Anchors-20261026";
        bool savedOverride;
        static void Check(bool passed, string message) => FLHWalkwayReplacementValidation.Check(passed, message);
        IEnumerator Start()
        {
            Application.runInBackground = true; Directory.CreateDirectory(PreviewDir);
            savedOverride = (bool)InputOverride.GetValue(viewer); InputOverride.SetValue(viewer, true);
            var stack = new Stack<IEnumerator>(); stack.Push(Run());
            try
            {
                while (stack.Count > 0)
                {
                    object next;
                    try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } next = stack.Peek().Current; }
                    catch (Exception error) { Debug.LogError("FLH_UPDATED_WALKWAYS_TEST_FAILED: " + error); yield break; }
                    if (next is IEnumerator nested) stack.Push(nested); else yield return next;
                }
            }
            finally { viewer.PauseForMenu(); InputOverride.SetValue(viewer, savedOverride); }
        }
        IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 40;
            while ((!viewer.Ready || viewer.Seeking || !viewer.SmoothReverse.Prepared) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(viewer.Ready && !viewer.Seeking && viewer.SmoothReverse.Prepared, "Forward/reverse prepared: " + viewer.CurrentLocationId + "; " + viewer.Status);
            yield return new WaitForEndOfFrame();
        }
        IEnumerator Select(string id)
        {
            var floor = viewer.Menu.Catalog.blocks.Single(b => b.id == "F").floors.Single(f => f.locations.Any(l => l.id == id));
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor(floor.id);
            Check(viewer.Menu.ChooseLocation(id), "Menu selects " + id); yield return Ready();
        }
        IEnumerator Compatible()
        {
            viewer.PauseForMenu(); Original.SetValue(viewer, false);
            viewer.Player.url = Path.Combine(Application.streamingAssetsPath, viewer.videoFile); viewer.Reload();
            yield return Ready(); Check(!viewer.UsingOriginal, "Compatible source selected");
        }
        IEnumerator Seek(double time)
        {
            viewer.ForwardStick(0); viewer.PauseForMenu(); yield return null;
            viewer.Seek(time); yield return Ready();
            float deadline = Time.realtimeSinceStartup + 5;
            while (Math.Abs(viewer.TimeSeconds - time) >= .12 && Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForEndOfFrame();
            Check(Math.Abs(viewer.TimeSeconds - time) < .12, "Seek " + time + "; actual=" + viewer.TimeSeconds);
        }
        IEnumerator Transition(string id, double time)
        {
            int count = viewer.LocationPresentations;
            var held = RenderSettings.skybox.GetTexture("_MainTex");
            Check(viewer.LoadingLocation && held != viewer.videoTexture, "Destination decodes offscreen");
            float deadline = Time.realtimeSinceStartup + 40;
            while (viewer.LoadingLocation && Time.realtimeSinceStartup < deadline)
            {
                Check(viewer.LocationPresentations == count && RenderSettings.skybox.GetTexture("_MainTex") == held, "No intermediate panorama flash");
                yield return null;
            }
            yield return Ready();
            Check(viewer.CurrentLocationId == id && !viewer.Playing && viewer.LocationPresentations == count + 1 && Math.Abs(viewer.PresentedLocationTime - time) < .12, "Single paused presentation at exact destination time");
        }
        IEnumerator Playback(bool native, double expectedDuration)
        {
            Check(viewer.Player.width == 3840 && viewer.Player.height == 1920 && viewer.UsingOriginal == native, "4K source selected");
            Check(Math.Abs(viewer.Duration - expectedDuration) < .12, "New recording duration");
            Check(viewer.videoTexture.width == 3840 && viewer.SmoothReverse.TargetTexture.width == 3840, "Native-size render targets");
            Check(Math.Abs(viewer.Player.frameRate - (native ? 120000.0 / 1001 : 30)) < .1 && Math.Abs(viewer.Player.frameRate - viewer.SmoothReverse.Player.frameRate) < .1, "Forward/reverse frame rates match");
            yield return Seek(5); double before = viewer.TimeSeconds;
            viewer.ForwardStick(0); viewer.ForwardStick(1); yield return new WaitForSecondsRealtime(.85f);
            Check(viewer.Playing && viewer.TimeSeconds > before + .35, "Forward stick plays");
            viewer.ForwardStick(0); yield return new WaitForSecondsRealtime(.2f); Check(!viewer.Playing, "Release pauses");
            before = viewer.TimeSeconds; long frames = viewer.SmoothReverse.DecodedFrames; int seeks = viewer.SmoothReverse.SeekOperations;
            viewer.ForwardStick(-1); yield return Ready(); yield return new WaitForSecondsRealtime(.85f);
            Check(viewer.Rewinding && viewer.TimeSeconds < before - .35 && viewer.SmoothReverse.SeekOperations - seeks <= 1 && viewer.SmoothReverse.DecodedFrames - frames > 15, "Continuous smooth reverse, no repeated seeking");
            viewer.ForwardStick(0); yield return new WaitForSecondsRealtime(.2f);
            viewer.Menu.OpenMap(); viewer.ForwardStick(1); yield return null;
            Check(!viewer.Playing, "Menu blocks movement"); viewer.Menu.Toggle();
        }
        void Aim(float yaw)
        {
            typeof(FLHViewer).GetField("yaw", Hidden).SetValue(viewer, yaw);
            typeof(FLHViewer).GetField("pitch", Hidden).SetValue(viewer, 0f);
        }
        void AimAtDoor(bool exit = false)
        {
            var rotation = (exit ? viewer.Doors.ReturnCanvas : viewer.Doors.Canvas).transform.eulerAngles;
            Aim(rotation.y);
            typeof(FLHViewer).GetField("pitch", Hidden).SetValue(viewer, Mathf.DeltaAngle(0, rotation.x));
        }
        static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        IEnumerator Door(CampusDoor door, bool native)
        {
            yield return Select(door.walkwayId); if (!native) yield return Compatible();
            if (door.startSeconds > 0) { yield return Seek(door.startSeconds - .15); Check(viewer.Doors.ActiveDoor?.id != door.id, "Entrance hidden before approach"); }
            yield return Seek(door.startSeconds + .08); Check(viewer.Doors.ActiveDoor?.id == door.id && viewer.Doors.Visible, "Entrance appears on approach: " + door.id);
            CheckEntryAtDoor();
            foreach (var key in door.entryTrack)
            {
                yield return Seek(Math.Min(viewer.Duration - .2, Math.Min(door.endSeconds - .08, Math.Max(door.startSeconds + .08, key.seconds))));
                CheckEntryAtDoor();
            }
            yield return Seek(door.walkwayReturnSeconds + (native ? .31 : .41));
            double entered = viewer.TimeSeconds;
            Check(viewer.Doors.ActiveDoor?.id == door.id && Caption(viewer.Doors.EnterButton) == (door.entryLabel ?? "Enter Classroom"), "Correct room and entry button");
            foreach (var text in viewer.Doors.Canvas.GetComponentsInChildren<Text>()) Check(text.preferredHeight <= text.rectTransform.rect.height + .5f, "Door info readable: " + text.text);
            if (native)
            {
                AimAtDoor(); yield return null; Capture(door.id + "-entry.png");
            }
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame(); Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Menu blocks entry");
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            var box = viewer.Doors.EnterButton.GetComponent<BoxCollider>(); box.enabled = true; Physics.SyncTransforms();
            var centre = box.transform.TransformPoint(box.center);
            Check(box.Raycast(new Ray(centre - box.transform.forward * .15f, box.transform.forward), out _, .3f), "Controller button hitbox"); box.enabled = viewer.IsVR;
            viewer.Doors.EnterButton.GetComponent<FLHRayTarget>().Select(centre); yield return Transition(door.classroomId, 0);
            if (!native) yield return Compatible();
            if (door.exitStartSeconds > 0) { yield return Seek(door.exitStartSeconds - .15); Check(!viewer.Doors.ReturnVisible, "Exit hidden before inside door"); }
            yield return Seek(door.exitStartSeconds + .5);
            Check(viewer.Doors.ReturnVisible && Caption(viewer.Doors.ReturnButton) == (door.exitLabel ?? "Exit Classroom"), "Correct exit button");
            Check(viewer.Doors.ReturnCanvas.GetComponentsInChildren<Button>().Length == 1 && !viewer.Doors.Visible, "Exit only, no room info");
            CheckExitAtDoor(door);
            if (native) { AimAtDoor(true); yield return null; Capture(door.id + "-exit.png"); }
            yield return Seek(viewer.Duration - .15); Check(viewer.Doors.ReturnVisible, "Exit remains available through end");
            viewer.Doors.ReturnButton.GetComponent<FLHRayTarget>().Select(Vector3.zero); yield return Transition(door.walkwayId, entered);
            Check(viewer.Doors.ActiveDoor?.id == door.id && Math.Abs(viewer.TimeSeconds - entered) < .12, "Exact remembered walkway point and approach restored: " + door.id);
            Debug.Log("FLH_UPDATED_DOOR_OK: " + door.id + "; source=" + (native ? "native" : "compatible") + "; remembered=" + entered.ToString("F3"));
        }
        IEnumerator Run()
        {
            yield return Ready();
            if (!PopupOnly) yield return ExitAnchoring();
            if (ExitsOnly)
            {
                yield return Select("flh27"); yield return Seek(12); AimAtDoor(true); yield return null;
                Capture("Exit-flh27-ready-to-test.png");
                Debug.Log("FLH_EXIT_DOOR_ANCHORS_TEST_OK: all six classroom/office exits passed native/compatible timeline tracks, pause/head independence, forward/reverse, PC/controller rays, menu blocking and through-end availability. No APK built; Quest hardware not tested.");
                yield break;
            }
            yield return CICVisibility();
            if (PopupOnly)
            {
                Debug.Log("FLH_CIC_POPUP_TEST_OK: video-time doorway anchoring, head independence, pause/forward/reverse/seek, continuous CIC turn, native/compatible entry and exact exit return passed. No APK built.");
                yield break;
            }
            double[] durations = { 63.605, 82.649, 70.629 };
            for (int floor = 1; floor <= 3; floor++)
            {
                yield return Select("f" + floor + "-walkway"); yield return Playback(true, durations[floor - 1]);
                yield return Compatible(); yield return Playback(false, durations[floor - 1]);
                Debug.Log("FLH_UPDATED_WALKWAY_OK: Floor " + floor + "; 4K native/compatible and continuous reverse passed.");
            }
            foreach (var door in viewer.Menu.Catalog.doors)
            {
                yield return Door(door, true);
                yield return Door(door, false);
            }
            foreach (var door in viewer.Menu.Catalog.doors.GroupBy(d => d.classroomId).Select(g => g.First()))
            {
                yield return Select(door.classroomId); yield return Seek(door.exitStartSeconds + .5);
                Check(viewer.Doors.ReturnToWalkway(), "Direct menu entry can exit"); yield return Transition(door.walkwayId, door.walkwayReturnSeconds);
            }
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("3");
            Debug.Log("FLH_UPDATED_WALKWAYS_TEST_OK: three new walkway recordings, native/compatible smooth reverse, all 11 approach links including Floor 4 regression, exact entry returns, direct-entry exits, controller targets and menu blocking passed. No APK built; Quest hardware not tested.");
        }
        IEnumerator ExitAnchoring()
        {
            foreach (var door in viewer.Menu.Catalog.doors.GroupBy(d => d.classroomId).Select(g => g.First()))
                foreach (bool native in new[] { true, false })
                {
                    yield return Select(door.classroomId); if (!native) yield return Compatible();
                    Check(door.exitTrack.Last().seconds >= viewer.Duration - .04, "Exit track covers recording end: " + door.classroomId);
                    for (int i = 0; i < door.exitTrack.Length; i++)
                    {
                        yield return Seek(Math.Min(viewer.Duration - .2, Math.Max(door.exitStartSeconds + .08, door.exitTrack[i].seconds)));
                        CheckExitAtDoor(door);
                        if (native && (i == 0 || i == door.exitTrack.Length / 2 || i == door.exitTrack.Length - 1))
                        { AimAtDoor(true); yield return null; Capture("Exit-" + door.classroomId + "-" + i + ".png"); }
                    }
                    var pose = viewer.Doors.ReturnCanvas.transform.rotation;
                    var position = viewer.Doors.ReturnCanvas.transform.position;
                    Aim(viewer.viewCamera.transform.eulerAngles.y + 110); yield return new WaitForEndOfFrame();
                    Check(Quaternion.Angle(pose, viewer.Doors.ReturnCanvas.transform.rotation) < .01f &&
                        Vector3.Distance(position, viewer.Doors.ReturnCanvas.transform.position) < .001f,
                        "Exit stays on its door while the user looks elsewhere: " + door.classroomId);
                    double motionStart = Math.Min(viewer.Duration - 1.4, door.exitStartSeconds + 1);
                    yield return Seek(motionStart); viewer.ForwardStick(1);
                    float until = Time.realtimeSinceStartup + .45f;
                    while (Time.realtimeSinceStartup < until)
                    { yield return new WaitForEndOfFrame(); if (viewer.Doors.ReturnVisible) CheckExitAtDoor(door); }
                    Check(viewer.Playing && viewer.TimeSeconds > motionStart + .15, "Forward playback with exit anchor");
                    viewer.ForwardStick(0); yield return Seek(motionStart + .8); viewer.ForwardStick(-1); yield return Ready();
                    until = Time.realtimeSinceStartup + .45f;
                    while (Time.realtimeSinceStartup < until)
                    { yield return new WaitForEndOfFrame(); if (viewer.Doors.ReturnVisible) CheckExitAtDoor(door); }
                    Check(viewer.Rewinding && viewer.TimeSeconds < motionStart + .6, "Reverse playback with exit anchor");
                    viewer.ForwardStick(0); yield return Seek(door.exitStartSeconds + .5); AimAtDoor(true); yield return null;
                    CheckExitAtDoor(door);
                    var button = viewer.Doors.ReturnButton;
                    var collider = button.GetComponent<BoxCollider>(); collider.enabled = true; Physics.SyncTransforms();
                    var centre = collider.transform.TransformPoint(collider.center);
                    var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                        { position = viewer.viewCamera.WorldToScreenPoint(centre) };
                    var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                    viewer.Doors.ReturnCanvas.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
                    Check(hits.Any(h => h.gameObject == button.gameObject), "Exit button selectable by PC mouse ray");
                    Check(Physics.Raycast(new Ray(viewer.viewCamera.transform.position, centre - viewer.viewCamera.transform.position), out var hit, 5) && hit.collider == collider,
                        "Controller ray hits door-anchored Exit button");
                    collider.enabled = viewer.IsVR;
                    viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
                    Check(!viewer.Doors.ReturnVisible && !viewer.Doors.ReturnToWalkway(), "Menu blocks exit");
                    viewer.Menu.Toggle(); yield return new WaitForEndOfFrame(); CheckExitAtDoor(door);
                    yield return Seek(viewer.Duration - .2); CheckExitAtDoor(door);
                    Debug.Log("FLH_EXIT_DOOR_ANCHOR_OK: " + door.classroomId + "; source=" + (native ? "native" : "compatible"));
                }
        }
        void CheckExitAtDoor(CampusDoor door)
        {
            Check(viewer.Doors.ReturnVisible && viewer.CurrentLocationId == door.classroomId, "Exit button available in correct room");
            Check(viewer.Doors.ReturnCanvas.GetComponentsInChildren<Button>().Length == 1 && !viewer.Doors.Visible, "Exit button only, no room info");
            var expected = door.ExitRotationAt(viewer.TimeSeconds);
            Check(Quaternion.Angle(expected, viewer.Doors.ReturnCanvas.transform.rotation) < .08f &&
                Vector3.Distance(viewer.viewCamera.transform.position + expected * Vector3.forward * 2.5f, viewer.Doors.ReturnCanvas.transform.position) < .003f,
                "Exit button centre follows the actual recorded doorway: " + door.classroomId);
        }
        IEnumerator CICVisibility()
        {
            foreach (bool native in new[] { true, false })
            {
                yield return Select("f2-walkway"); if (!native) yield return Compatible();
                yield return Seek(40.3); Check(!viewer.Doors.Visible, "CIC panel hidden before room approach");
                foreach (double time in new[] { 40.6, 41.4, 42.2, 44.9, 45.19, 45.25, 45.59, 45.65, 45.9, 46.05, 49.6, 50.1 })
                {
                    yield return Seek(time);
                    Check(viewer.Doors.Visible && viewer.Doors.ActiveDoor?.classroomId == "f2-corporate-information", "CIC popup throughout doorway/turn: " + time);
                    CheckEntryAtDoor();
                    if (native && (time == 42.2 || time == 44.9 || time == 46.05 || time == 49.6))
                    { AimAtDoor(); yield return null; Capture("CIC-door-anchored-" + time.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png"); }
                }
                var first = viewer.Menu.Catalog.doors.Single(d => d.id == "f2-corporate-information-door");
                var second = viewer.Menu.Catalog.doors.Single(d => d.id == "f2-corporate-information-return-door");
                Check(Quaternion.Angle(first.EntryRotationAt(45.6), second.EntryRotationAt(45.6)) < .01f, "Continuous bearing across two CIC approach records");
                Quaternion pose = viewer.Doors.Canvas.transform.rotation;
                var position = viewer.Doors.Canvas.transform.position;
                Aim(150); yield return null;
                Check(Quaternion.Angle(pose, viewer.Doors.Canvas.transform.rotation) < .01f && Vector3.Distance(position, viewer.Doors.Canvas.transform.position) < .001f,
                    "Head turn does not drag popup away from the door");
                yield return Seek(43); viewer.ForwardStick(1);
                float until = Time.realtimeSinceStartup + .6f;
                while (Time.realtimeSinceStartup < until) { yield return new WaitForEndOfFrame(); if (viewer.Doors.Visible) CheckEntryAtDoor(); }
                viewer.ForwardStick(0); yield return Seek(43.8); viewer.ForwardStick(-1); yield return Ready();
                until = Time.realtimeSinceStartup + .6f;
                while (Time.realtimeSinceStartup < until) { yield return new WaitForEndOfFrame(); if (viewer.Doors.Visible) CheckEntryAtDoor(); }
                Check(viewer.Rewinding && viewer.TimeSeconds < 43.5, "Door track follows continuous backward playback");
                viewer.ForwardStick(0); yield return null;
                yield return Seek(50.35); Check(!viewer.Doors.Visible, "CIC panel hides after passing room");
                yield return Seek(42.2); CheckEntryAtDoor(); AimAtDoor(); yield return null;
                double entered = viewer.TimeSeconds;
                var button = viewer.Doors.EnterButton;
                var collider = button.GetComponent<BoxCollider>(); collider.enabled = true; Physics.SyncTransforms();
                var centre = collider.transform.TransformPoint(collider.center);
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { position = viewer.viewCamera.WorldToScreenPoint(centre) };
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                viewer.Doors.Canvas.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
                Check(hits.Any(h => h.gameObject == button.gameObject), "CIC Enter Office selectable by normal PC mouse ray");
                Check(Physics.Raycast(new Ray(viewer.viewCamera.transform.position, centre - viewer.viewCamera.transform.position), out var hit, 5) && hit.collider == collider, "CIC controller ray reaches visible Enter Office");
                collider.enabled = viewer.IsVR;
                button.GetComponent<FLHRayTarget>().Select(centre); yield return Transition("f2-corporate-information", 0);
                Check(viewer.Doors.ReturnVisible, "CIC Exit Office available inside");
                Check(viewer.Doors.ReturnToWalkway(), "CIC Exit Office usable"); yield return Transition("f2-walkway", entered);
                CheckEntryAtDoor(); AimAtDoor(); yield return null;
                Capture("CIC-door-anchored-" + (native ? "native" : "compatible") + ".png");
                Debug.Log("FLH_CIC_DOOR_ANCHOR_OK: " + (native ? "native" : "compatible") + "; measured office door track, forward/reverse and head-independent; entry/exit returned to " + entered.ToString("F3"));
            }
        }
        void CheckEntryAtDoor()
        {
            var door = viewer.Doors.ActiveDoor;
            Check(door != null && viewer.Doors.Visible, "Entrance panel available at door");
            var expected = door.EntryRotationAt(viewer.TimeSeconds);
            Check(Quaternion.Angle(expected, viewer.Doors.Canvas.transform.rotation) < .08f,
                "Entrance rotation follows recorded doorway, not headset: " + door.id);
            var expectedPosition = viewer.viewCamera.transform.position + expected * Vector3.forward * 2.5f;
            Check(Vector3.Distance(expectedPosition, viewer.Doors.Canvas.transform.position) < .003f,
                "Entrance panel centre is on the measured doorway bearing: " + door.id);
        }
        void Capture(string name)
        {
            var camera = viewer.viewCamera; var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24); target.Create(); Texture2D picture = null;
            try
            {
                camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                picture = new Texture2D(1280, 720, TextureFormat.RGB24, false); picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); picture.Apply();
                File.WriteAllBytes(Path.Combine(PreviewDir, name), picture.EncodeToPNG());
            }
            finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; if (picture != null) Destroy(picture); target.Release(); Destroy(target); }
        }
    }
}
