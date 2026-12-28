using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHMapPictures
    {
        const string Armed = "FLH27.MapPictures";
        static FLHMapPictures() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Take map pictures")]
        public static void Take()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false); Application.runInBackground = true;
            new GameObject("Map pictures").AddComponent<FLHMapPictureRunner>();
        }
    }
    public sealed class FLHMapPictureRunner : MonoBehaviour
    {
        FLHViewer viewer; RenderTexture target; string folder;
        IEnumerator Start()
        {
            viewer = FindFirstObjectByType<FLHViewer>();
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "claude-check", "map", "shots")); Directory.CreateDirectory(folder);
            target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; target.Create();
            yield return Ready(); yield return new WaitForSecondsRealtime(4);
            var menu = viewer.Menu; menu.SkipWelcome();
            float end = Time.realtimeSinceStartup + 10;
            while (menu.WelcomeShowing && Time.realtimeSinceStartup < end) yield return null;
            string[] all = { "A/G/a-g-walkway", "A/G/a-g-hallway", "A/G/a-g-entrance", "A/G/a-g-entrance2", "A/1/a-1-walkway", "A/2/a-2-walkway", "A/3/a-3-walkway",
                "B/G/b-g-walkway", "B/1/b-1-walkway", "B/2/b-2-walkway", "B/3/b-3-walkway", "B/4/b-4-walkway", "B/5/b-5-walkway", "B/6/b-6-walkway", "F/1/f1-walkway" };
            foreach (string item in all)
            {
                var p = item.Split('/');
                menu.OpenMap(); menu.ChooseBlock(p[0]); menu.ChooseFloor(p[1]); menu.ChooseLocation(p[2]);
                yield return Ready(); yield return new WaitForSecondsRealtime(1);
                double length = viewer.Duration;
                int n = 0;
                foreach (double part in new[] { .02, .5, .97 })
                {
                    viewer.Seek(length * part); yield return Ready(); yield return new WaitForSecondsRealtime(.6f);
                    if (viewer.Playing) viewer.TogglePlay();
                    yield return Shot(p[2] + "-" + n++);
                }
                Debug.Log("FLH_MAP_PICTURES: " + p[2]);
                if (p[2] == "b-g-walkway" || p[2] == "a-1-walkway")
                {
                    var map = GameObject.Find("Walkway map panel").GetComponent<Button>();
                    viewer.Seek(length * .5); yield return Ready(); yield return new WaitForSecondsRealtime(.6f);
                    if (viewer.Playing) viewer.TogglePlay();
                    map.onClick.Invoke(); yield return Shot(p[2] + "-big"); map.onClick.Invoke();
                }
            }
            Debug.Log("FLH_MAP_PICTURES: finished, VR=" + viewer.IsVR);
            EditorApplication.isPlaying = false;
        }
        IEnumerator Ready()
        {
            float end = Time.realtimeSinceStartup + 45; yield return null;
            while ((!viewer.Ready || viewer.Seeking) && Time.realtimeSinceStartup < end) yield return null;
        }
        IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(.3f);
            var camera = viewer.viewCamera; var before = camera.targetTexture; var changed = new List<Canvas>();
            camera.targetTexture = target;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; changed.Add(canvas); }
            for (int i = 0; i < 4; ++i) yield return null;
            Canvas.ForceUpdateCanvases(); camera.Render();
            var active = RenderTexture.active; RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); picture.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = active; Destroy(picture);
            foreach (var canvas in changed) if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = before; yield return null;
        }
    }
}
