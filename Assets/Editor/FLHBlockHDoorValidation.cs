
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHBlockHDoorValidation
    {
        const string RunOnPlay = "FLH27.BlockHDoorTest";
        static FLHBlockHDoorValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RunOnPlay, false)) return;
                SessionState.SetBool(RunOnPlay, false);
                StartCheck();
            };
        }

        [MenuItem("FLH 2.7/Test Block H doorway panels", priority = -200)]
        public static void CheckInPlayMode()
        {
            if (EditorApplication.isPlaying)
            {
                StartCheck();
                return;
            }
            SessionState.SetBool(RunOnPlay, true);
            EditorApplication.isPlaying = true;
        }

        static void StartCheck()
        {
            var viewer = Object.FindFirstObjectByType<FLHViewer>();
            if (viewer == null)
            {
                Debug.LogError("Block H panel check requires the FLH27 tour scene.");
                return;
            }
            var check = viewer.gameObject.AddComponent<FLHBlockHDoorTest>();
            check.viewer = viewer;
        }
    }

    public sealed class FLHBlockHDoorTest : MonoBehaviour
    {
        public FLHViewer viewer;

        IEnumerator Start()
        {
            var catalog = CampusCatalog.Load();
            var block = catalog.blocks.Single(item => item.id == "H");
            yield return WaitUntilSettled();
            int checkedDoors = 0;
            foreach (var floor in block.floors)
            {
                var walkway = floor.locations.Single(location => location.kind == "Walkway");
                viewer.Menu.OpenMap();
                viewer.Menu.ChooseBlock(block.id);
                viewer.Menu.ChooseFloor(floor.id);
                if (!viewer.Menu.ChooseLocation(walkway.id))
                {
                    Debug.LogError($"Block H menu could not load {walkway.id}.");
                    yield break;
                }
                var doors = catalog.doors.Where(door => door.walkwayId == walkway.id).ToArray();
                foreach (var door in doors)
                {
                    yield return WaitUntilSettled();
                    var room = catalog.FindLocation(door.classroomId);
                    double time = door.entryOnly ? (door.startSeconds + door.endSeconds) / 2 : door.walkwayReturnSeconds;
                    viewer.LoadLocation(walkway, time);
                    yield return WaitUntilSettled(time);
                    bool hasTour = !string.IsNullOrEmpty(room.video);
                    if (!viewer.Ready || viewer.Seeking || Mathf.Abs((float)(viewer.TimeSeconds - time)) > .12f ||
                        viewer.Doors.ActiveDoor?.id != door.id || !viewer.Doors.Visible ||
                        viewer.Doors.EnterButton.gameObject.activeSelf != hasTour ||
                        !viewer.Doors.Canvas.GetComponentsInChildren<Text>().Any(label => label.text == room.name))
                    {
                        Debug.LogError($"FLH_BLOCK_H_PANEL_FAILED: {room.name} at {viewer.TimeSeconds:F2}s; " +
                            $"location={viewer.CurrentLocationId}, active={viewer.Doors.ActiveDoor?.id}, " +
                            $"visible={viewer.Doors.Visible}, menu={viewer.MenuOpen}, ready={viewer.Ready}, seeking={viewer.Seeking}, button={viewer.Doors.EnterButton.gameObject.activeSelf}.");
                        yield break;
                    }
                    ++checkedDoors;
                }
            }

            // Leave the Editor showing the Digital Lab entrance.
            const double previewTime = 90.45;
            var reportedDoor = catalog.doors.Single(door => door.id == "h-digital-lab-door");
            viewer.LoadLocation(catalog.FindLocation(reportedDoor.walkwayId), previewTime);
            yield return WaitUntilSettled(previewTime);
            if (viewer.Doors.ActiveDoor?.id != reportedDoor.id || !viewer.Doors.Visible)
            {
                Debug.LogError("FLH_BLOCK_H_PANEL_FAILED: Digital Lab at the glass entrance");
                yield break;
            }
            if (!viewer.IsVR)
            {
                float initialYaw = viewer.initialYaw;
                viewer.initialYaw = reportedDoor.EntryRotationAt(viewer.TimeSeconds).eulerAngles.y;
                viewer.ResetView();
                viewer.initialYaw = initialYaw;
            }
            Debug.Log($"FLH_BLOCK_H_PANELS_OK: {checkedDoors} doorway panels, correct titles and entry buttons, Digital Lab visible at {viewer.TimeSeconds:F2}s.");
            Destroy(this);
        }

        IEnumerator WaitUntilSettled(double time = -1)
        {
            float deadline = Time.realtimeSinceStartup + 20;
            while ((!viewer.Ready || viewer.Seeking || (time >= 0 && System.Math.Abs(viewer.TimeSeconds - time) > .12)) && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForEndOfFrame();
        }
    }
}

