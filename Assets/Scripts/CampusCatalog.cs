using System;
using UnityEngine;

namespace FLH27
{
    [Serializable] public sealed class CampusCatalog
    {
        public CampusBlock[] blocks;
        public CampusFacility[] facilities;
        public CampusDoor[] doors;
        public CampusLocation FindLocation(string id)
        {
            foreach (var block in blocks ?? Array.Empty<CampusBlock>())
                foreach (var floor in block.floors ?? Array.Empty<CampusFloor>())
                    foreach (var location in floor.locations ?? Array.Empty<CampusLocation>())
                        if (location.id == id) return location;
            return null;
        }
        public static CampusCatalog Load()
        {
            var file = Resources.Load<TextAsset>("Campus/CampusCatalog");
            if (file == null) throw new InvalidOperationException("Campus/CampusCatalog.json is missing.");
            return JsonUtility.FromJson<CampusCatalog>(file.text);
        }
    }
    [Serializable] public sealed class CampusBlock
    {
        public string id, name, description;
        public int art;
        public CampusFloor[] floors;
    }
    [Serializable] public sealed class CampusFloor
    {
        public string id, name, description, floorPlan, thumbnail;
        // Roomier card: the place count moves onto the photo so the description has space.
        public bool spaciousCard;
        public CampusLocation[] locations;
    }
    [Serializable] public sealed class CampusLocation
    {
        public string id, name, kind, description, video, original, poster, thumbnail;
        public string purpose, capacity, facilities, openingHours;
        public float yaw = 90;
        public int art = 13;
    }
    [Serializable] public sealed class CampusFacility
    {
        public string id, name, description, locationId;
        // Optional details for the facility page. Photo focus: 0 keeps the top of the picture, 1 keeps the bottom.
        public string about, location, goodFor;
        // Optional picture for the facility pages only; otherwise the tour preview is used.
        public string photo;
        public float photoFocus = .5f;
        public int art;
        public CampusLocation tour;
    }
    [Serializable] public sealed class CampusDoor
    {
        public string id, walkwayId, classroomId, locationLabel;
        public string entryLabel, roomTypeLabel, exitLabel;
        public bool entryOnly;
        public float startSeconds, endSeconds;
        public float panelYaw = 115, panelPitch = -2;
        public CampusDoorPose[] entryTrack, exitTrack;
        public float exitStartSeconds, exitEndSeconds, exitPanelYaw, exitPanelPitch;
        public bool exitUntilEnd;
        public float walkwayReturnSeconds;
        // Measured doorway bearings in the equirectangular recording, never headset-relative.
        // Evaluate the displayed forward timeline so pause, reverse and seeking agree exactly.
        public Quaternion EntryRotationAt(double seconds) => RotationAt(entryTrack, seconds, panelYaw, panelPitch);
        public Quaternion ExitRotationAt(double seconds) => RotationAt(exitTrack, seconds, exitPanelYaw, exitPanelPitch);
        static Quaternion RotationAt(CampusDoorPose[] track, double seconds, float yaw, float pitch)
        {
            if (track == null || track.Length == 0 || double.IsNaN(seconds))
                return Quaternion.Euler(pitch, yaw, 0);
            var previous = track[0];
            for (int i = 1; i < track.Length; i++)
            {
                var next = track[i];
                if (seconds <= next.seconds)
                {
                    float t = Mathf.InverseLerp(previous.seconds, next.seconds, (float)seconds);
                    return Quaternion.Euler(Mathf.Lerp(previous.pitch, next.pitch, t),
                        Mathf.LerpAngle(previous.yaw, next.yaw, t), 0);
                }
                previous = next;
            }
            return Quaternion.Euler(previous.pitch, previous.yaw, 0);
        }
        public bool Contains(string locationId, double seconds) => locationId == walkwayId &&
            !double.IsNaN(seconds) && seconds >= startSeconds && seconds < endSeconds;
        public bool ContainsExit(string locationId, double seconds) => !entryOnly && locationId == classroomId &&
            !double.IsNaN(seconds) && !double.IsInfinity(seconds) && seconds >= exitStartSeconds &&
            (exitUntilEnd || seconds < exitEndSeconds);
    }
    [Serializable] public sealed class CampusDoorPose
    {
        public float seconds, yaw, pitch;
    }
}
