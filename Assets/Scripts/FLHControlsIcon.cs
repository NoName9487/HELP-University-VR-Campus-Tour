using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Resolution-independent gamepad glyph; no downloaded font or raster asset.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FLHControlsIcon : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2[] contour={new Vector2(.25f,.76f),new Vector2(.75f,.76f),new Vector2(.86f,.65f),new Vector2(.96f,.28f),new Vector2(.89f,.19f),new Vector2(.77f,.2f),new Vector2(.65f,.38f),new Vector2(.35f,.38f),new Vector2(.23f,.2f),new Vector2(.11f,.19f),new Vector2(.04f,.28f),new Vector2(.14f,.65f)};
            for(int i=0;i<contour.Length;i++)Line(mesh,contour[i],contour[(i+1)%contour.Length],.047f);
            Line(mesh,new Vector2(.22f,.54f),new Vector2(.42f,.54f),.055f);
            Line(mesh,new Vector2(.32f,.44f),new Vector2(.32f,.64f),.055f);
            Dot(mesh,new Vector2(.69f,.5f)); Dot(mesh,new Vector2(.8f,.61f));
        }
        Vector2 Point(Vector2 p) { Rect r=rectTransform.rect; return new Vector2(r.xMin+p.x*r.width,r.yMin+p.y*r.height); }
        void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width)
        {
            Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f; int start=mesh.currentVertCount;
            foreach(var p in new[]{a-normal,a+normal,b+normal,b-normal})mesh.AddVert(Point(p),color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start,start+2,start+3);
        }
        void Dot(VertexHelper mesh,Vector2 centre)
        {
            int start=mesh.currentVertCount; mesh.AddVert(Point(centre),color,Vector2.zero);
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;mesh.AddVert(Point(centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.04f),color,Vector2.zero);}
            for(int i=0;i<12;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%12);
        }
    }
}
