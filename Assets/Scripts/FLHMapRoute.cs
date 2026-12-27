using System;
using UnityEngine;

namespace FLH27
{
    // Where the camera walks on the white floor plans.
    // Each route is a list of (video second, across, down): across and down are fractions of the plan
    // picture, measured from its top-left corner. The times come from doors passed in the recordings,
    // so the position is a close estimate, not GPS.
    public sealed class FLHMapRoute
    {
        public readonly string location;
        // Direction of the walk on the plan: 0 = up, 90 = left, 180 = down, -90 = right.
        public readonly float planHeading;
        // The viewer yaw that looks straight along the walk.
        public readonly float forwardYaw;
        readonly float[] points;
        // Optional (video second, direction on the plan) pairs for recordings that turn round.
        float[] turns;

        FLHMapRoute(string location, float planHeading, float forwardYaw, params float[] points)
        {
            this.location = location; this.planHeading = planHeading;
            this.forwardYaw = forwardYaw; this.points = points;
        }

        FLHMapRoute Turning(params float[] headings) { turns = headings; return this; }

        static readonly FLHMapRoute[] Routes =
        {
            // Starts outside the building, passes under the stairs, both lecture theatre doors and the lift lobby.
            new FLHMapRoute("b-g-walkway", 0f, 90f, 0f,0.373f,0.969f, 7.5f,0.373f,0.899f, 12.6f,0.383f,0.791f, 15.2f,0.386f,0.684f, 20.2f,0.386f,0.513f, 27.3f,0.386f,0.401f),
            // From the stairs past the toilets, lift lobby, ISD and Registry to the Bursary end.
            new FLHMapRoute("b-1-walkway", 0f, 90f, 0f,0.322f,0.683f, 2.7f,0.322f,0.619f, 8.8f,0.322f,0.480f, 14.5f,0.322f,0.404f, 21f,0.322f,0.332f, 27.3f,0.319f,0.177f),
            // From the stairs past the lift lobby and the Block A corridor.
            new FLHMapRoute("b-2-walkway", 0f, 90f, 0f,0.348f,0.702f, 2.6f,0.348f,0.636f, 9.2f,0.348f,0.520f, 13.6f,0.348f,0.426f, 21f,0.348f,0.340f, 25.5f,0.348f,0.260f),
            // From the stairs past the lift lobby and lounge to the roof garden.
            new FLHMapRoute("b-3-walkway", 0f, 90f, 0f,0.451f,0.790f, 2.9f,0.451f,0.723f, 9.7f,0.451f,0.645f, 14.9f,0.451f,0.446f, 22f,0.451f,0.305f, 28.1f,0.451f,0.252f),
            new FLHMapRoute("b-4-walkway", 0f, 90f, 0f,0.550f,0.790f, 2.6f,0.550f,0.723f, 9.4f,0.550f,0.645f, 14.9f,0.550f,0.446f, 21.6f,0.550f,0.305f, 26.4f,0.550f,0.244f),
            new FLHMapRoute("b-5-walkway", 0f, 90f, 0f,0.550f,0.790f, 2.7f,0.550f,0.723f, 9.7f,0.550f,0.645f, 15.1f,0.550f,0.446f, 22f,0.550f,0.305f, 26.9f,0.550f,0.244f),
            new FLHMapRoute("b-6-walkway", 0f, 90f, 0f,0.550f,0.790f, 3f,0.550f,0.723f, 10.5f,0.550f,0.645f, 16.6f,0.550f,0.446f, 25.9f,0.550f,0.305f, 28.4f,0.550f,0.277f),
            // Courtyard side: Student Lounge on the left, Lecture Theatre 1 on the right.
            new FLHMapRoute("a-g-walkway", -90f, 90f, 0f,0.526f,0.323f, 3.6f,0.698f,0.323f, 10.8f,0.926f,0.323f),
            // Inside the Student Lounge, walking towards Block B.
            new FLHMapRoute("a-g-hallway", 90f, 90f, 0f,0.922f,0.254f, 8.4f,0.698f,0.254f, 11.6f,0.608f,0.254f),
            // Lecture Theatre 1 side of the courtyard.
            new FLHMapRoute("a-g-entrance2", -90f, 95f, 0f,0.555f,0.355f, 3.7f,0.698f,0.355f, 7.3f,0.842f,0.355f, 8.4f,0.884f,0.355f),
            // The brick-screen passage outside Lecture Theatre 2.
            new FLHMapRoute("a-g-entrance", -90f, 89f, 0f,0.555f,0.840f, 3.7f,0.698f,0.840f, 7.2f,0.842f,0.840f, 8.1f,0.880f,0.840f),
            // Studios on the left, library doors on the right.
            new FLHMapRoute("a-1-walkway", -90f, 90f, 0f,0.493f,0.350f, 4.2f,0.658f,0.350f, 8.3f,0.773f,0.350f, 10f,0.830f,0.350f),
            // Recorded walking back towards Block B.
            new FLHMapRoute("a-2-walkway", 90f, 85f, 0f,0.891f,0.338f, 7.6f,0.659f,0.338f, 14.9f,0.426f,0.338f),
            // Across the roof garden towards Block B.
            new FLHMapRoute("a-3-walkway", 90f, 89f, 0f,0.751f,0.258f, 10.6f,0.507f,0.258f),
            // Block F: down the corridor, a U-turn to the right at the far stairs, then back up.
            new FLHMapRoute("f1-walkway", 180f, 90f, 0f,0.288f,0.217f, 4.5f,0.288f,0.295f, 9.7f,0.288f,0.390f, 16.9f,0.288f,0.521f, 20.8f,0.288f,0.595f, 26.4f,0.288f,0.701f, 30.9f,0.288f,0.788f, 31.8f,0.288f,0.794f, 32.6f,0.288f,0.784f, 37.7f,0.288f,0.701f, 43.4f,0.288f,0.595f, 47.8f,0.288f,0.521f, 53.4f,0.288f,0.390f, 59.1f,0.288f,0.295f, 63.6f,0.288f,0.223f).Turning(31.2f,180f, 31.4f,165f, 31.8f,130f, 32.2f,99f, 32.6f,64f, 33f,34f, 33.6f,19f, 34.2f,4f, 35f,0f),
            new FLHMapRoute("f2-walkway", 180f, 90f, 0f,0.288f,0.211f, 3.6f,0.288f,0.236f, 12.8f,0.288f,0.325f, 17.3f,0.288f,0.390f, 25.8f,0.288f,0.521f, 30.6f,0.288f,0.595f, 43.8f,0.288f,0.788f, 46f,0.288f,0.792f, 47.2f,0.288f,0.780f, 58.6f,0.288f,0.595f, 62.7f,0.288f,0.521f, 69f,0.288f,0.390f, 72.4f,0.288f,0.325f, 82.6f,0.288f,0.204f).Turning(43.5f,180f, 44f,172f, 44.5f,163f, 45f,133f, 45.5f,94f, 46f,50f, 46.5f,19f, 47.2f,10f, 48f,0f),
            new FLHMapRoute("f3-walkway", 180f, 90f, 0f,0.288f,0.211f, 10.4f,0.288f,0.325f, 13.8f,0.288f,0.390f, 20.8f,0.288f,0.521f, 24.5f,0.288f,0.595f, 30f,0.288f,0.701f, 35.5f,0.288f,0.788f, 36.8f,0.288f,0.795f, 38f,0.288f,0.788f, 43f,0.288f,0.701f, 48.3f,0.288f,0.595f, 51.9f,0.288f,0.521f, 58.3f,0.288f,0.390f, 61.3f,0.288f,0.325f, 70.6f,0.288f,0.204f).Turning(35.3f,180f, 36f,171f, 36.5f,156f, 37f,90f, 37.5f,27f, 38f,2f, 38.5f,0f),
            new FLHMapRoute("f4-walkway", 180f, 90f, 0f,0.288f,0.206f, 4.6f,0.288f,0.236f, 13.3f,0.288f,0.325f, 18f,0.288f,0.390f, 27.3f,0.288f,0.521f, 36f,0.288f,0.644f, 46f,0.288f,0.784f, 47.5f,0.288f,0.794f, 49.5f,0.288f,0.780f, 59.2f,0.288f,0.644f, 67f,0.288f,0.521f, 75f,0.288f,0.390f, 79f,0.288f,0.325f, 85.2f,0.288f,0.236f, 89.4f,0.288f,0.204f).Turning(45.5f,180f, 46.5f,171f, 47f,154f, 47.5f,118f, 48f,67f, 48.5f,20f, 49f,4f, 49.5f,0f),
            // Block H Ground Floor: once round the hall, measured from the recording itself.
            new FLHMapRoute("h-g-walkway", 14f, 90f, 0f,0.527f,0.932f, 3.6f,0.495f,0.888f, 8.8f,0.397f,0.843f, 12.4f,0.358f,0.795f, 16f,0.332f,0.747f, 20.4f,0.328f,0.679f, 36f,0.328f,0.405f, 42.8f,0.325f,0.274f, 44f,0.334f,0.256f, 45.6f,0.371f,0.246f, 48f,0.442f,0.248f, 54f,0.655f,0.255f, 55.2f,0.685f,0.263f, 56f,0.691f,0.275f, 62.4f,0.684f,0.386f, 74.4f,0.684f,0.564f, 83.6f,0.684f,0.731f, 87.6f,0.682f,0.791f, 88.8f,0.667f,0.807f, 90.8f,0.624f,0.825f, 95.6f,0.537f,0.837f, 96.6f,0.528f,0.838f)
                .Turning(0f,14f, 2.8f,15f, 3.6f,24f, 4.8f,47f, 6f,53f, 8.8f,43f, 11.2f,19f, 14f,14f, 16.4f,1f, 42.4f,3f, 43.6f,-12f, 45.2f,-69f, 46f,-87f, 54.4f,-89f, 55.2f,-113f, 56.4f,-171f, 57.2f,-183f, 88f,-182f, 89.2f,-189f, 91.6f,-248f, 92.4f,-262f, 94f,-273f, 96.6f,-271f),
            // Block H Floor 1: once round the hall, measured from the recording itself.
            new FLHMapRoute("h-1-walkway", -7f, 90f, 0f,0.466f,0.683f, 4f,0.458f,0.644f, 9.2f,0.362f,0.611f, 13.2f,0.318f,0.552f, 15.6f,0.327f,0.509f, 28.8f,0.329f,0.280f, 30.8f,0.368f,0.251f, 32.4f,0.408f,0.243f, 40.8f,0.628f,0.256f, 42f,0.651f,0.266f, 43.6f,0.663f,0.290f, 46.4f,0.662f,0.338f, 52.4f,0.634f,0.438f, 62.4f,0.492f,0.564f, 65.6f,0.495f,0.607f, 66.8f,0.494f,0.615f)
                .Turning(0f,-7f, 3.2f,5f, 3.6f,14f, 4.8f,58f, 5.2f,67f, 6f,69f, 8.8f,47f, 10.4f,27f, 14f,3f, 29.6f,-2f, 30.4f,-14f, 32f,-75f, 32.8f,-92f, 38.8f,-86f, 40.4f,-91f, 41.2f,-103f, 42.8f,-162f, 44f,-176f, 52.4f,-186f, 54f,-213f, 54.8f,-217f, 60.8f,-204f, 64.8f,-183f, 66.8f,-180f),
        };

