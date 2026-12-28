using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FLH27
{
    // The curved wall of the block, floor and place pages. The middle card faces the visitor; the others stand
    // to its sides, closer and turned in. In the headset it is part of a real circle around the visitor.
    public sealed class FLHBlockSlider : MonoBehaviour
    {
        const float MiddleX = 640, MiddleY = 379, Speed = 11;
        const float HeadsetRadius = 2.1f / .00235f, HeadsetStep = 23.7f, HeadsetSize = .78f; // The menu is 2.7 m away; its scale is .00235.
        const float ScreenViewer = 1400; // On a computer the wall is drawn as seen from this far away, whatever the window.
        struct Spot { public float x, z, tilt, size; public Spot(float x, float z, float tilt, float size) { this.x = x; this.z = z; this.tilt = tilt; this.size = size; } }
        static readonly Spot Front = new Spot(0, 0, 0, 1);
        static readonly Spot[] Three = { Front, new Spot(392, -90, 30, .8f), new Spot(700, -260, 50, .7f) };
        static readonly Spot[] FiveWide = { Front, new Spot(332, -60, 28, .7f), new Spot(572, -170, 46, .64f), new Spot(780, -330, 60, .6f) };
        static readonly Spot[] FiveNarrow = { Front, new Spot(306, -50, 28, .6f), new Spot(504, -140, 50, .52f), new Spot(640, -260, 62, .45f) };

        sealed class Slide { public RectTransform holder; public CanvasGroup all, details; public Graphic cover, dim, plate; }
        readonly List<Slide> slides = new List<Slide>();
        Action<int> changed;
        Func<bool> active, headset;
        Action sound;
        Canvas canvas;
        int target;
        float position, drawnDepth, drawnWidth;

        public int Middle => (int)Mathf.Repeat(target, slides.Count);
        public bool Moving => !Mathf.Approximately(position, target);

        public void Add(RectTransform holder, CanvasGroup all, CanvasGroup details, Graphic cover, Graphic dim, Graphic plate) =>
            slides.Add(new Slide { holder = holder, all = all, details = details, cover = cover, dim = dim, plate = plate });
        public void Begin(int start, Action<int> onChanged, Func<bool> isActive, Func<bool> inHeadset, Action keySound)
        {
            changed = onChanged; active = isActive; headset = inHeadset; sound = keySound; canvas = GetComponentInParent<Canvas>().rootCanvas;
            position = target = start; Place(); changed(Middle);
        }
        // Two cards cannot go round: the same card would have to be on both sides. They simply stop at the ends.
        bool GoesRound => slides.Count > 2;
        // Cards visible on each side of the middle one.
        int Reach => slides.Count >= 5 ? 2 : 1;
        public bool CanMove(int step) => GoesRound || target + step >= 0 && target + step < slides.Count;
        public void Move(int step) { if (step == 0 || !CanMove(step)) return; target += step; changed(Middle); }
        // Returns false when the card is already in the middle.
        public bool BringToMiddle(int index)
        {
            if (index == Middle) return false;
            Move(Mathf.RoundToInt(Offset(index, target))); return true;
        }
        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && active != null && active())
            {
                int step = (keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                if (step != 0 && CanMove(step)) { sound(); Move(step); }
            }
            if (!Moving) return;
            position = Mathf.Lerp(position, target, 1 - Mathf.Exp(-Speed * Mathf.Min(Time.unscaledDeltaTime, .05f)));
            if (Mathf.Abs(position - target) < .002f) position = target;
            Place();
        }
        // Follows the window when its shape changes, and the switch between computer and headset.
        void LateUpdate()
        {
            if (canvas != null && (!Mathf.Approximately(drawnDepth, Depth()) || !Mathf.Approximately(drawnWidth, Width()))) Place();
        }
        float Width() => headset() ? 0 : ((RectTransform)canvas.transform).rect.width;
        // 1 is true depth. On a computer the camera is much closer to the menu, so depth is reduced to match ScreenViewer.
        float Depth()
        {
            if (headset() || canvas.renderMode != RenderMode.ScreenSpaceCamera || canvas.transform.lossyScale.z <= 0) return 1;
            return canvas.planeDistance / canvas.transform.lossyScale.z / ScreenViewer;
        }
        // Shortest way round from the given position to a card.
        float Offset(int index, float from) => !GoesRound ? index - from : Mathf.Repeat(index - from + slides.Count * .5f, slides.Count) - slides.Count * .5f;
        static void Fade(Graphic graphic, float alpha) { var color = graphic.color; color.a = alpha; graphic.color = color; }
        static Spot Between(Spot a, Spot b, float t) =>
            new Spot(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.z, b.z, t), Mathf.Lerp(a.tilt, b.tilt, t), Mathf.Lerp(a.size, b.size, t));
        static Spot Along(Spot[] spots, float away)
        {
            int from = Mathf.Clamp((int)away, 0, spots.Length - 2); return Between(spots[from], spots[from + 1], away - from);
        }
        Spot Find(float away)
        {
            if (headset())
            {
                float turn = away * HeadsetStep, angle = turn * Mathf.Deg2Rad;
                return new Spot(HeadsetRadius * Mathf.Sin(angle), -HeadsetRadius * (1 - Mathf.Cos(angle)), turn, Mathf.Lerp(1, HeadsetSize, away));
            }
            if (Reach < 2) return Along(Three, away);
            return Between(Along(FiveNarrow, away), Along(FiveWide, away), Mathf.InverseLerp(1280, 1560, drawnWidth));
        }
        void Place()
        {
            drawnDepth = Depth(); drawnWidth = Width();
            transform.localScale = new Vector3(1, 1, drawnDepth);
            for (int i = 0; i < slides.Count; ++i)
            {
                var slide = slides[i]; float offset = Offset(i, position), away = Mathf.Abs(offset), side = Mathf.Clamp01(away);
                bool shown = away < Reach + .4f;
                if (slide.holder.gameObject.activeSelf != shown) slide.holder.gameObject.SetActive(shown);
                if (!shown) continue;
                var spot = Find(away); float hand = offset < 0 ? -1 : 1;
                slide.holder.anchoredPosition3D = new Vector3(MiddleX + spot.x * hand, -MiddleY, spot.z);
                slide.holder.localRotation = Quaternion.Euler(0, spot.tilt * hand, 0);
                slide.holder.localScale = new Vector3(spot.size, spot.size, 1);
                slide.all.alpha = 1 - Mathf.Clamp01((away - Reach) / .4f);
                // The outer cards reach past the menu in the headset, so they bring their own dark background.
                Fade(slide.plate, headset() ? .94f * Mathf.Clamp01(away - 1) : 0);
                slide.details.alpha = 1 - Mathf.Clamp01(side * 2);
                Fade(slide.cover, Mathf.Clamp01(side * 2 - .6f)); Fade(slide.dim, .3f * side + .15f * Mathf.Clamp01(away - 1));
            }
        }
    }
}
