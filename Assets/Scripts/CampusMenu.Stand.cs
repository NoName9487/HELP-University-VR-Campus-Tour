using UnityEngine;

namespace FLH27
{
    // Where the polished menu stands. On a computer the camera draws it, so turned cards show real depth.
    // In the headset it stands still in front of the visitor, who can look along the curved wall, and it comes along when they turn away.
    public sealed partial class CampusMenu
    {
        const float MenuDistance = 2.7f, MenuDrop = .15f, TurnAway = 55, WalkAway = .7f;
        bool comingBack;

        void ProCanvas()
        {
            if (!pro || viewer.IsVR) return;
            Canvas.renderMode = RenderMode.ScreenSpaceCamera; Canvas.worldCamera = viewer.viewCamera; Canvas.planeDistance = 1;
        }
        // Straight ahead and level, whatever the tilt of the head.
        void FindStand(out Vector3 position, out Quaternion rotation)
        {
            var head = viewer.viewCamera.transform; Vector3 ahead = head.localRotation * Vector3.forward; ahead.y = 0;
            rotation = ahead.sqrMagnitude > .02f ? Quaternion.LookRotation(ahead) : Canvas.transform.parent == head.parent ? Canvas.transform.localRotation : Quaternion.identity;
            position = head.localPosition + rotation * new Vector3(0, -MenuDrop, MenuDistance);
        }
        void StandInFront()
        {
            FindStand(out var position, out var rotation); comingBack = false;
            Canvas.transform.SetParent(viewer.viewCamera.transform.parent, false);
            Canvas.transform.localPosition = position; Canvas.transform.localRotation = rotation;
        }
        void KeepInView()
        {
            var menu = Canvas.transform;
            // The opening screen moves with the head, so the menu waits behind it.
            if (WelcomeShowing || menu.parent != viewer.viewCamera.transform.parent) { StandInFront(); return; }
            FindStand(out var position, out var rotation);
            float turn = Quaternion.Angle(menu.localRotation, rotation);
            Vector3 middle = menu.localPosition - menu.localRotation * new Vector3(0, -MenuDrop, MenuDistance);
            float walked = Vector3.Distance(middle, viewer.viewCamera.transform.localPosition);
            if (turn > TurnAway || walked > WalkAway) comingBack = true;
            if (!comingBack) return;
            float step = 1 - Mathf.Exp(-5 * Mathf.Min(Time.unscaledDeltaTime, .05f));
            // Turns around the visitor instead of cutting through them.
            Quaternion now = Quaternion.Slerp(menu.localRotation, rotation, step);
            middle = Vector3.Lerp(middle, viewer.viewCamera.transform.localPosition, step);
            menu.localRotation = now; menu.localPosition = middle + now * new Vector3(0, -MenuDrop, MenuDistance);
            if (Quaternion.Angle(now, rotation) < 1 && walked < .05f) comingBack = false;
        }
    }
}
