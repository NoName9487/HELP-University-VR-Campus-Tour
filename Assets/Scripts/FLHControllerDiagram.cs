using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    // Top-view Touch Plus layout matched to the user's two-hand photograph.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FLHControllerDiagram : MaskableGraphic
    {
        public bool rightHand;
        public Vector2 StickCentre => rightHand ? new Vector2(116,55) : new Vector2(64,55);
        public Vector2 UpperButtonCentre => rightHand ? new Vector2(75,59) : new Vector2(105,59);
        public Vector2 LowerButtonCentre => new Vector2(90,85);
        public Vector2 SystemButtonCentre => rightHand ? new Vector2(120,94) : new Vector2(60,94);
        static readonly Color Body=new Color(.88f,.92f,.97f);
        static readonly Color Face=new Color(.15f,.17f,.2f);
        static readonly Color ButtonFace=new Color(.09f,.11f,.14f);
        static readonly Color Accent=new Color(.2f,.72f,1);
        static readonly Color Symbol=new Color(.77f,.82f,.88f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Grip(mesh);
            Oval(mesh,new Vector2(92,76),134,134,new Color(0,.015f,.035f,.3f));
            Oval(mesh,new Vector2(90,73),132,132,new Color(.38f,.42f,.48f));
            Oval(mesh,new Vector2(90,72),128,128,Face);
            Oval(mesh,StickCentre+new Vector2(0,2),34,34,new Color(.035f,.045f,.06f));
            Ring(mesh,StickCentre,16.5f,14.5f,Accent);
            Oval(mesh,StickCentre,25,25,ButtonFace);
            Oval(mesh,StickCentre-new Vector2(0,1),19,19,new Color(.23f,.27f,.32f));
            FaceButton(mesh,UpperButtonCentre,rightHand);
            FaceButton(mesh,LowerButtonCentre,true);
            Oval(mesh,SystemButtonCentre,17,17,new Color(.32f,.36f,.41f));
            Oval(mesh,SystemButtonCentre,14,14,ButtonFace);
            if(rightHand)
            {
                // Infinity-shaped Meta mark in the lower-right system button.
                Vector2 before=Vector2.zero;
                for(int i=0;i<=48;i++)
                {
                    float t=i*Mathf.PI*2/48;
                    Vector2 point=SystemButtonCentre+new Vector2(Mathf.Sin(t)*5,Mathf.Sin(2*t)*2.5f);
                    if(i>0)Line(mesh,before,point,1.1f,Symbol);before=point;
                }
                Line(mesh,new Vector2(120,104),new Vector2(142,116),1,Symbol);
                TriggerInset(mesh);
            }
            else
            {
                for(int i=-1;i<=1;i++)Line(mesh,SystemButtonCentre+new Vector2(-4,i*2.5f),SystemButtonCentre+new Vector2(4,i*2.5f),1.1f,Symbol);
                Line(mesh,new Vector2(60,104),new Vector2(38,116),1,Symbol);
            }
        }
        void FaceButton(VertexHelper mesh,Vector2 centre,bool highlighted)
        {
            Oval(mesh,centre+new Vector2(0,1),23,23,new Color(.045f,.055f,.07f));
            Ring(mesh,centre,11,9.2f,highlighted?Accent:new Color(.43f,.48f,.55f));
            Oval(mesh,centre,18,18,ButtonFace);
        }
        void Grip(VertexHelper mesh)
        {
            var points=new List<Vector2>();
            if(rightHand)
            {
                Curve(points,new Vector2(74,114),new Vector2(69,143),new Vector2(77,189),new Vector2(91,211));
                Curve(points,new Vector2(91,211),new Vector2(97,221),new Vector2(110,220),new Vector2(117,208));
                Curve(points,new Vector2(117,208),new Vector2(127,187),new Vector2(130,148),new Vector2(129,110));
            }
            else
            {
                Curve(points,new Vector2(51,110),new Vector2(51,148),new Vector2(54,187),new Vector2(63,208));
                Curve(points,new Vector2(63,208),new Vector2(70,220),new Vector2(83,221),new Vector2(89,211));
                Curve(points,new Vector2(89,211),new Vector2(103,189),new Vector2(111,143),new Vector2(106,114));
            }
            Polygon(mesh,points,Body);
            Vector2[] seam=rightHand ? new[]{new Vector2(115,137),new Vector2(115,169),new Vector2(108,204)} :
                new[]{new Vector2(65,137),new Vector2(65,169),new Vector2(72,204)};
            for(int i=1;i<seam.Length;i++)Line(mesh,seam[i-1],seam[i],1,new Color(.59f,.66f,.75f));
        }
        void TriggerInset(VertexHelper mesh)
        {
            // Explicit side-view inset: index trigger is beneath the face, not a face button or grip button.
            Oval(mesh,new Vector2(156,166),28,17,new Color(.5f,.57f,.66f),-18);
            Oval(mesh,new Vector2(158,181),15,29,Body,-16);
            Oval(mesh,new Vector2(144,172),8,15,Accent,20);
            Line(mesh,new Vector2(141,172),new Vector2(134,185),1.3f,Accent);
        }
        static void Curve(List<Vector2> points,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
        {
            for(int i=0;i<=16;i++)
            { float t=i/16f,u=1-t;points.Add(u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d); }
        }
        Vector2 Point(Vector2 p)
        {
            Rect r=rectTransform.rect;
            return new Vector2(r.xMin+p.x*r.width/180,r.yMax-p.y*r.height/226);
        }
        static Color Shade(Color tint,float y)
        {
            Color result=Color.Lerp(tint*.83f,tint,Mathf.InverseLerp(220,12,y));result.a=tint.a;return result;
        }
        void Polygon(VertexHelper mesh,List<Vector2> points,Color tint)
        {
            Vector2 centre=Vector2.zero;foreach(var p in points)centre+=p;centre/=points.Count;
            int start=mesh.currentVertCount;mesh.AddVert(Point(centre),Shade(tint,centre.y),Vector2.zero);
            foreach(var p in points)mesh.AddVert(Point(p),Shade(tint,p.y),Vector2.zero);
            for(int i=0;i<points.Count;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%points.Count);
        }
        void Oval(VertexHelper mesh,Vector2 centre,float width,float height,Color tint,float degrees=0)
        {
            var points=new List<Vector2>();float angle=degrees*Mathf.Deg2Rad,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            for(int i=0;i<48;i++)
            {
                float t=i*Mathf.PI*2/48,dx=Mathf.Cos(t)*width*.5f,dy=Mathf.Sin(t)*height*.5f;
                points.Add(centre+new Vector2(dx*c-dy*s,dx*s+dy*c));
            }
            Polygon(mesh,points,tint);
        }
        void Ring(VertexHelper mesh,Vector2 centre,float outer,float inner,Color tint)
        {
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;
                Vector2 p=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),q=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Quad(mesh,centre+p*outer,centre+q*outer,centre+q*inner,centre+p*inner,tint);
            }
        }
        void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
            Quad(mesh,a-n,a+n,b+n,b-n,tint);
        }
        void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
        {
            int start=mesh.currentVertCount;
            foreach(var p in new[]{a,b,c,d})mesh.AddVert(Point(p),tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
