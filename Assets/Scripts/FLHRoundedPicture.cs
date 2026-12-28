using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Picture with smooth rounded corners. A mask can only cut whole pixels, which left the card corners jagged.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FLHRoundedPicture : RawImage
    {
        const int Steps = 10;
        const float Feather = .7f;
        const int Bands = 12;
        int axis = 1;
        float topLeft, topRight, bottomRight, bottomLeft, fadeLow, fadeHigh;

        // The picture is clear below low and complete above high (heights from its bottom edge).
        public void SetFade(float low, float high) { fadeLow = low; fadeHigh = high; axis = 1; SetVerticesDirty(); }
        // The same fade from the left edge: clear before low, complete after high.
        public void SetSideFade(float low, float high) { fadeLow = low; fadeHigh = high; axis = 0; SetVerticesDirty(); }

        public void SetCorners(float tl, float tr, float br, float bl)
        {
            topLeft = tl; topRight = tr; bottomRight = br; bottomLeft = bl; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null) return;
            Rect rect = rectTransform.rect;
            const int count = (Steps + 1) * 4;
            Color solid = color, clear = color; clear.a = 0;
            if (fadeHigh > fadeLow) { AddFaded(mesh, rect, count); return; }
            Add(mesh, rect, rect.center, solid);
            for (int i = 0; i < count; ++i)
            {
                Vector2 edge = Outline(rect, i, out Vector2 outwards);
                Add(mesh, rect, edge - outwards * Feather, solid);
                Add(mesh, rect, edge, clear);
            }
            for (int i = 0; i < count; ++i)
            {
                int a = 1 + i * 2, b = 1 + (i + 1) % count * 2;
                mesh.AddTriangle(0, a, b);
                mesh.AddTriangle(a, a + 1, b + 1); mesh.AddTriangle(a, b + 1, b);
            }
        }
        // Cut into level bands, so the fade is even and no triangle edges show in it.
        void AddFaded(VertexHelper mesh, Rect rect, int count)
        {
            var shape = new List<Vector2>(count);
            for (int i = 0; i < count; ++i)
            {
                Vector2 edge = Outline(rect, i, out Vector2 outwards); shape.Add(edge - outwards * Feather);
            }
            float low = rect.min[axis] + fadeLow, high = rect.min[axis] + fadeHigh;
            for (int band = 0; band <= Bands; ++band)
            {
                float from = Mathf.Lerp(low, high, band / (float)Bands), to = band == Bands ? rect.max[axis] : Mathf.Lerp(low, high, (band + 1f) / Bands);
                var part = Cut(Cut(shape, from, 1), to, -1);
                int first = mesh.currentVertCount;
                foreach (var point in part) Add(mesh, rect, point, Faded(point[axis], low, high));
                for (int i = 2; i < part.Count; ++i) mesh.AddTriangle(first, first + i - 1, first + i);
            }
            // Soft outer edge.
            for (int i = 0; i < count; ++i)
            {
                Vector2 a = Outline(rect, i, out _), b = Outline(rect, (i + 1) % count, out _), c = shape[i], d = shape[(i + 1) % count];
                Color clear = color; clear.a = 0;
                int first = mesh.currentVertCount;
                Add(mesh, rect, c, Faded(c[axis], low, high)); Add(mesh, rect, a, clear); Add(mesh, rect, b, clear); Add(mesh, rect, d, Faded(d[axis], low, high));
                mesh.AddTriangle(first, first + 1, first + 2); mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
        Color Faded(float at, float low, float high)
        {
            float amount = Mathf.InverseLerp(low, high, at); Color tint = color;
            tint.a *= axis == 0 ? amount * amount : amount; return tint;
        }
        // Keeps the part of a shape past (side 1) or before (side -1) a line across the fade.
        List<Vector2> Cut(List<Vector2> shape, float level, int side)
        {
            var kept = new List<Vector2>(shape.Count + 2);
            for (int i = 0; i < shape.Count; ++i)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Count];
                float da = (a[axis] - level) * side, db = (b[axis] - level) * side;
                if (da >= 0) kept.Add(a);
                if (da > 0 && db < 0 || da < 0 && db > 0) { var cross = Vector2.Lerp(a, b, da / (da - db)); cross[axis] = level; kept.Add(cross); }
            }
            return kept;
        }
        void Add(VertexHelper mesh, Rect rect, Vector2 point, Color tint)
        {
            var uv = new Vector2(Mathf.InverseLerp(rect.xMin, rect.xMax, point.x), Mathf.InverseLerp(rect.yMin, rect.yMax, point.y));
            mesh.AddVert(point, tint, new Vector2(uvRect.x + uvRect.width * uv.x, uvRect.y + uvRect.height * uv.y));
        }
        // Clockwise from the top of the top-right corner.
        Vector2 Outline(Rect rect, int index, out Vector2 outwards)
        {
            int corner = index / (Steps + 1);
            float angle = (90 - corner * 90 - index % (Steps + 1) * 90f / Steps) * Mathf.Deg2Rad;
            outwards = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float radius = corner == 0 ? topRight : corner == 1 ? bottomRight : corner == 2 ? bottomLeft : topLeft;
            var centre = new Vector2(corner < 2 ? rect.xMax - radius : rect.xMin + radius,
                corner == 0 || corner == 3 ? rect.yMax - radius : rect.yMin + radius);
            return centre + outwards * radius;
        }
    }
}
