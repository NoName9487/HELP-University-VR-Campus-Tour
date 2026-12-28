using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Menu and doorway selection is independent of the removed playback panel.
    public sealed class FLHRayTarget : MonoBehaviour
    {
        public Button button;
        public bool CanSelect => button != null && button.gameObject.activeInHierarchy && button.IsInteractable();
        public void Select(Vector3 point)
        {
            if (CanSelect)
                button.onClick.Invoke();
        }
    }

    public sealed class FLHRay : MonoBehaviour
    {
        public FLHViewer viewer;
        LineRenderer line, reticle;
        Material material;
        CampusCardFocus hovered;
        void Start()
        {
            line = gameObject.AddComponent<LineRenderer>();
            material = new Material(Resources.Load<Material>("FLHRay")); line.material = material;
            line.startWidth = 0.003f; line.endWidth = 0.0015f; line.positionCount = 2;
            line.startColor = line.endColor = new Color(0.35f, 0.91f, 0.75f, 0.8f);
            line.useWorldSpace = true;
            var cursor = new GameObject("Door selection reticle");
            cursor.transform.SetParent(transform, false);
            reticle = cursor.AddComponent<LineRenderer>();
            reticle.material = material; reticle.useWorldSpace = true;
            reticle.positionCount = 33; reticle.startWidth = reticle.endWidth = .003f;
        }
        void Update()
        {
            line.enabled = viewer.IsVR && viewer.Action("RightTracked").ReadValue<float>() > 0;
            if (!line.enabled)
            {
                reticle.enabled = false;
                if (hovered != null) hovered.SetHover(false); hovered = null; return;
            }
            Transform origin = viewer.viewCamera.transform.parent;
            Vector3 position = origin.TransformPoint(viewer.Action("RightPosition").ReadValue<Vector3>());
            Quaternion rotation = origin.rotation * viewer.Action("RightRotation").ReadValue<Quaternion>();
            Vector3 direction = rotation * Vector3.forward;
            bool doorVisible = !viewer.MenuOpen && viewer.Doors != null && ((viewer.Doors.Canvas != null && viewer.Doors.Canvas.gameObject.activeInHierarchy) || viewer.Doors.ReturnVisible);
            if (viewer.MenuOpen || doorVisible) Physics.SyncTransforms();
            bool hit = Physics.Raycast(position, direction, out RaycastHit info, 5);
            FLHRayTarget target = hit ? info.collider.GetComponent<FLHRayTarget>() : null;
            // A door pop-up is drawn over the floor plan, so its buttons also win where the two overlap.
            if (hit && doorVisible && TryFindCoveredDoor(position, direction, info, out RaycastHit door))
            { info = door; target = door.collider.GetComponent<FLHRayTarget>(); }
            // Only assist when the ray misses entirely and exactly one active door button
            // is close to it. Direct hits and all menu targeting retain their existing behaviour.
            if (!hit && doorVisible && TryFindDoorTarget(position, direction, out RaycastHit assisted))
            {
                info = assisted; hit = true; target = info.collider.GetComponent<FLHRayTarget>();
            }
            bool selectable = target != null && target.CanSelect;
            var nextHover = hit ? info.collider.GetComponent<CampusCardFocus>() : null;
            if (nextHover != hovered) { if (hovered != null) hovered.SetHover(false); hovered = nextHover; if (hovered != null) hovered.SetHover(true); }
            Vector3 end = hit ? info.point : position + direction * 2.5f;
            line.SetPosition(0, position); line.SetPosition(1, end);
            line.startColor = line.endColor = selectable ? new Color(.25f,.9f,1,1) : new Color(.48f,.82f,.9f,.8f);
            if (viewer.professionalLook)
            {
                // Faint at the hand, bright at the target: easy to aim without covering the view.
                Color tip = selectable ? FLHStyle.Cyan : new Color(.86f, .94f, 1, .75f), hand = FLHStyle.Blue; hand.a = .3f;
                line.startColor = hand; line.endColor = tip;
            }
            reticle.enabled = doorVisible || (viewer.professionalLook && viewer.MenuOpen && hit);
            if (reticle.enabled) DrawReticle(end, position, selectable);
            if (selectable && viewer.Action("Select").WasPressedThisFrame()) target.Select(info.point);
        }
        internal bool TryFindCoveredDoor(Vector3 origin, Vector3 direction, RaycastHit first, out RaycastHit chosen)
        {
            chosen = default;
            if (viewer.Doors.Canvas == null || first.collider.name != "Walkway map panel") return false;
            foreach (var candidate in Physics.RaycastAll(origin, direction, 5))
            {
                var next = candidate.collider.GetComponent<FLHRayTarget>();
                if (next == null || !next.CanSelect || !candidate.collider.transform.IsChildOf(viewer.Doors.Canvas.transform)) continue;
                chosen = candidate; return true;
            }
            return false;
        }
        bool TryFindDoorTarget(Vector3 origin, Vector3 direction, out RaycastHit chosen)
        {
            chosen = default;
            FLHRayTarget found = null;
            foreach (var candidate in Physics.SphereCastAll(origin, .03f, direction, 5))
            {
                var next = candidate.collider.GetComponent<FLHRayTarget>();
                if (next == null || !next.CanSelect) continue;
                bool onDoor = (viewer.Doors.Canvas != null && candidate.collider.transform.IsChildOf(viewer.Doors.Canvas.transform)) ||
                              (viewer.Doors.ReturnCanvas != null && candidate.collider.transform.IsChildOf(viewer.Doors.ReturnCanvas.transform));
                if (!onDoor) continue;
                if (found != null && found != next) return false;
                found = next; chosen = candidate;
            }
            return found != null;
        }
        void DrawReticle(Vector3 point, Vector3 origin, bool selectable)
        {
            Vector3 toward = point - origin;
            if (toward.sqrMagnitude < .0001f) return;
            Quaternion facing = Quaternion.LookRotation(toward.normalized);
            Vector3 centre = point - toward.normalized * .012f;
            float radius = selectable ? .022f : .015f;
            reticle.startColor = reticle.endColor = selectable ? new Color(.25f,.95f,1,1) : new Color(.8f,.94f,1,.7f);
            for (int i = 0; i <= 32; i++)
            {
                float angle = i * Mathf.PI * 2 / 32;
                reticle.SetPosition(i, centre + facing * new Vector3(Mathf.Cos(angle)*radius, Mathf.Sin(angle)*radius, 0));
            }
        }
        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
