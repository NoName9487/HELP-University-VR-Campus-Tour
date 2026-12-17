using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHDoorValidation
    {
        const string Armed = "FLH27.DoorTestArmed";
        static FLHDoorValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Validate classroom door configuration")]
        public static void Validate()
        {
            var catalog = CampusCatalog.Load();
            Check(catalog.doors != null && catalog.doors.Length > 0, "Door configuration exists");
            foreach (var door in catalog.doors)
            {
                Check(door.endSeconds > door.startSeconds && door.startSeconds >= 0, "Valid time window");
                Check(catalog.FindLocation(door.walkwayId)?.kind == "Walkway", "Walkway source exists");
                var room = catalog.FindLocation(door.classroomId);
                Check(room != null && !string.IsNullOrEmpty(room.video), "Classroom destination exists");
                Check(Resources.Load<Texture2D>(room.thumbnail) != null, "Real classroom thumbnail exists");
                Check(!door.Contains(door.walkwayId, door.startSeconds - .01), "Hidden before approach");
                Check(door.Contains(door.walkwayId, door.startSeconds), "Visible at start");
                Check(door.Contains(door.walkwayId, (door.startSeconds + door.endSeconds) / 2), "Visible within doorway window");
                Check(!door.Contains(door.walkwayId, door.endSeconds), "Hidden after passing");
                Check(!door.Contains(door.classroomId, 38), "Not triggered in classroom");
                Check(!door.Contains(door.walkwayId, double.NaN), "Invalid time rejected");
                if (door.entryOnly)
                    Check(!door.ContainsExit(door.classroomId, 0) && !door.ContainsExit(door.classroomId, 4) && !door.ContainsExit(door.classroomId, 100), "No unauthored office exit hotspot");
                else
                {
                    Check((door.exitUntilEnd || door.exitEndSeconds > door.exitStartSeconds) && door.exitStartSeconds >= 0, "Valid classroom exit window");
                    Check(door.ContainsExit(door.classroomId, door.exitStartSeconds), "Exit visible at configured start");
                    Check(!door.ContainsExit(door.classroomId, door.exitStartSeconds - .01), "Exit hidden before door appears");
                }
                if (door.id == "f2-flh27-door")
                {
                    Check(door.Contains(door.walkwayId, door.walkwayReturnSeconds), "FLH 2.7 doorway timing matches the active recording");
                    Check(door.ContainsExit(door.classroomId, 12) && door.ContainsExit(door.classroomId, 16) && door.ContainsExit(door.classroomId, 19.3), "FLH 2.7 exit through end preserved");
                }
                Check(!door.ContainsExit(door.walkwayId, 12) && !door.ContainsExit(door.classroomId, double.NaN), "Exit restricted to classroom");
                Check(door.Contains(door.walkwayId, door.walkwayReturnSeconds), "Direct-entry exit targets linked walkway doorway");
                var info = ClassroomDoorPanel.BuildInfo(door, room);
                Check(info.Contains(door.locationLabel), "Known location shown");
                Check(!info.Contains("60 students") && !info.Contains("10:00 PM"), "Reference facts not fabricated");
            }
            FLHJoystickValidation.Validate();
            Debug.Log("FLH_DOOR_CONFIG_OK: timing, real tour link, preview, known information and existing joystick bindings passed.");
        }
        [MenuItem("FLH 2.7/Test classroom door in Play Mode")]
        public static void TestInPlayMode()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            Validate();
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing tour scene is open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHDoorTestRunner>().viewer = viewer;
        }
        public static void Check(bool passed, string label)
        {
            if (!passed) throw new Exception("FLH door validation failed: " + label);
        }
    }

    public sealed class FLHDoorTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        readonly string captureDir = Path.GetFullPath("Validation/Door");
        IEnumerator Start()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(captureDir);
            var enumerator = Run();
            while (true)
            {
                object next;
                try { if (!enumerator.MoveNext()) yield break; next = enumerator.Current; }
                catch (Exception error) { Debug.LogError("FLH_DOOR_TEST_FAILED: " + error); yield break; }
                yield return next;
            }
        }
        IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 35;
            while ((!viewer.Ready || viewer.Seeking) && Time.realtimeSinceStartup < deadline) yield return null;
            FLHDoorValidation.Check(viewer.Ready && !viewer.Seeking, "Video prepared and seek settled");
            yield return null; yield return new WaitForEndOfFrame();
        }
        IEnumerator Seek(double seconds)
        {
            viewer.PauseForMenu(); viewer.Seek(seconds);
            yield return Ready();
            FLHDoorValidation.Check(Math.Abs(viewer.TimeSeconds - seconds) < .2, "Seek to " + seconds);
        }
        IEnumerator TransitionAt(double expected)
        {
            int before = viewer.LocationPresentations;
            var held = RenderSettings.skybox.GetTexture("_MainTex");
            Quaternion orientation = viewer.viewCamera.transform.parent.localRotation;
            FLHDoorValidation.Check(viewer.LoadingLocation && !viewer.Ready && held != viewer.videoTexture, "Destination decodes off-screen with movement blocked");
            float deadline = Time.realtimeSinceStartup + 35;
            while (viewer.LoadingLocation && Time.realtimeSinceStartup < deadline)
            {
                FLHDoorValidation.Check(viewer.LocationPresentations == before && RenderSettings.skybox.GetTexture("_MainTex") == held, "No poster or intermediate video frame displayed while loading");
                FLHDoorValidation.Check(Quaternion.Angle(orientation, viewer.viewCamera.transform.parent.localRotation) < .01f, "No early view recenter during loading");
                yield return null;
            }
            yield return Ready();
            FLHDoorValidation.Check(viewer.LocationPresentations == before + 1 && Math.Abs(viewer.PresentedLocationTime - expected) < .12, "One presentation of the correct decoded destination frame");
            FLHDoorValidation.Check(RenderSettings.skybox.GetTexture("_MainTex") == viewer.videoTexture && !viewer.Playing, "Correct destination shown paused");
        }
        Color32[] SampleDisplayedImage()
        {
            var previous = RenderTexture.active;
            var sample = RenderTexture.GetTemporary(64, 32, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var pixels = new Texture2D(64, 32, TextureFormat.RGB24, false, true);
            try
            {
                Graphics.Blit(RenderSettings.skybox.GetTexture("_MainTex"), sample);
                RenderTexture.active = sample;
                pixels.ReadPixels(new Rect(0, 0, 64, 32), 0, 0); pixels.Apply();
                return pixels.GetPixels32();
            }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(sample); Destroy(pixels); }
        }
        void CheckHeldImage(Color32[] before)
        {
            var held = SampleDisplayedImage();
            int largest = 0;
            for (int i = 0; i < before.Length; ++i)
                largest = Math.Max(largest, Math.Max(Math.Abs(before[i].r - held[i].r), Math.Max(Math.Abs(before[i].g - held[i].g), Math.Abs(before[i].b - held[i].b))));
            FLHDoorValidation.Check(largest <= 3, "Held panorama preserves the previous decoded image without black/gamma flash");
            Debug.Log("FLH_HELD_IMAGE_OK: max sampled channel difference=" + largest);
        }
        IEnumerator Run()
        {
            yield return Ready();
            var linkedDoor = Array.Find(viewer.Menu.Catalog.doors, d => d.id == "f2-flh27-door");
            double doorwayTime = linkedDoor.walkwayReturnSeconds;
            FLHDoorValidation.Check(typeof(FLHViewer).GetMethod("Skip") == null, "Relative skip function removed");
            FLHDoorValidation.Check(GameObject.Find("Tour controls") == null && GameObject.Find("Control panel") == null, "Playback panel is not created");
            FLHDoorValidation.Check(viewer.ControllerRay != null && viewer.ControllerRay.isActiveAndEnabled, "Controller pointer remains independent of removed panel");
            FLHDoorValidation.Check(UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null, "Menu and door mouse input survives panel removal");
            viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
            FLHDoorValidation.Check(viewer.Menu.ChooseLocation("flh27"), "Direct classroom navigation");
            yield return TransitionAt(0); yield return Seek(12);
            FLHDoorValidation.Check(viewer.Doors.ReturnVisible, "Direct menu entry also shows door exit");
            Capture("00-classroom-exit.png");
            var beforeExit = SampleDisplayedImage();
            viewer.Doors.ReturnButton.onClick.Invoke(); CheckHeldImage(beforeExit); yield return TransitionAt(doorwayTime);
            FLHDoorValidation.Check(viewer.CurrentLocationId == "f2-walkway" && Math.Abs(viewer.TimeSeconds - doorwayTime) < .2 && !viewer.Playing, "Direct-entry exit returns to linked walkway doorway paused");
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
            FLHDoorValidation.Check(viewer.Menu.ChooseLocation("f2-walkway"), "Walkway navigation");
            yield return TransitionAt(0);
            yield return Seek(30);
            FLHDoorValidation.Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "No entry before door");
            Capture("01-before-door.png");
            yield return Seek(doorwayTime);
            FLHDoorValidation.Check(viewer.Doors.Visible && !viewer.Playing, "Panel appears while paused at door");
            Capture("02-door-info.png");
            // Physics selection and mouse Button share this exact target; no alternate test-only route.
            var collider = viewer.Doors.EnterButton.GetComponent<BoxCollider>();
            viewer.Doors.Canvas.gameObject.SetActive(true);
            collider.enabled = true; Physics.SyncTransforms();
            Vector3 center = collider.transform.TransformPoint(collider.center);
            Vector3 forward = collider.transform.forward;
            FLHDoorValidation.Check(collider.Raycast(new Ray(center - forward * .15f, forward), out var hit, .3f), "World button hitbox aligns with visible button");
            collider.enabled = viewer.IsVR;
            viewer.Doors.Dismiss(); yield return null;
            FLHDoorValidation.Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Close collapses panel and blocks stale entry");
            viewer.Doors.Reopen(); yield return null;
            viewer.Menu.Toggle(); yield return null;
            FLHDoorValidation.Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Menu hides and blocks door panel");
            viewer.Menu.Toggle(); yield return null;
            FLHDoorValidation.Check(viewer.Doors.Visible, "Closing menu restores door panel");
            viewer.Doors.EnterButton.GetComponent<FLHRayTarget>().Select(center);
            viewer.ForwardStick(1);
            FLHDoorValidation.Check(!viewer.Playing, "Held movement blocked during room transition");
            yield return TransitionAt(0);
            FLHDoorValidation.Check(viewer.CurrentLocationId == "flh27" && !viewer.Doors.ReturnVisible && !viewer.Doors.Visible && !viewer.Playing, "Enter loads real classroom paused; exit waits for doorway");
            viewer.ForwardStick(0);
            Capture("03-entered-classroom.png");
            FLHDoorValidation.Check(!viewer.Doors.ReturnToWalkway(), "Stale exit cannot activate away from door");
            yield return Seek(12);
            FLHDoorValidation.Check(viewer.Doors.ReturnVisible, "Classroom exit appears at back door");
            FLHDoorValidation.Check(viewer.Doors.ReturnCanvas.renderMode == RenderMode.WorldSpace && viewer.Doors.ReturnCanvas.transform.parent != viewer.viewCamera.transform, "Exit anchored to panorama, not headset");
            Capture("03a-classroom-door-exit.png");
            yield return Seek(16);
            FLHDoorValidation.Check(viewer.Doors.ReturnVisible, "Exit stays visible past former 14.5s cutoff");
            yield return Seek(8);
            FLHDoorValidation.Check(!viewer.Doors.ReturnVisible && !viewer.Doors.ReturnToWalkway(), "Rewinding before doorway hides exit");
            yield return Seek(12);
            FLHDoorValidation.Check(viewer.Doors.ReturnVisible, "Reverse seek restores classroom exit");
            yield return Seek(viewer.Duration - .2);
            viewer.TogglePlay(); yield return new WaitForSecondsRealtime(.7f);
            FLHDoorValidation.Check(!viewer.Playing && viewer.TimeSeconds > viewer.Duration - .15 && viewer.Doors.ReturnVisible, "Exit remains visible when video finishes");
            // Seek() resumes after rendering; wait for the next LateUpdate before checking visibility.
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            FLHDoorValidation.Check(!viewer.Doors.ReturnVisible && !viewer.Doors.ReturnToWalkway(), "Menu hides and blocks exit");
            viewer.Menu.Toggle(); yield return new WaitForEndOfFrame();
            FLHDoorValidation.Check(viewer.Doors.ReturnVisible, "Closing menu restores exit");
            var exitCollider = viewer.Doors.ReturnButton.GetComponent<BoxCollider>();
            exitCollider.enabled = true; Physics.SyncTransforms();
            center = exitCollider.transform.TransformPoint(exitCollider.center); forward = exitCollider.transform.forward;
            FLHDoorValidation.Check(exitCollider.Raycast(new Ray(center - forward * .15f, forward), out hit, .3f), "Exit controller hitbox aligns with button");
            exitCollider.enabled = viewer.IsVR;
            beforeExit = SampleDisplayedImage();
            viewer.Doors.ReturnButton.GetComponent<FLHRayTarget>().Select(center); CheckHeldImage(beforeExit); yield return TransitionAt(doorwayTime);
            FLHDoorValidation.Check(viewer.CurrentLocationId == "f2-walkway" && Math.Abs(viewer.TimeSeconds - doorwayTime) < .2 && !viewer.Playing && viewer.Doors.Visible, "Return restores doorway time and paused state");
            Capture("04-returned-to-door.png");
            yield return Seek(43);
            FLHDoorValidation.Check(!viewer.Doors.Visible && !viewer.Doors.Enter(), "Door disappears after passing");
            yield return Seek(doorwayTime);
            FLHDoorValidation.Check(viewer.Doors.Visible, "Reverse seek restores panel");
            // A second entry proves the actual remembered position is used, not a fixed fallback.
            yield return Seek(doorwayTime + .6);
            double enteredAt = viewer.TimeSeconds;
            FLHDoorValidation.Check(viewer.Doors.Enter(), "Second doorway entry"); yield return TransitionAt(0); yield return Seek(12);
            FLHDoorValidation.Check(viewer.Doors.ReturnToWalkway(), "Exit from second entry"); yield return TransitionAt(enteredAt);
            FLHDoorValidation.Check(Math.Abs(viewer.TimeSeconds - enteredAt) < .1 && !viewer.Playing, "Exact previous walkway position restored");
            FLHDoorValidation.Check(viewer.Doors.Enter(), "Leave preview in classroom"); yield return TransitionAt(0); yield return Seek(12);
            Debug.Log("FLH_DOOR_TEST_OK: no playback panel, independent controller pointer, single correct-frame transition, exit through video end, controller hitboxes, menu blocking and exact previous walkway position verified. No APK built; Quest hardware test still required.");
            Destroy(this);
        }
        void Capture(string name)
        {
            var camera = viewer.viewCamera;
            var target = new RenderTexture(1600, 900, 24);
            target.Create();
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            Canvas[] overlays = { viewer.Menu.Canvas, viewer.Doors.ReturnCanvas };
            var oldModes = new RenderMode[overlays.Length];
            camera.targetTexture = target;
            for (int i = 0; i < overlays.Length; ++i)
            {
                oldModes[i] = overlays[i].renderMode;
                if (oldModes[i] == RenderMode.ScreenSpaceOverlay)
                { overlays[i].renderMode = RenderMode.ScreenSpaceCamera; overlays[i].worldCamera = camera; overlays[i].planeDistance = 1; }
            }
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(captureDir, name), image.EncodeToPNG());
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            for (int i = 0; i < overlays.Length; ++i) overlays[i].renderMode = oldModes[i];
            Destroy(image); target.Release(); Destroy(target);
        }
    }
}
