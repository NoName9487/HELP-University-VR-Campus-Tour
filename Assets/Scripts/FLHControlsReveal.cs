using System;
using System.Collections;
using UnityEngine;

namespace FLH27
{
    // Opacity only: no zoom, sliding world panels or artificial headset motion.
    public sealed class FLHControlsReveal : MonoBehaviour
    {
        CanvasGroup group;
        Coroutine fadeRoutine;
        bool closing;
        public void Show()
        {
            group=gameObject.AddComponent<CanvasGroup>(); group.alpha=0;
            fadeRoutine=StartCoroutine(Fade(1,.18f,null));
        }
        public void Hide(Action completed)
        {
            if(closing)return; closing=true;
            if(fadeRoutine!=null)StopCoroutine(fadeRoutine);
            group.interactable=false;
            fadeRoutine=StartCoroutine(Fade(0,.12f,completed));
        }
        IEnumerator Fade(float end,float duration,Action completed)
        {
            float start=group.alpha;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            { float t=Mathf.SmoothStep(0,1,elapsed/duration); group.alpha=Mathf.Lerp(start,end,t); yield return null; }
            group.alpha=end; fadeRoutine=null; completed?.Invoke();
        }
        void OnDisable()
        {
            // B can hide the menu during a fade. Reopening must never leave help invisible or locked.
            StopAllCoroutines(); fadeRoutine=null; closing=false;
            if(group!=null) { group.alpha=1; group.interactable=true; }
        }
    }
}
