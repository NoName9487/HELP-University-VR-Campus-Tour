using UnityEngine;
using UnityEngine.UI;

namespace FLH27
{
    public sealed partial class CampusMenu
    {
        public const string ControlsSeenPreference = "FLH27.ControllerGuideSeen.v1";
        Page controlsReturnPage;
        int controlsReturnPagination;
        bool menuReady, firstRunControlsConsidered;
        FLHControlsReveal controlsReveal;
        Button controlsTopButton, controlsTopBack;

        void CreateControlsButton()
        {
            var button = controlsTopButton = ControlsButton("Controls", shell, 1055, 40, 180, 58, OpenControls, 21);
            controlsTopBack = ControlsButton("‹  Back", shell, 1055, 40, 180, 58, () => CloseControlsAnimated(false), 21);
            controlsTopBack.gameObject.SetActive(false);
            var icon = R("Controller icon", button.transform, 18, 14, 30, 30).gameObject.AddComponent<FLHControlsIcon>();
            icon.color = new Color(.56f,.82f,1); icon.raycastTarget = false;
            var label = button.GetComponentInChildren<Text>().rectTransform;
            label.anchoredPosition = new Vector2(60,0); label.sizeDelta = new Vector2(105,58);
        }

        RectTransform ControlsSurface(string name, Transform parent, float x, float y, float w, float h)
        {
            var rt = R(name,parent,x,y,w,h);
            var surface = rt.gameObject.AddComponent<FLHGlassCard>(); surface.raycastTarget = false;
            if (pro) surface.SetModern(true, 22);
            return rt;
        }

        Button ControlsButton(string label, Transform parent, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction action, int size)
        {
            var rt = ControlsSurface(label,parent,x,y,w,h);
            var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = rt.GetComponent<FLHGlassCard>();
            button.transition = Selectable.Transition.None; button.onClick.AddListener(action);
            if (pro) rt.GetComponent<FLHGlassCard>().SetModern(true, h * .5f, true);
            T(label,rt,12,0,w-24,h,size,ink,true,TextAnchor.MiddleCenter);
            Bind(rt,button);
            rt.gameObject.AddComponent<FLHControlsHover>().Initialize(viewer,button);
            return button;
        }

        void CloseControlsAnimated(bool acknowledge)
        {
            if (controlsReveal != null) controlsReveal.Hide(() => { if (screen == Page.Controls) CloseControls(acknowledge); });
            else CloseControls(acknowledge);
        }

        public static bool ShouldShowControllerGuide(bool vr, bool acknowledged) => vr && !acknowledged;

        void MaybeShowFirstRunControls()
        {
            if (!viewer.IsVR || firstRunControlsConsidered) return;
            firstRunControlsConsidered = true;
            if (ShouldShowControllerGuide(true, PlayerPrefs.GetInt(ControlsSeenPreference, 0) == 1)) OpenControls();
        }

        public void OpenControls()
        {
            if (screen != Page.Controls)
            {
                controlsReturnPage = screen;
                controlsReturnPagination = page;
            }
            Open(); screen = Page.Controls; Draw();
        }

        public void CloseControls(bool acknowledge = true)
        {
            if (screen != Page.Controls) return;
            if (acknowledge)
            {
                PlayerPrefs.SetInt(ControlsSeenPreference, 1);
                PlayerPrefs.Save();
            }
            screen = controlsReturnPage; page = controlsReturnPagination; Draw();
        }

        void DrawControls()
        {
            Header("How to explore", "Meta Quest 3  ·  A quick guide to your controllers", "");
            var body = R("Controls instructions",content,0,0,1280,720);
            controlsReveal = body.gameObject.AddComponent<FLHControlsReveal>();
            var left = ControlsSurface("Left controller guide", body, 56, 220, 566, 290);
            var right = ControlsSurface("Right controller guide", body, 658, 220, 566, 290);
            T("LEFT HAND", left, 24, 15, 495, 32, 22, ink, true);
            T("RIGHT HAND", right, 24, 15, 495, 32, 22, ink, true);
            Box("Left header divider", left, 24, 54, 518, 2, new Color(.4f,.7f,1,.23f), false);
            Box("Right header divider", right, 24, 54, 518, 2, new Color(.4f,.7f,1,.23f), false);
            DrawController(left, false);
            DrawController(right, true);

            T("Move", left, 218, 68, 320, 32, 24, blue, true);
            T("Hold UP to go forward.\nHold DOWN to go back.\nRelease it to pause.", left, 218, 108, 320, 88, 21, ink);
            ControlKey("X", left, 218, 221);
            T("Recenter your view", left, 264, 217, 280, 37, 22, ink, true);

            T("Turn left / right · 30°", right, 218, 68, 325, 32, 23, blue, true);
            T("Move the right stick sideways.\nRelease it between turns.", right, 218, 108, 325, 68, 20, ink);
            ControlKey("A", right, 218, 185);
            T("Play / pause", right, 264, 181, 275, 37, 22, ink, true);
            ControlKey("B", right, 218, 234);
            T("Show / hide menu", right, 264, 230, 275, 37, 22, ink, true);

            var select = ControlsSurface("Point and select guide", body, 56, 522, 1168, 64);
            T("RIGHT TRIGGER", select, 24, 0, 215, 64, 22, blue, true, TextAnchor.MiddleLeft);
            T("Point at a button, then squeeze the trigger to select.", select, 255, 0, 885, 64, 22, ink, false, TextAnchor.MiddleLeft);
            var done = ControlsButton("Got it  ·  Back to tour menu", body, 430, 638, 420, 56, () => CloseControlsAnimated(true), 20);
            if (pro) done.GetComponent<FLHGlassCard>().SetModern(true, 28, true, true);
            controlsReveal.Show();
        }

        void ControlKey(string key, Transform parent, float x, float y)
        {
            var badge = Box(key+" key",parent,x,y,32,33,new Color(.12f,.28f,.43f,.95f));
            T(key,badge,0,0,32,33,21,new Color(.62f,.86f,1),true,TextAnchor.MiddleCenter);
        }

        void DrawController(Transform parent, bool right)
        {
            var drawing = R(right ? "Right Touch Plus diagram" : "Left Touch Plus diagram", parent, 18, 58, 180, 226);
            var graphic = drawing.gameObject.AddComponent<FLHControllerDiagram>();
            graphic.rightHand = right; graphic.raycastTarget = false; graphic.SetVerticesDirty();
            // Labels use the same reference-matched centres as the mesh, not a mirrored text layout.
            Vector2 upper=graphic.UpperButtonCentre,lower=graphic.LowerButtonCentre;
            T(right ? "B" : "Y", drawing, upper.x-10, upper.y-10, 20, 20, 13, ink, true, TextAnchor.MiddleCenter);
            T(right ? "A" : "X", drawing, lower.x-10, lower.y-10, 20, 20, 13, ink, true, TextAnchor.MiddleCenter);
            T(right ? "Meta" : "Menu", drawing, right ? 139 : 0, 111, 41, 18, 13, muted, false, TextAnchor.MiddleCenter);
            if(right)
            {
                T("Side view",drawing,127,140,53,18,11,muted,false,TextAnchor.MiddleCenter);
                T("Trigger",drawing,126,195,54,18,13,blue,true,TextAnchor.MiddleCenter);
            }
        }
    }
}
