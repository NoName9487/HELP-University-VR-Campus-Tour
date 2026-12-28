using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FLH27
{
    // Shows the real room (Quest passthrough) behind the menu. The 360 tour comes back as soon as the menu closes.
    // Used when "Menu Background" on the viewer object is set to Real Room.
    public sealed class FLHRealRoom : MonoBehaviour
    {
        public FLHViewer viewer;
        public bool Showing { get; private set; }
        readonly List<XRCameraSubsystem> cameras = new List<XRCameraSubsystem>();
        ARCameraManager room;
        CameraClearFlags tourFlags;
        Color tourColor;
        bool reported;

        void LateUpdate()
        {
            // Also runs behind the opening photo, so the room is ready when that fades away.
            bool wanted = viewer.IsVR && viewer.MenuOpen && viewer.professionalLook && viewer.menuBackground == MenuBackground.RealRoom;
            if (wanted && room == null)
            {
                SubsystemManager.GetSubsystems(cameras);
                if (cameras.Count > 0) room = viewer.viewCamera.gameObject.AddComponent<ARCameraManager>();
                else if (!reported)
                {
                    reported = true;
                    Debug.Log("FLH_REAL_ROOM: passthrough is not available here, so the tour stays behind the menu.");
                }
            }
            if (room != null && room.enabled != wanted) room.enabled = wanted;
            Show(wanted && room != null && room.subsystem != null && room.subsystem.running);
        }

        void Show(bool show)
        {
            if (show == Showing) return;
            var view = viewer.viewCamera;
            if (show)
            {
                tourFlags = view.clearFlags; tourColor = view.backgroundColor;
                // The headset draws the room wherever this camera leaves the picture completely clear.
                view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = Color.clear;
                Debug.Log("FLH_REAL_ROOM: showing the real room behind the menu.");
            }
            else { view.clearFlags = tourFlags; view.backgroundColor = tourColor; }
            Showing = show;
        }
        void OnDisable()
        {
            if (viewer != null && viewer.viewCamera != null) Show(false);
            if (room != null) room.enabled = false;
        }
    }
}
