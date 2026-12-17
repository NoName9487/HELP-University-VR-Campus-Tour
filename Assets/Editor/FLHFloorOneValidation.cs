using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHFloorOneValidation
    {
        const string Armed = "FLH27.FloorOneTestArmed";
        public static readonly string[] Ids = { "f1-fsr11", "f1-fsr12", "f1-education-office", "f1-walkway" };
        static FLHFloorOneValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Prepare Floor 1 previews")]
        public static void PreparePreviews()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles("Assets/Resources/Campus/Floor1", "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Preview not imported: " + file);
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
        [MenuItem("FLH 2.7/Validate Floor 1 videos")]
        public static void Validate()
        {
            var catalog = CampusCatalog.Load();
            var block = catalog.blocks.Single(b => b.id == "F");
            var floor = block.floors.Single(f => f.id == "1");
            Check(floor.locations.Length == 4, "Four locations on Block F Floor 1");
            Check(new[] { "flh27", "f2-walkway" }.All(id => block.floors.Single(f => f.id == "2").locations.Any(l => l.id == id)), "Existing Floor 2 tours are preserved");
            Check(floor.locations.Count(l => l.kind == "Classroom") == 2 && floor.locations.Count(l => l.kind == "Office") == 1 && floor.locations.Count(l => l.kind == "Walkway") == 1, "Two classrooms, one office, one walkway");
            foreach (var id in Ids)
            {
                var room = floor.locations.Single(l => l.id == id);
                Check(File.Exists(Path.Combine("SourceFootage", room.original)), id + " original exists");
                Check(File.Exists(Path.Combine("SourceFootage", id + "-reverse-original.mp4")), id + " original-rate reverse exists");
                Check(File.Exists(Path.Combine(Application.streamingAssetsPath, room.video)), id + " compatible exists");
                Check(File.Exists(Path.Combine(Application.streamingAssetsPath, id + "-reverse.mp4")), id + " compatible reverse exists");
                var poster = Resources.Load<Texture2D>(room.poster);
                Check(poster != null && poster.width == 3840 && poster.height == 1920, id + " full-resolution real poster");
                var thumb = Resources.Load<Texture2D>(room.thumbnail);
                Check(thumb != null && thumb.width == 720 && thumb.height == 480, id + " real tour thumbnail");
                Check(string.IsNullOrEmpty(room.capacity) && string.IsNullOrEmpty(room.openingHours), "No invented room details");
            }
            FLHDoorValidation.Validate();
            Debug.Log("FLH_FLOOR1_CONFIG_OK: four Floor 1 tours, real previews, original/fallback/reverse assets, Floor 2 and existing door configuration passed.");
        }
        [MenuItem("FLH 2.7/Test Floor 1 tours in Play Mode")]
        public static void TestInPlayMode()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            PreparePreviews();
            Validate();
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHFloorOneTestRunner>().viewer = viewer;
        }
        public static void Check(bool passed, string label)
        {
            if (!passed) throw new Exception("Floor 1 validation failed: " + label);
        }
    }
    public sealed class FLHFloorOneTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        public string FloorId = "1";
        public string[] TourIds = FLHFloorOneValidation.Ids;
        public string LogPrefix = "FLH_FLOOR1";
        public string PreviewName = "FLH27-Floor1-Menu.png";
        public int OriginalWidth = 3840, OriginalHeight = 1920;
        bool savedOverride;
        FieldInfo inputOverride;
        IEnumerator Start()
        {
            Application.runInBackground = true;
            inputOverride = typeof(FLHViewer).GetField("smokeTesting", BindingFlags.Instance | BindingFlags.NonPublic);
            savedOverride = (bool)inputOverride.GetValue(viewer); inputOverride.SetValue(viewer, true);
            var run = Run();
            while (true)
            {
                object next;
                try { if (!run.MoveNext()) yield break; next = run.Current; }
                catch (Exception e) { Debug.LogError(LogPrefix + "_TEST_FAILED: " + e); Restore(); yield break; }
                yield return next;
            }
        }
        IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 40;
            while ((!viewer.Ready || viewer.Seeking || !viewer.SmoothReverse.Prepared) && Time.realtimeSinceStartup < deadline) yield return null;
            FLHFloorOneValidation.Check(viewer.Ready && !viewer.Seeking && viewer.SmoothReverse.Prepared, "Forward/reverse preparation finished");
            yield return null;
        }
        IEnumerator Playback(bool original)
        {
            var check = (Action<bool, string>)FLHFloorOneValidation.Check;
            check(viewer.UsingOriginal == original, "Correct source chosen");
            check(viewer.Player.width == (original ? OriginalWidth : 3840) && viewer.Player.height == (original ? OriginalHeight : 1920), "Correct native or compatible video dimensions");
            check(viewer.videoTexture.width == viewer.Player.width && viewer.videoTexture.height == viewer.Player.height, "Forward render target preserves decoded resolution");
            check(viewer.SmoothReverse.TargetTexture.width == viewer.SmoothReverse.Player.width && viewer.SmoothReverse.TargetTexture.height == viewer.SmoothReverse.Player.height, "Reverse render target preserves decoded resolution");
            check(Math.Abs(viewer.Player.frameRate - viewer.SmoothReverse.Player.frameRate) < .1, "Matched forward/reverse FPS");
            viewer.ForwardStick(0); viewer.PauseForMenu(); viewer.Seek(3); yield return Ready();
            double before = viewer.TimeSeconds;
            float holdUntil = Time.realtimeSinceStartup + .8f;
            while (Time.realtimeSinceStartup < holdUntil) { viewer.ForwardStick(1); yield return null; }
            check(viewer.Playing && viewer.TimeSeconds > before + .35, "Hold up advances; before=" + before + "; after=" + viewer.TimeSeconds + "; playing=" + viewer.Playing + "; status=" + viewer.Status);
            viewer.ForwardStick(0); yield return new WaitForSecondsRealtime(.3f);
            check(!viewer.Playing, "Release pauses");
            before = viewer.TimeSeconds;
            int seeks = viewer.SmoothReverse.SeekOperations;
            long frames = viewer.SmoothReverse.DecodedFrames;
            viewer.ForwardStick(-1); yield return Ready(); yield return new WaitForSecondsRealtime(.8f);
            check(viewer.Rewinding && viewer.Playing && viewer.TimeSeconds < before - .35, "Hold down rewinds continuously");
            check(viewer.SmoothReverse.SeekOperations - seeks <= 1 && viewer.SmoothReverse.DecodedFrames - frames > 15, "Continuous reverse without repeated seeks");
            viewer.ForwardStick(0); yield return new WaitForSecondsRealtime(.3f);
            before = viewer.TimeSeconds; yield return new WaitForSecondsRealtime(.3f);
            check(!viewer.Playing && Math.Abs(viewer.TimeSeconds - before) < .08, "Release holds frame");
            viewer.Menu.OpenMap(); double paused = viewer.TimeSeconds; viewer.ForwardStick(1);
            yield return new WaitForSecondsRealtime(.2f);
            check(!viewer.Playing && Math.Abs(viewer.TimeSeconds - paused) < .08, "Menu blocks movement");
            viewer.Menu.Toggle();
        }
        IEnumerator Run()
        {
            yield return Ready();
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor(FloorId);
            yield return null;
            string[] labels = viewer.Menu.Canvas.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
            foreach (var name in TourIds.Select(id => viewer.Menu.Catalog.FindLocation(id).name))
            {
                FLHFloorOneValidation.Check(labels.Contains(name), "Menu contains " + name);
                var title = viewer.Menu.Canvas.GetComponentsInChildren<Text>().Single(t => t.text == name);
                Canvas.ForceUpdateCanvases();
                FLHFloorOneValidation.Check(title.preferredHeight <= title.rectTransform.rect.height + .1f, "Full menu title fits: " + name);
            }
            // One overwriteable preview, outside the project so no test-image clutter.
            CaptureMenu();
            foreach (var id in TourIds)
            {
                viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor(FloorId);
                FLHFloorOneValidation.Check(viewer.Menu.ChooseLocation(id), "Menu loads " + id);
                yield return Ready();
                var expectedDoor = viewer.Menu.Catalog.doors.FirstOrDefault(d => d.Contains(id, viewer.TimeSeconds));
                FLHFloorOneValidation.Check(viewer.CurrentLocationId == id && viewer.Doors.Visible == (expectedDoor != null) && !viewer.Doors.ReturnVisible, "Correct tour and only its configured doorway panel");
                yield return Playback(true);
                viewer.PauseForMenu();
                typeof(FLHViewer).GetField("usingOriginal", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, false);
                viewer.Player.url = Path.Combine(Application.streamingAssetsPath, viewer.videoFile);
                viewer.Reload(); yield return Ready();
                yield return Playback(false);
                Debug.Log(LogPrefix + "_LOCATION_OK: " + id + "; original and compatible; native targets; matched reverse; release/menu passed.");
            }
            foreach (var id in new[] { "flh27", "f2-walkway" })
            {
                viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
                FLHFloorOneValidation.Check(viewer.Menu.ChooseLocation(id), "Existing Floor 2 menu still loads " + id);
                yield return Ready();
                FLHFloorOneValidation.Check(viewer.UsingOriginal && viewer.Player.width == 3840 && viewer.Player.height == 1920, "Existing original still selected");
            }
            if (FloorId == "4")
            {
                // The 6K Human Resource Department still exercises resizing in both directions.
                viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("4");
                viewer.Menu.ChooseLocation("f4-human-resources"); yield return Ready();
                FLHFloorOneValidation.Check(viewer.videoTexture.width == 5760 && viewer.SmoothReverse.TargetTexture.width == 5760, "4K to 6K preserves native dimensions");
                viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("1");
                viewer.Menu.ChooseLocation("f1-fsr11"); yield return Ready();
                FLHFloorOneValidation.Check(viewer.videoTexture.width == 3840 && viewer.SmoothReverse.TargetTexture.width == 3840, "6K to 4K and Floor 1 still work");
                var savedAsset = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/Materials/FLH27Video.renderTexture");
                FLHFloorOneValidation.Check(savedAsset.width == 3840 && savedAsset.height == 1920 && viewer.videoTexture != savedAsset, "Scene render texture asset remains unchanged");
            }
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor(FloorId);
            Restore();
            Debug.Log(LogPrefix + "_TEST_OK: actual previews, original/compatible forward/reverse, native render targets, release/menu, no misplaced doors and existing tours passed. No APK built; physical Quest test not performed.");
        }
        void CaptureMenu()
        {
            var camera = viewer.viewCamera; var canvas = viewer.Menu.Canvas;
            var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; var oldDistance = canvas.planeDistance;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); target.Create();
            camera.targetTexture = target; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            string path = Path.Combine("C:/Users/ASUS/Documents/Codex/2026-10-10/referenced-chatgpt-conversation-this-is-an/outputs", PreviewName);
            File.WriteAllBytes(path, image.EncodeToPNG());
            canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            Destroy(image); target.Release(); Destroy(target);
        }
        void Restore()
        {
            if (viewer != null)
            {
                if (viewer.Player != null && viewer.Player.isActiveAndEnabled) viewer.PauseForMenu();
                inputOverride?.SetValue(viewer, savedOverride);
            }
        }
        void OnDestroy() => Restore();
    }
}
