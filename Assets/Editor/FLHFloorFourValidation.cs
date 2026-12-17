using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHFloorFourValidation
    {
        const string Armed = "FLH27.FloorFourTestArmed";
        static FLHFloorFourValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Prepare Floor 4 previews")]
        public static void PreparePreviews()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles("Assets/Resources/Campus/Floor4", "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Preview not imported: " + file);
                importer.maxTextureSize = 8192; importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
        [MenuItem("FLH 2.7/Validate Floor 4 walkway")]
        public static void Validate()
        {
            var catalog = CampusCatalog.Load();
            var block = catalog.blocks.Single(b => b.id == "F");
            var floor = block.floors.Single(f => f.id == "4");
            var tour = floor.locations.Single(l => l.id == "f4-walkway");
            FLHFloorOneValidation.Check(tour.kind == "Walkway", "Floor 4 walkway entry");
            foreach (string name in new[] { "f4-walkway-original.mp4", "f4-walkway-reverse-original.mp4" })
                FLHFloorOneValidation.Check(File.Exists(Path.Combine("SourceFootage", name)), "Original media exists: " + name);
            foreach (string name in new[] { "f4-walkway.mp4", "f4-walkway-reverse.mp4" })
                FLHFloorOneValidation.Check(File.Exists(Path.Combine(Application.streamingAssetsPath, name)), "Compatible media exists: " + name);
            var poster = Resources.Load<Texture2D>(tour.poster); var thumb = Resources.Load<Texture2D>(tour.thumbnail);
            FLHFloorOneValidation.Check(poster != null && poster.width == 3840 && poster.height == 1920, "Native 4K poster import");
            FLHFloorOneValidation.Check(thumb != null && thumb.width == 720 && thumb.height == 480, "Real walkway thumbnail");
            FLHFloorOneValidation.Validate();
            Debug.Log("FLH_FLOOR4_CONFIG_OK: 4K walkway, real preview, compatible/reverse media and existing floors preserved.");
        }
        [MenuItem("FLH 2.7/Test Floor 4 walkway in Play Mode")]
        public static void TestInPlayMode()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            PreparePreviews(); Validate();
            FLHFloorOneValidation.Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            var runner = viewer.gameObject.AddComponent<FLHFloorOneTestRunner>();
            runner.viewer = viewer; runner.FloorId = "4"; runner.TourIds = new[] { "f4-walkway" };
            runner.LogPrefix = "FLH_FLOOR4"; runner.PreviewName = "FLH27-Floor4-Menu.png";
        }
    }
}
