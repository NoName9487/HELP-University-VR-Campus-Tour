using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Rounded translucent glass, gradient edge and soft neon falloff in one UI mesh.
    // Uses the built-in stereo-capable UI material: no blur pass, bloom or extra camera.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FLHGlassCard : MaskableGraphic
    {
        public float Focus { get; private set; }
        const int CornerSteps = 8, Count = (CornerSteps+1)*4;
        const float Radius = 18;
        // Polished look: the same plain card and pill shapes as the rest of the tour.
        bool modern, action, primary;
        float corner;
        public void SetModern(bool on, float radius = 0, bool isButton = false, bool isPrimary = false)
        {
            modern = on; corner = radius; action = isButton; primary = isPrimary; SetVerticesDirty();
        }
        void DrawModern(VertexHelper mesh, Rect rect)
        {
            float radius = Mathf.Min(corner, Mathf.Min(rect.width, rect.height) * .5f);
            for (int i = 0; i < 4; ++i)
            {
                Rect soft = Expand(rect, i * 3); soft.position += new Vector2(0, -5);
                Color shade = new Color(0, .01f, .03f, .11f); Fill(mesh, soft, radius + i * 3, shade, shade);
            }
            Color face = primary ? Color.Lerp(FLHStyle.Blue, new Color32(64, 156, 250, 255), Focus) :
                action ? Color.Lerp(FLHStyle.Pill, FLHStyle.Blue, Focus) : FLHStyle.Card;
            Fill(mesh, rect, radius, face, face); Fade(mesh, rect, radius, face);
            Color edge = Color.Lerp(FLHStyle.Edge, FLHStyle.Cyan, Focus);
            Ring(mesh, rect, Expand(rect, -1.5f), radius, radius - 1.5f, edge, edge);
        }
        // Edge that fades over one step, so curves stay smooth on a computer screen as well.
        static void Fade(VertexHelper mesh, Rect r, float radius, Color solid)
        {
            const float reach = .8f; Color clear = solid; clear.a = 0;
            int start = mesh.currentVertCount; Rect outer = Expand(r, reach);
            for (int i = 0; i < Count; ++i)
            {
                mesh.AddVert(Point(outer, radius + reach, i), clear, Vector2.zero); mesh.AddVert(Point(r, radius, i), solid, Vector2.zero);
            }
            for (int i = 0; i < Count; ++i)
            {
                int a = start + i * 2, b = start + (i + 1) % Count * 2;
                mesh.AddTriangle(a, b, a + 1); mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
        public void SetFocus(float value)
        {
            if (Mathf.Approximately(value, Focus)) return;
            Focus = Mathf.Clamp01(value); SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect rect = rectTransform.rect;
            if (modern) { DrawModern(mesh, rect); return; }
            Rect shadow = rect; shadow.position += new Vector2(4,-9);
            Fill(mesh, shadow, Radius, new Color(0,.015f,.04f,.2f), new Color(0,.015f,.04f,.08f));
            Color cyan = new Color(.08f,.65f,1);
            for (int i = 3; i >= 0; --i)
            {
                float outside = 2+i*3;
                Color glow = cyan; glow.a = Mathf.Lerp(.006f,.16f,Focus)*(1-i*.22f);
                Ring(mesh, Expand(rect,outside+3), Expand(rect,outside), Radius+outside+3, Radius+outside, glow, glow);
            }
            Fill(mesh, rect, Radius, new Color(.025f,.065f,.13f,.94f), new Color(.11f,.2f,.32f,.9f));
            Color edge = Color.Lerp(new Color(.16f,.3f,.43f,.4f), new Color(.12f,.76f,1,1), Focus);
            Ring(mesh, rect, Expand(rect,-2), Radius, Radius-2, edge, edge);
            Ring(mesh, Expand(rect,-2.2f), Expand(rect,-3), Radius-2.2f, Radius-3,
                new Color(.45f,.75f,1,.025f), new Color(.65f,.86f,1,.25f));
        }
        static Rect Expand(Rect r, float by) => new Rect(r.x-by,r.y-by,r.width+by*2,r.height+by*2);
        static Vector2 Point(Rect r, float radius, int index)
        {
            int corner = index/(CornerSteps+1), step = index%(CornerSteps+1);
            float angle = (90-corner*90-step*90f/CornerSteps)*Mathf.Deg2Rad;
            Vector2 centre = new Vector2(corner < 2 ? r.xMax-radius : r.xMin+radius,
                corner == 0 || corner == 3 ? r.yMax-radius : r.yMin+radius);
            return centre + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
        }
        static Color Gradient(Rect rect, Vector2 p, Color bottom, Color top) => Color.Lerp(bottom,top,Mathf.InverseLerp(rect.yMin,rect.yMax,p.y));
        static void Fill(VertexHelper mesh, Rect r, float radius, Color bottom, Color top)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(r.center, Color.Lerp(bottom,top,.5f), Vector2.zero);
            for (int i=0; i<Count; ++i)
            {
                Vector2 p = Point(r,radius,i); mesh.AddVert(p,Gradient(r,p,bottom,top),Vector2.zero);
            }
            for (int i=0; i<Count; ++i) mesh.AddTriangle(start,start+1+i,start+1+(i+1)%Count);
        }
        static void Ring(VertexHelper mesh, Rect outer, Rect inner, float outerRadius, float innerRadius, Color bottom, Color top)
        {
            int start = mesh.currentVertCount;
            for (int i=0; i<Count; ++i)
            {
                Vector2 p = Point(outer,outerRadius,i), q = Point(inner,innerRadius,i);
                mesh.AddVert(p,Gradient(outer,p,bottom,top),Vector2.zero);
                mesh.AddVert(q,Gradient(outer,q,bottom,top),Vector2.zero);
            }
            for (int i=0; i<Count; ++i)
            {
                int a=start+i*2, b=start+((i+1)%Count)*2;
                mesh.AddTriangle(a,b,a+1); mesh.AddTriangle(a+1,b,b+1);
            }
        }
    }
}
