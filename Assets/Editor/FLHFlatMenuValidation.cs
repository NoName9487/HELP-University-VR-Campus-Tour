using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FLH27.Editor
{
    [InitializeOnLoad]
    public static class FLHFlatMenuValidation
    {
        const string Armed="FLH27.FlatMenuTest";
        static FLHFlatMenuValidation(){ EditorApplication.playModeStateChanged+=OnPlay; }
        [MenuItem("FLH 2.7/Test restored flat menu in Play Mode")]
        public static void Test()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/FLH27.unity")throw new Exception("Open the existing FLH27 scene.");
            SessionState.SetBool(Armed,true); EditorApplication.isPlaying=true;
        }
        static void OnPlay(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Armed,false))return;
            SessionState.SetBool(Armed,false);
            var viewer=UnityEngine.Object.FindFirstObjectByType<FLHViewer>();
            viewer.gameObject.AddComponent<FLHFlatMenuTestRunner>().viewer=viewer;
        }
    }
    public sealed class FLHFlatMenuTestRunner : MonoBehaviour
    {
        public FLHViewer viewer;
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        static readonly FieldInfo VR=typeof(FLHViewer).GetField("<IsVR>k__BackingField",Hidden);
        bool savedVR,savedEnabled,restored;
        CampusCardFocus[] Cards=>viewer.Menu.Canvas.GetComponentsInChildren<CampusCardFocus>();
        CampusCardFocus Card(string name)=>Cards.Single(c=>c.Key==name);
        void Select(string name)=>Card(name).GetComponent<FLHRayTarget>().Select(Vector3.zero);
        static void Check(bool passed,string message){if(!passed)throw new Exception("Flat menu: "+message);}
        IEnumerator Start()
        {
            savedVR=viewer.IsVR; savedEnabled=viewer.enabled;
            var stack=new Stack<IEnumerator>(); stack.Push(Run());
            try
            {
                while(stack.Count>0)
                {
                    object next;
                    try{ if(!stack.Peek().MoveNext()){stack.Pop();continue;} next=stack.Peek().Current; }
                    catch(Exception ex){Debug.LogError("FLH_FLAT_MENU_TEST_FAILED: "+ex);yield break;}
                    if(next is IEnumerator nested)stack.Push(nested);else yield return next;
                }
            }
            finally{Restore();}
        }
        IEnumerator Ready()
        {
            float end=Time.realtimeSinceStartup+40;
            while((!viewer.Ready||viewer.Seeking)&&Time.realtimeSinceStartup<end)yield return null;
            Check(viewer.Ready&&!viewer.Seeking,"Existing tour ready");
        }
        void Layout(int count,float x,float y,float step,float width,float height,bool vr)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            Check(Cards.Length==count,"Original card count");
            for(int i=0;i<Cards.Length;i++)
            {
                var card=Cards[i];var rt=card.GetComponent<RectTransform>();
                Check(card.GetComponent<FLHGlassCard>()==null,"No custom glass/perspective card");
                int column=count>4&&width==276?i%4:i;
                int row=count>4&&width==276?i/4:0;
                Check(Vector2.Distance(card.Pose.anchoredPosition,new Vector2(x+column*step-3,-y-row*180+3))<.01f,"Original card alignment: "+card.Key);
                Check(Vector2.Distance(rt.sizeDelta,new Vector2(width,height))<.01f,"Original card proportions");
                for(Transform t=rt;t!=viewer.Menu.Canvas.transform;t=t.parent)
                {
                    Check(Quaternion.Angle(t.localRotation,Quaternion.identity)<.01f,"No tilt: "+t.name);
                    Check(Vector3.Distance(t.localScale,Vector3.one)<.001f && Mathf.Abs(t.localPosition.z)<.001f,"No scaling/depth effect: "+t.name);
                }
                var box=card.GetComponent<BoxCollider>();Check(box.enabled==vr,"Correct hitbox mode");
                Vector3 centre=box.transform.TransformPoint(box.center);
                if(vr)
                {
                    Vector3 hand=viewer.viewCamera.transform.TransformPoint(new Vector3(.15f,-.15f,.35f));
                    Check(Physics.Raycast(new Ray(hand,centre-hand),out var hit,5)&&hit.collider==box,"VR ray hits flat card: "+card.Key);
                }
                else
                {
                    var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,centre)};
                    var hits=new List<RaycastResult>();viewer.Menu.Canvas.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
                    Check(hits.Count>0&&hits[0].gameObject==card.gameObject,"Mouse hits flat card: "+card.Key);
                }
                foreach(var text in card.GetComponentsInChildren<Text>())Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Text fits: "+text.text);
            }
        }
        IEnumerator Run()
        {
            yield return Ready();viewer.enabled=false;
            var menu=viewer.Menu;VR.SetValue(viewer,false);menu.ConfigureMode();menu.OpenMap();yield return null;
            Check(menu.Canvas.renderMode==RenderMode.ScreenSpaceOverlay,"Original desktop overlay restored");
            var scaler=menu.Canvas.GetComponent<CanvasScaler>();Check(scaler.referenceResolution==new Vector2(1280,720)&&Mathf.Abs(scaler.matchWidthOrHeight-.5f)<.001f,"Original canvas sizing");
            var shade=menu.Canvas.GetComponentsInChildren<Image>().Single(i=>i.name=="Readable background");Check(Mathf.Abs(shade.color.a-.65f)<.001f,"Original background opacity");
            Check(menu.Canvas.GetComponentsInChildren<RawImage>().Any(i=>i.name=="HELP University logo"),"Uploaded logo retained");
            Layout(5,60,223,236,216,340,false);Capture("Blocks");
            var position=Card("Block F").Pose.localPosition;Card("Block F").SetHover(true);yield return new WaitForSecondsRealtime(.2f);
            Check(Card("Block F").Pose.localPosition==position&&Card("Block F").Surface.color.a>.95f,"Border hover without lifting");
            Select("Block F");yield return null;Layout(4,85,232,283,260,340,false);Capture("Floors");
            Select("Floor 1");yield return null;Layout(4,85,232,283,260,340,false);Capture("Rooms");
            menu.OpenControls();yield return new WaitForSecondsRealtime(.25f);menu.Back();yield return null;
            Check(menu.ScreenName=="Locations","Controls preserves location page");
            menu.Back();yield return null;Check(menu.HighlightedCard=="Floor 1","Floor memory preserved");
            menu.OpenFacilities();yield return null;Layout(8,64,219,290,276,166,false);
            Capture("Facilities");
            Select(Cards[0].Key);yield return null;Check(menu.ScreenName=="Facility","Facility details unchanged");menu.Back();yield return null;
            typeof(CampusMenu).GetField("firstRunControlsConsidered",Hidden).SetValue(menu,true);
            VR.SetValue(viewer,true);menu.ConfigureMode();menu.OpenMap();yield return null;Layout(5,60,223,236,216,340,true);
            var head=viewer.viewCamera.transform;var root=menu.Canvas.transform;Vector3 savedPosition=head.localPosition;Quaternion savedRotation=head.localRotation;
            try
            {
                head.localPosition+=new Vector3(.2f,.1f,.05f);head.localRotation=Quaternion.Euler(15,25,4);yield return null;
                Check(root.parent==head&&Vector3.Distance(root.localPosition,new Vector3(0, -.15f, 2.7f))<.001f&&Quaternion.Angle(root.localRotation,Quaternion.identity)<.01f,"Lower VR menu remains fixed relative to headset");
                Check(Vector3.Distance(root.localScale,Vector3.one * .00235f)<.00001f,"Reduced VR menu scale");
            }
            finally{head.localPosition=savedPosition;head.localRotation=savedRotation;}
            Select("Block F");yield return null;Layout(4,85,232,283,260,340,true);
            Select("Floor 1");yield return null;Layout(4,85,232,283,260,340,true);
            Select("FSR 1.2");yield return Ready();Check(viewer.CurrentLocationId=="f1-fsr12"&&!menu.IsOpen&&!viewer.Playing,"Existing classroom transition");
            menu.Toggle();Check(menu.IsOpen&&menu.ScreenName=="Locations"&&menu.HighlightedCard=="FSR 1.2","B/M page and selection memory");
            viewer.ForwardStick(1);yield return new WaitForSecondsRealtime(.15f);Check(!viewer.Playing,"Menu still blocks movement");
            VR.SetValue(viewer,false);menu.ConfigureMode();menu.OpenMap();menu.ChooseBlock("F");yield return null;
            Debug.Log("FLH_FLAT_MENU_TEST_OK: original saved flat sizing/positions/card styling, overlay, opacity, headset-follow, mouse and VR rays, hover without depth, logo/Controls retention, page memory, facilities and classroom playback/navigation regression passed. No APK built; physical Quest untested.");
        }
        void Capture(string label)
        {
            // Overlay cannot be captured by Camera.Render. Temporarily project the unchanged flat canvas for preview only.
            var camera=viewer.viewCamera;var canvas=viewer.Menu.Canvas;var scaler=canvas.GetComponent<CanvasScaler>();
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;bool oldScaler=scaler.enabled;
            var target=new RenderTexture(1280,720,24);target.Create();Texture2D image=null;
            try
            {
                camera.targetTexture=target;scaler.enabled=false;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=2.7f;canvas.scaleFactor=1;
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes("C:/Users/ASUS/Documents/Codex/2026-10-10/referenced-chatgpt-conversation-this-is-an/outputs/FLH27-Flat-"+label+".png",image.EncodeToPNG());
            }
            finally{camera.targetTexture=oldTarget;RenderTexture.active=oldActive;scaler.enabled=oldScaler;viewer.Menu.ConfigureMode();Canvas.ForceUpdateCanvases();if(image!=null)Destroy(image);target.Release();Destroy(target);}
        }
        void Restore(){if(restored||viewer==null)return;restored=true;VR.SetValue(viewer,savedVR);viewer.Menu?.ConfigureMode();viewer.PauseForMenu();viewer.enabled=savedEnabled;}
        void OnDestroy()=>Restore();
    }
}