        public static FLHMapRoute Find(string location)
        {
            return Array.Find(Routes, route => route.location == location);
        }

        // Position relative to the centre of a plan drawn at the given size.
        public Vector2 PositionAt(double time, Vector2 planSize)
        {
            int last = points.Length - 3;
            float across = points[last + 1], down = points[last + 2];
            if (time <= points[0]) { across = points[1]; down = points[2]; }
            else for (int i = 0; i < last; i += 3)
            {
                if (time > points[i + 3]) continue;
                float part = Mathf.InverseLerp(points[i], points[i + 3], (float)time);
                across = Mathf.Lerp(points[i + 1], points[i + 4], part);
                down = Mathf.Lerp(points[i + 2], points[i + 5], part);
                break;
            }
            return new Vector2((across - .5f) * planSize.x, (.5f - down) * planSize.y);
        }

        float HeadingAt(double time)
        {
            if (turns == null || time <= turns[0]) return planHeading;
            for (int i = 0; i + 3 < turns.Length; i += 2)
                if (time <= turns[i + 2])
                    return Mathf.Lerp(turns[i + 1], turns[i + 3], Mathf.InverseLerp(turns[i], turns[i + 2], (float)time));
            return turns[turns.Length - 1];
        }

        public float ArrowAngle(double time, float viewerYaw)
        {
            return HeadingAt(time) - Mathf.DeltaAngle(forwardYaw, viewerYaw);
        }
    }
}
