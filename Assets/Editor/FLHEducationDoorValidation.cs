using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHEducationDoorValidation
    {
        const string Armed = "FLH27.EducationDoorTest";
        static FLHEducationDoorValidation() { EditorApplication.playModeStateChanged += OnPlay; }
        [MenuItem("FLH 2.7/Test Education office doorway in Play Mode")]
        public static void Test()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
            FLHFloorOneValidation.PreparePreviews(); FLHFloorOneValidation.Validate();
            var catalog = CampusCatalog.Load();
            var door = catalog.doors.Single(d => d.id == "f1-education-office-door");
            FLHDoorValidation.Check(door.walkwayId == "f1-walkway" && door.classroomId == "f1-education-office", "Correct Floor 1 office route");
            FLHDoorValidation.Check(door.startSeconds == 0 && door.Contains(door.walkwayId, door.walkwayReturnSeconds), "Education walkway timing and direct-entry return");
            FLHDoorValidation.Check(door.exitStartSeconds == 3 && door.exitUntilEnd && !door.entryOnly, "Glass office exit through video end");
            FLHDoorValidation.Check(door.entryLabel == "Enter Office" && door.exitLabel == "Exit Office" && door.roomTypeLabel == "Office", "Education office captions");
            FLHDoorValidation.Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/FLH27.unity", "Existing scene open");
            SessionState.SetBool(Armed, true); EditorApplication.isPlaying = true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed, false)) return;
            SessionState.SetBool(Armed, false);
            var viewer = UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            var runner = viewer.gameObject.AddComponent<FLHHumanResourcesDoorTestRunner>();
            runner.viewer = viewer;
            runner.FloorId = "1"; runner.WalkwayId = "f1-walkway";
            runner.OfficeId = "f1-education-office"; runner.DoorId = "f1-education-office-door";
            runner.NativeWidth = 3840;
            var door = CampusCatalog.Load().doors.Single(d => d.id == runner.DoorId);
            runner.EntryStart = door.startSeconds; runner.EntryEnd = door.endSeconds;
            runner.EntrySample = runner.ReturnFallback = door.walkwayReturnSeconds;
            runner.EntryOffset1 = .5; runner.EntryOffset2 = 1;
            runner.ExitStart = 3; runner.ExitSample = 5;
            runner.EntryYaw = door.panelYaw; runner.ExitYaw = 75;
            runner.LogPrefix = "FLH_EDUCATION"; runner.PreviewPrefix = "FLH27-Education";
        }
    }
}
