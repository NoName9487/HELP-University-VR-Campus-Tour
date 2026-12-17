using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHComfortValidation
    {
        const string Armed = "FLH27.ComfortTestArmed";
        static FLHComfortValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test comfort controls in Play Mode")]
        public static void TestInPlayMode()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            FLHJoystickValidation.Validate();
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene is open");
            SessionState.SetBool(Armed, true);
            EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHComfortTestRunner>().viewer = viewer;
        }
        public static void Check(bool passed, string label)
        {
            if (!passed) throw new Exception("FLH comfort test failed: " + label);
        }
    }
    public sealed class FLHComfortTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        readonly string directory = Path.GetFullPath("Validation/Comfort");
        IEnumerator Start()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(directory);
            var run = Run();
            try
            {
                while (true)
                {
                    object next;
                    try { if (!run.MoveNext()) yield break; next = run.Current; }
                    catch (Exception e) { Debug.LogError("FLH_COMFORT_TEST_FAILED: " + e); yield break; }
                    yield return next;
                }
            }
            finally
            {
                if (viewer != null) { viewer.PauseForMenu(); viewer.enabled = true; viewer.Comfort?.Clear(); }
            }
        }
        IEnumerator Settled()
        {
            float deadline = Time.realtimeSinceStartup + 35;
            while ((!viewer.Ready || viewer.Seeking) && Time.realtimeSinceStartup < deadline) yield return null;
            FLHComfortValidation.Check(viewer.Ready && !viewer.Seeking, "Video is ready");
        }
        IEnumerator Run()
        {
            yield return Settled();
            if (viewer.MenuOpen) viewer.Menu.Toggle();
            // Only the test harness stops input updates. Decoders and menu/door logic stay live.
            viewer.enabled = false;
            var look = typeof(FLHViewer).GetMethod("LookWithRightStick", BindingFlags.NonPublic | BindingFlags.Instance);
            var camera = viewer.viewCamera;
            var origin = camera.transform.parent;
            Quaternion savedHead = camera.transform.localRotation;
            viewer.ResetView();
            // Desktop recenter legitimately resets its local camera. Simulate a
            // tracked pose afterwards to test that the turn itself leaves it alone.
            Quaternion trackedHead = Quaternion.Euler(18, 20, 3);
            camera.transform.localRotation = trackedHead;
            Quaternion start = origin.localRotation;
            look.Invoke(viewer, new object[] { Vector2.zero });
            look.Invoke(viewer, new object[] { Vector2.right });
            Quaternion turned = origin.localRotation;
            FLHComfortValidation.Check(Mathf.Abs(Quaternion.Angle(start, turned) - 30) < .01f, "Real turn method rotates origin by 30 degrees");
            for (int i = 0; i < 120; i++) look.Invoke(viewer, new object[] { Vector2.right });
            look.Invoke(viewer, new object[] { Vector2.up });
            look.Invoke(viewer, new object[] { Vector2.down });
            FLHComfortValidation.Check(Quaternion.Angle(turned, origin.localRotation) < .001f, "Holding/up/down cannot alter view");
            FLHComfortValidation.Check(camera.transform.localRotation == trackedHead, "Tracked head pose is untouched");
            camera.transform.localRotation = savedHead;
            viewer.ResetView();
            viewer.Seek(6); yield return Settled();
            viewer.ForwardStick(0); viewer.ForwardStick(1);
            yield return new WaitForSecondsRealtime(.5f);
            FLHComfortValidation.Check(viewer.Playing && viewer.TimeSeconds > 6.2, "Forward playback still works");
            viewer.Comfort.UpdateEffect(FLHViewer.ShouldShowMotionVignette(true, viewer.Ready, viewer.Playing, viewer.Seeking, viewer.MenuOpen), .2f);
            FLHComfortValidation.Check(viewer.Comfort.Visible && Mathf.Abs(viewer.Comfort.Opacity - .32f) < .001f, "Forward enables mild edges");
            viewer.ForwardStick(0);
            viewer.Comfort.UpdateEffect(FLHViewer.ShouldShowMotionVignette(true, viewer.Ready, viewer.Playing, viewer.Seeking, viewer.MenuOpen), .2f);
            FLHComfortValidation.Check(!viewer.Playing && !viewer.Comfort.Visible, "Release pauses and restores full view");
            viewer.ForwardStick(-1); yield return Settled();
            yield return new WaitForSecondsRealtime(.5f);
            FLHComfortValidation.Check(viewer.SmoothReverse.Playing, "Continuous reverse remains working");
            viewer.Comfort.UpdateEffect(FLHViewer.ShouldShowMotionVignette(true, viewer.Ready, viewer.Playing, viewer.Seeking, viewer.MenuOpen), .2f);
            FLHComfortValidation.Check(viewer.Comfort.Visible, "Reverse also enables edges");
            viewer.ForwardStick(0); viewer.Comfort.UpdateEffect(false, .2f);
            FLHComfortValidation.Check(!viewer.Playing && !viewer.Comfort.Visible, "Reverse release clears edges");
            viewer.Seek(8); yield return Settled();
            // Identical paused frame: compare real renders, not just shader parameters.
            viewer.Comfort.Clear();
            Texture2D clear = Capture("01-stopped-full-view.png");
            viewer.Comfort.UpdateEffect(true, .2f);
            Texture2D dark = Capture("02-moving-light-edges.png");
            viewer.Comfort.UpdateEffect(false, .2f);
            Texture2D restored = Capture("03-stopped-restored.png");
            var a = clear.GetPixels32(); var b = dark.GetPixels32(); var c = restored.GetPixels32();
            int centreDelta = Difference(a[360 * 1280 + 640], b[360 * 1280 + 640]);
            int restoreDelta = 0;
            for (int i = 0; i < a.Length; i++) restoreDelta = Mathf.Max(restoreDelta, Difference(a[i], c[i]));
            float originalEdge = Brightness(a[30 * 1280 + 30]);
            float shadedEdge = Brightness(b[30 * 1280 + 30]);
            FLHComfortValidation.Check(centreDelta <= 1, "Centre image stays unchanged");
            FLHComfortValidation.Check(originalEdge > 20 && shadedEdge < originalEdge * .9f && shadedEdge > originalEdge * .5f, "Real corner is lightly darkened, not black");
            FLHComfortValidation.Check(restoreDelta <= 1, "Stopping restores identical full image");
            Destroy(clear); Destroy(dark); Destroy(restored);
            viewer.Comfort.UpdateEffect(true, .2f); viewer.Menu.OpenMap();
            viewer.Comfort.UpdateEffect(FLHViewer.ShouldShowMotionVignette(true, viewer.Ready, viewer.Playing, viewer.Seeking, viewer.MenuOpen), .2f);
            FLHComfortValidation.Check(!viewer.Comfort.Visible && !viewer.Playing && viewer.ControllerRay.enabled, "Menu pauses, clears edges and keeps selection ray");
            viewer.Menu.Toggle();
            File.WriteAllText(Path.Combine(directory, "results.txt"), $"Snap yaw: 30 degrees, one turn per release; artificial pitch removed.\nForward/reverse edges: passed.\nCentre difference: {centreDelta}/255.\nEdge brightness: {originalEdge:F1} -> {shadedEdge:F1}.\nRestored maximum difference: {restoreDelta}/255.\nMenu/ray: passed.\nDesktop renders only; physical Quest comfort and stereo visual test still required.\nNo APK built or installed.\n");
            Debug.Log($"FLH_COMFORT_TEST_OK: snap/release/head-pose, forward/reverse, centre delta={centreDelta}, edge={originalEdge:F1}->{shadedEdge:F1}, restored delta={restoreDelta}, menu/ray passed. Physical headset test still required; no APK built.");
        }
        static int Difference(Color32 a, Color32 b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        static float Brightness(Color32 c) => (c.r + c.g + c.b) / 3f;
        Texture2D Capture(string name)
        {
            var camera = viewer.viewCamera;
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            target.Create(); camera.targetTexture = target; camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToPNG());
            RenderTexture.active = oldActive; camera.targetTexture = oldTarget;
            target.Release(); Destroy(target);
            return image;
        }
    }
}
