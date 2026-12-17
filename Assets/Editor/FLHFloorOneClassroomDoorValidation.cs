using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHFloorOneClassroomDoorValidation
    {
        const string Armed = "FLH27.FloorOneClassroomDoorTest";
        static FLHFloorOneClassroomDoorValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test FSR 1.1 doorway in Play Mode")]
        public static void TestFSR11() => Test(1);
        [MenuItem("FLH 2.7/Test FSR 1.2 doorway in Play Mode")]
        public static void TestFSR12() => Test(2);
        static void Test(int room)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            FLHFloorOneValidation.PreparePreviews(); FLHFloorOneValidation.Validate();
            var catalog = CampusCatalog.Load();
            foreach (string id in new[] { "f1-fsr11", "f1-fsr12" })
            {
                var door = catalog.doors.Single(d => d.id == id + "-door");
                FLHDoorValidation.Check(door.walkwayId == "f1-walkway" && door.entryLabel == "Enter Classroom" && door.exitLabel == "Exit Classroom" && door.roomTypeLabel == "Classroom", "Correct Floor 1 classroom labels and route: " + id);
                FLHDoorValidation.Check(!door.entryOnly && door.exitUntilEnd && door.exitStartSeconds > 0, "Classroom exit through clip end: " + id);
            }
            var walkwayDoors = catalog.doors.Where(d => d.walkwayId == "f1-walkway").OrderBy(d => d.startSeconds).ToArray();
            for (int i = 1; i < walkwayDoors.Length; ++i)
                FLHDoorValidation.Check(walkwayDoors[i - 1].endSeconds <= walkwayDoors[i].startSeconds, "Adjacent classroom links do not overlap");
            FLHDoorValidation.Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetInt(Armed, room); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            int room = SessionState.GetInt(Armed, 0);
            if (room != 1 && room != 2) return;
            SessionState.EraseInt(Armed);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            var runner = viewer.gameObject.AddComponent<FLHHumanResourcesDoorTestRunner>();
            runner.viewer = viewer; runner.FloorId = "1"; runner.WalkwayId = "f1-walkway";
            runner.OfficeId = room == 1 ? "f1-fsr11" : "f1-fsr12";
            runner.DoorId = runner.OfficeId + "-door";
            runner.EntryCaption = "Enter Classroom"; runner.ExitCaption = "Exit Classroom"; runner.RoomType = "Classroom";
            runner.NativeWidth = 3840;
            var door = CampusCatalog.Load().doors.Single(d => d.id == runner.DoorId);
            runner.EntryStart = door.startSeconds;
            runner.EntryEnd = door.endSeconds;
            runner.EntrySample = runner.ReturnFallback = door.walkwayReturnSeconds;
            runner.EntryOffset1 = room == 1 ? .4 : 1.2;
            runner.EntryOffset2 = room == 1 ? 1.0 : 2.3;
            runner.ExitStart = room == 1 ? 6 : 5;
            runner.ExitSample = room == 1 ? 8 : 7;
            runner.EntryYaw = door.panelYaw;
            runner.ExitYaw = room == 1 ? 35 : 110;
            runner.LogPrefix = room == 1 ? "FLH_FSR11" : "FLH_FSR12";
            runner.PreviewPrefix = room == 1 ? "FLH27-FSR11" : "FLH27-FSR12";
        }
    }
}
