using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FLH27
{
    // Places and moves the cards of the block, floor and place pages. The middle card is full size; its neighbours are smaller.
    public sealed class FLHBlockSlider : MonoBehaviour
    {
        const float Spacing = 370, MiddleX = 640, MiddleY = 379, SideSize = .66f, Speed = 11;
        sealed class Slide { public RectTransform holder; public CanvasGroup all, details; public Graphic cover, dim; }
        readonly List<Slide> slides = new List<Slide>();
        Action<int> changed;
        Func<bool> active;
        Action sound;
        int target;
        float position;

        public int Middle => (int)Mathf.Repeat(target, slides.Count);
        public bool Moving => !Mathf.Approximately(position, target);

        public void Add(RectTransform holder, CanvasGroup all, CanvasGroup details, Graphic cover, Graphic dim) =>
            slides.Add(new Slide { holder = holder, all = all, details = details, cover = cover, dim = dim });
        public void Begin(int start, Action<int> onChanged, Func<bool> isActive, Action keySound)
        {
            changed = onChanged; active = isActive; sound = keySound; position = target = start; Place(); changed(Middle);
        }
        // Two cards cannot go round: the same card would have to be on both sides. They simply stop at the ends.
        bool GoesRound => slides.Count > 2;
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
        // Shortest way round from the given position to a card.
        float Offset(int index, float from) => !GoesRound ? index - from : Mathf.Repeat(index - from + slides.Count * .5f, slides.Count) - slides.Count * .5f;
        static void Fade(Graphic graphic, float alpha) { var color = graphic.color; color.a = alpha; graphic.color = color; }
        void Place()
        {
            for (int i = 0; i < slides.Count; ++i)
            {
                var slide = slides[i]; float offset = Offset(i, position), away = Mathf.Abs(offset), side = Mathf.Clamp01(away);
                bool shown = away < 1.4f;
                if (slide.holder.gameObject.activeSelf != shown) slide.holder.gameObject.SetActive(shown);
                if (!shown) continue;
                float size = Mathf.Lerp(1, SideSize, side);
                slide.holder.anchoredPosition = new Vector2(MiddleX + offset * Spacing, -MiddleY);
                slide.holder.localScale = new Vector3(size, size, 1);
                slide.all.alpha = 1 - Mathf.Clamp01((away - 1) / .4f);
                slide.details.alpha = 1 - Mathf.Clamp01(side * 2);
                Fade(slide.cover, Mathf.Clamp01(side * 2 - .6f)); Fade(slide.dim, .45f * side);
            }
        }
    }
}