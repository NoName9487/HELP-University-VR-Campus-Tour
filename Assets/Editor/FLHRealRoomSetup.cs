using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;

namespace FLH27.Editor
{
    // Switches the Quest passthrough features on or off, both for Play mode over USB-C (Quest Link, which uses
    // the Windows settings) and for a headset build (Android).
    public static class FLHRealRoomSetup
    {
        const string LinkReady = "FLH27.RealRoomOverLink.v1";
        static readonly BuildTargetGroup[] Targets = { BuildTargetGroup.Standalone, BuildTargetGroup.Android };
        static readonly string[] Needed =
        {
            "com.unity.openxr.feature.arfoundation-meta-session",
            "com.unity.openxr.feature.arfoundation-meta-camera",
            "com.unity.openxr.feature.compositionlayers"
        };

        // Runs once per computer, only while Unity is stopped. The menu commands below stay in charge afterwards.
        [InitializeOnLoadMethod]
        static void PrepareLinkOnce()
        {
            if (EditorPrefs.GetBool(LinkReady, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorPrefs.GetBool(LinkReady, false)) return;
                if (Set(true)) EditorPrefs.SetBool(LinkReady, true);
            };
        }

        [MenuItem("FLH 2.7/Real room behind menu - turn on headset support")]
        public static void TurnOn() => Set(true);
        [MenuItem("FLH 2.7/Real room behind menu - turn off headset support")]
        public static void TurnOff() => Set(false);

        static bool Set(bool on)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("FLH_REAL_ROOM_SETUP: stop Play mode first."); return false; }
            foreach (var target in Targets)
            {
                FeatureHelpers.RefreshFeatures(target);
                foreach (string id in Needed)
                {
                    var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(target, id);
                    if (feature == null) { Debug.LogError("FLH_REAL_ROOM_SETUP: missing feature " + id + " for " + target); return false; }
                    feature.enabled = on; EditorUtility.SetDirty(feature);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("FLH_REAL_ROOM_SETUP: headset support is " + (on ? "ON" : "OFF") + " for USB-C Link and headset builds");
            return true;
        }
    }
}
