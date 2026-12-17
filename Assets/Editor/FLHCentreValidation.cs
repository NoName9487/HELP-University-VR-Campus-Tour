using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHCentreValidation
    {
        const string Armed = "FLH27.CentreTestFloor";
        static readonly string[] Ids = { "f4-human-resources", "f2-corporate-information" };
        static FLHCentreValidation() { EditorApplication.playModeStateChanged += OnPlay; }

        public static void PrepareAndValidate()
        {
            AssetDatabase.Refresh();
            foreach (string folder in new[] { "Floor2", "Floor4" })
            foreach (string file in Directory.GetFiles("Assets/Resources/Campus/" + folder, "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Preview not imported: " + file);
                importer.maxTextureSize = 8192;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var catalog = CampusCatalog.Load();
            var block = catalog.blocks.Single(b => b.id == "F");
            foreach (string id in Ids)
            {
                string floorId = id.StartsWith("f4-") ? "4" : "2";
                var tour = block.floors.Single(f => f.id == floorId).locations.Single(l => l.id == id);
                FLHFloorOneValidation.Check(tour.kind == "Centre", id + " belongs to correct floor");
                foreach (string file in new[] { tour.original, id + "-reverse-original.mp4" })
                    FLHFloorOneValidation.Check(File.Exists(Path.Combine("SourceFootage", file)), id + " native source/reverse exists");
                foreach (string file in new[] { tour.video, id + "-reverse.mp4" })
                    FLHFloorOneValidation.Check(File.Exists(Path.Combine(Application.streamingAssetsPath, file)), id + " compatible source/reverse exists");
                var poster = Resources.Load<Texture2D>(tour.poster);
                var thumb = Resources.Load<Texture2D>(tour.thumbnail);
                FLHFloorOneValidation.Check(poster != null && poster.width == 5760 && poster.height == 2880, id + " native 6K poster");
                FLHFloorOneValidation.Check(thumb != null && thumb.width == 720 && thumb.height == 480, id + " real thumbnail");
                FLHFloorOneValidation.Check(string.IsNullOrEmpty(tour.capacity) && string.IsNullOrEmpty(tour.openingHours), "No invented centre details");
                if (id == "f4-human-resources")
                    FLHFloorOneValidation.Check(catalog.doors.Count(d => d.classroomId == id && d.walkwayId == "f4-walkway" && d.entryLabel == "Enter Office" && !d.entryOnly && d.exitLabel == "Exit Office") == 2, "Human Resources entry and return approaches");
                else
                    FLHFloorOneValidation.Check(!catalog.doors.Any(d => d.classroomId == id || d.walkwayId == id), "No unconfirmed Corporate Information doorway");
            }
            FLHFloorFourValidation.Validate();
            Debug.Log("FLH_CENTRES_CONFIG_OK: both centres, correct floors, native previews/media, compatible/reverse media and existing tours passed.");
        }

        [MenuItem("FLH 2.7/Test Human Resources Centre in Play Mode")]
        public static void TestHumanResources() => Test("4");
        [MenuItem("FLH 2.7/Test Corporate Information Centre in Play Mode")]
        public static void TestCorporateInformation() => Test("2");
        static void Test(string floor)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            PrepareAndValidate();
            FLHFloorOneValidation.Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetString(Armed, floor);
            EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            string floor = SessionState.GetString(Armed, "");
            if (floor != "4" && floor != "2") return;
            SessionState.EraseString(Armed);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            var runner = viewer.gameObject.AddComponent<FLHFloorOneTestRunner>();
            runner.viewer = viewer; runner.FloorId = floor;
            runner.TourIds = new[] { floor == "4" ? Ids[0] : Ids[1] };
            runner.LogPrefix = floor == "4" ? "FLH_HR" : "FLH_CORPORATE";
            runner.PreviewName = "FLH27-Floor" + floor + "-Menu.png";
            runner.OriginalWidth = 5760; runner.OriginalHeight = 2880;
        }
    }
}
