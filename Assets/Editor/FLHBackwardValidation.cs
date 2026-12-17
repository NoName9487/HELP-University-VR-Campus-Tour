using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Reflection;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHBackwardValidation
    {
        const string Armed = "FLH27.BackwardTestArmed";
        static FLHBackwardValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Validate forward and backward controls")]
        public static void Validate()
        {
            Check(FLHViewer.WalkingAxis(-1, false, false) == -1, "Gamepad down is not clamped to zero");
            Check(FLHViewer.WalkingAxis(0, false, true) == -1, "Keyboard Down maps to backward");
            Check(FLHViewer.WalkingAxis(0, true, false) == 1, "Keyboard Up maps to forward");
            Check(FLHViewer.WalkingAxis(1, true, true) == 0, "Opposing keyboard arrows cancel");
            Check(FLHViewer.WalkingAxis(1, false, true) == -1, "Keyboard direction overrides idle controller input");
            FLHDoorValidation.Validate();
            Debug.Log("FLH_BACKWARD_CONFIG_OK: signed joystick axis, Up/Down keyboard controls, doorway configuration and right-stick look bindings preserved.");
        }
        [MenuItem("FLH 2.7/Test backward walking in Play Mode")]
        public static void Test()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            Validate();
            Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene is open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHBackwardTestRunner>().viewer = viewer;
        }
        public static void Check(bool passed, string label)
        { if (!passed) throw new Exception("FLH backward test failed: " + label); }
    }

    public sealed class FLHBackwardTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        float simulatedPad;
        bool simulatedUp, simulatedDown, savedSmokeTesting;
        FieldInfo inputOverride;
        IEnumerator Start()
        {
            Application.runInBackground = true;
            inputOverride = typeof(FLHViewer).GetField("smokeTesting", BindingFlags.Instance | BindingFlags.NonPublic);
            FLHBackwardValidation.Check(inputOverride != null, "Input simulation override exists");
            savedSmokeTesting = (bool)inputOverride.GetValue(viewer);
            inputOverride.SetValue(viewer, true);
            var enumerator = Run();
            while (true)
            {
                object next;
                try { if (!enumerator.MoveNext()) break; next = enumerator.Current; }
                catch (Exception error) { Debug.LogError("FLH_BACKWARD_TEST_FAILED: " + error); break; }
                yield return next;
            }
            Destroy(this);
        }
        void Pad(float vertical) { simulatedPad = vertical; }
        void Key(params Key[] keys)
        {
            simulatedUp = Array.IndexOf(keys, UnityEngine.InputSystem.Key.UpArrow) >= 0;
            simulatedDown = Array.IndexOf(keys, UnityEngine.InputSystem.Key.DownArrow) >= 0;
        }
        void Update()
        {
            if (inputOverride != null) viewer.ForwardStick(FLHViewer.WalkingAxis(simulatedPad, simulatedUp, simulatedDown));
        }
        IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 35;
            while ((!viewer.Ready || viewer.Seeking || !viewer.SmoothReverse.Prepared) && Time.realtimeSinceStartup < deadline) yield return null;
            FLHBackwardValidation.Check(viewer.Ready && !viewer.Seeking && viewer.SmoothReverse.Prepared, "Both videos ready and direction change settled");
            yield return null;
        }
        IEnumerator At(double time)
        {
            Pad(0); Key(); yield return null;
            viewer.PauseForMenu(); viewer.Seek(time); yield return Ready();
            FLHBackwardValidation.Check(Math.Abs(viewer.TimeSeconds - time) < .2, "Seek baseline " + time);
        }
        IEnumerator StopAndHold()
        {
            Pad(0); Key(); yield return null; yield return Ready();
            double stopped = viewer.TimeSeconds;
            yield return new WaitForSecondsRealtime(.5f);
            FLHBackwardValidation.Check(!viewer.Playing && !viewer.Rewinding && Math.Abs(viewer.TimeSeconds - stopped) < .08, "Release stops forward and reverse without drift");
        }
        IEnumerator Run()
        {
            yield return Ready();
            viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
            viewer.Menu.ChooseLocation("flh27"); yield return Ready();
            yield return At(12);
            Pad(1); yield return new WaitForSecondsRealtime(1.2f);
            FLHBackwardValidation.Check(viewer.TimeSeconds > 12.6 && viewer.Playing, "Left stick up moves forward");
            yield return StopAndHold();
            double before = viewer.TimeSeconds;
            int reverseSeeks = viewer.SmoothReverse.SeekOperations;
            long reverseFrames = viewer.SmoothReverse.DecodedFrames;
            Pad(-1); yield return new WaitForSecondsRealtime(2);
            FLHBackwardValidation.Check(viewer.Rewinding && viewer.Playing && viewer.TimeSeconds < before - .6, "Left stick down plays real reversed classroom video continuously");
            FLHBackwardValidation.Check(viewer.SmoothReverse.SeekOperations - reverseSeeks <= 1, "No repeated backward seeks during playback");
            FLHBackwardValidation.Check(viewer.SmoothReverse.DecodedFrames - reverseFrames > 30, "Continuous reverse decoder delivers more than stepped-rewind cadence");
            FLHBackwardValidation.Check(Math.Abs(viewer.SmoothReverse.Player.frameRate - viewer.Player.frameRate) < .1, "Original forward and reverse frame rates match");
            Debug.Log($"FLH_BACKWARD_CLASSROOM: {before:F3}s -> {viewer.TimeSeconds:F3}s");
            Debug.Log($"FLH_SMOOTH_CADENCE: reverseFrames={viewer.SmoothReverse.DecodedFrames-reverseFrames}, reverseSeeks={viewer.SmoothReverse.SeekOperations-reverseSeeks}, fps={viewer.SmoothReverse.Player.frameRate:F3}");
            yield return StopAndHold();
            yield return At(.4);
            Pad(-1); yield return new WaitForSecondsRealtime(1.3f);
            FLHBackwardValidation.Check(viewer.TimeSeconds < .1, "Backward movement clamps at start; no wrap");
            yield return StopAndHold();
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
            viewer.Menu.ChooseLocation("f2-walkway"); yield return Ready();
            yield return At(38.9);
            Key(UnityEngine.InputSystem.Key.DownArrow); yield return new WaitForSecondsRealtime(1.2f);
            FLHBackwardValidation.Check(viewer.Rewinding && viewer.TimeSeconds < 38.5, "Keyboard Down moves back through actual walkway video");
            yield return StopAndHold();
            FLHBackwardValidation.Check(viewer.Doors.Visible, "Door panel available after rewinding to doorway");
            before = viewer.TimeSeconds;
            Key(UnityEngine.InputSystem.Key.UpArrow); yield return new WaitForSecondsRealtime(.6f);
            FLHBackwardValidation.Check(viewer.Playing && viewer.TimeSeconds > before + .2, "Reverse to forward transition works");
            yield return StopAndHold();
            yield return At(12);
            Key(UnityEngine.InputSystem.Key.DownArrow); yield return new WaitForSecondsRealtime(.5f);
            viewer.Menu.OpenMap(); yield return Ready();
            double menuTime = viewer.TimeSeconds;
            yield return new WaitForSecondsRealtime(.5f);
            FLHBackwardValidation.Check(!viewer.Playing && !viewer.Rewinding && Math.Abs(viewer.TimeSeconds - menuTime) < .08, "Menu stops and blocks rewind");
            Key(); viewer.Menu.Toggle(); yield return null;
            // Exercise the standalone / Quest-compatible 30 fps path without moving original files.
            viewer.PauseForMenu();
            typeof(FLHViewer).GetField("usingOriginal", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(viewer, false);
            viewer.Player.url = System.IO.Path.Combine(Application.streamingAssetsPath, viewer.videoFile);
            viewer.Reload(); yield return Ready();
            yield return At(20);
            reverseSeeks = viewer.SmoothReverse.SeekOperations;
            reverseFrames = viewer.SmoothReverse.DecodedFrames;
            Pad(-1); yield return new WaitForSecondsRealtime(2);
            FLHBackwardValidation.Check(viewer.Playing && viewer.TimeSeconds < 19 && viewer.SmoothReverse.DecodedFrames - reverseFrames > 30, "Compatible 4K reverse plays continuously at 30 fps");
            FLHBackwardValidation.Check(viewer.SmoothReverse.SeekOperations - reverseSeeks <= 1, "Compatible reverse does not repeatedly seek");
            FLHBackwardValidation.Check(Math.Abs(viewer.Player.frameRate - viewer.SmoothReverse.Player.frameRate) < .1, "Compatible frame rates match");
            yield return StopAndHold();
            viewer.Menu.OpenMap(); viewer.Menu.ChooseBlock("F"); viewer.Menu.ChooseFloor("2");
            viewer.Menu.ChooseLocation("f2-walkway"); yield return Ready();
            yield return At(38);
            Debug.Log("FLH_SMOOTH_REVERSE_TEST_OK: continuous original-rate and compatible reverse, matched FPS, one direction-change seek (no repeated seek), release stops, boundary, direction changes, menu and door timing passed. Physical Quest test still required.");
        }
        void OnDestroy()
        {
            if (inputOverride != null && viewer != null) inputOverride.SetValue(viewer, savedSmokeTesting);
            if (viewer != null && viewer.Player != null && viewer.Player.isActiveAndEnabled) viewer.PauseForMenu();
        }
    }
}
