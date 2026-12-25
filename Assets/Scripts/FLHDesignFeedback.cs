using System;
using UnityEngine;
using UnityEngine.InputSystem.XR;

namespace FLH27
{
    // Soft interface sounds, made in code, plus a small right-controller vibration.
    // Uses its own audio source so the recorded tour sound is never touched.
    public sealed class FLHDesignFeedback : MonoBehaviour
    {
        const int Rate = 44100;
        FLHViewer viewer;
        AudioSource source;
        AudioClip hover, select;
        float quietUntil;

        public static FLHDesignFeedback Create(FLHViewer owner)
        {
            var host = new GameObject("Interface sounds and vibration");
            host.transform.SetParent(owner.transform, false);
            var made = host.AddComponent<FLHDesignFeedback>();
            made.viewer = owner;
            made.source = host.AddComponent<AudioSource>();
            made.source.playOnAwake = false; made.source.spatialBlend = 0;
            made.hover = Tone("Soft hover", .045f, 90, 1150);
            made.select = Tone("Soft select", .16f, 28, 660, 990);
            return made;
        }
        public void Hover()
        {
            // A new page can appear under a still pointer; do not tick straight after a selection.
            if (Time.unscaledTime < quietUntil) return;
            Play(hover, .22f, .18f, .02f);
        }
        public void Select()
        {
            quietUntil = Time.unscaledTime + .3f;
            Play(select, .35f, .45f, .05f);
        }
        void Play(AudioClip clip, float volume, float strength, float seconds)
        {
            if (!viewer.Muted) source.PlayOneShot(clip, volume);
            if (viewer.IsVR && XRController.rightHand is XRControllerWithRumble controller) controller.SendImpulse(strength, seconds);
        }
        static AudioClip Tone(string name, float seconds, float decay, params float[] notes)
        {
            int count = Mathf.CeilToInt(Rate * seconds);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, value = 0;
                foreach (float note in notes) value += Mathf.Sin(2 * Mathf.PI * note * t);
                float attack = Mathf.Clamp01(t / .003f), release = Mathf.Clamp01((seconds - t) / .01f);
                samples[i] = value / notes.Length * attack * release * Mathf.Exp(-decay * t);
            }
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        void OnDestroy()
        {
            if (hover != null) Destroy(hover);
            if (select != null) Destroy(select);
        }
    }
}
