using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace FLH27
{
    // A pre-reversed clip is played at positive speed. Only a direction change needs a seek.
    public sealed class FLHSmoothReverse : MonoBehaviour
    {
        public FLHViewer viewer;
        public VideoPlayer Player { get; private set; }
        public bool Prepared { get; private set; }
        public bool Active { get; private set; }
        public bool Switching { get; private set; }
        public bool Failed { get; private set; }
        public bool Playing => Active && Player != null && Player.isPlaying;
        public int SeekOperations { get; private set; }
        public long DecodedFrames { get; private set; }
        public RenderTexture TargetTexture => texture;
        public double Endpoint => Prepared && Player.frameRate > 0 ? (Player.frameCount - 1) / Player.frameRate : 0;
        public double TimelineTime => Switching ? requestedTimeline : Math.Max(0, Endpoint - Player.time);
        RenderTexture texture;
        GameObject decoder;
        bool desiredPlaying, seeking, usingOriginal;
        double requestedTimeline, target;
        float switchStarted;

        public void Load()
        {
            if (Player == null)
            {
                decoder = new GameObject("Smooth reverse video decoder"); decoder.transform.SetParent(transform, false);
                Player = decoder.AddComponent<VideoPlayer>();
                texture = new RenderTexture(3840, 1920, 0, RenderTextureFormat.ARGB32)
                    { name = "Reverse tour video", antiAliasing = 1, useMipMap = false };
                texture.Create();
                Player.source = VideoSource.Url; Player.renderMode = VideoRenderMode.RenderTexture;
                Player.targetTexture = texture; Player.playOnAwake = false; Player.waitForFirstFrame = true;
                Player.skipOnDrop = true; Player.isLooping = false; Player.audioOutputMode = VideoAudioOutputMode.None;
                Player.prepareCompleted += OnPrepared; Player.frameReady += OnFrame;
                Player.seekCompleted += OnSeek; Player.errorReceived += OnError; Player.loopPointReached += OnEnd;
            }
            Player.Stop(); Prepared = false; Active = false; Switching = false; Failed = false;
            desiredPlaying = false; seeking = false; SeekOperations = 0; DecodedFrames = 0;
            Player.url = ResolvePath(); Player.sendFrameReadyEvents = true; Player.Prepare();
        }

        string ResolvePath()
        {
            usingOriginal = false;
            string name = Path.GetFileNameWithoutExtension(viewer.videoFile) + "-reverse-original.mp4";
            if (viewer.UsingOriginal)
            {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
                string original = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SourceFootage", name));
#else
                string original = Path.Combine(Application.persistentDataPath, "SourceFootage", name);
#endif
                if (File.Exists(original)) { usingOriginal = true; return original; }
            }
            return CompatiblePath();
        }
        string CompatiblePath() => Path.Combine(Application.streamingAssetsPath,
            Path.GetFileNameWithoutExtension(viewer.videoFile) + "-reverse.mp4");
        void OnPrepared(VideoPlayer source)
        {
            if (!FLHViewer.ResizeVideoTarget(source, texture)) { OnError(source, "Video dimensions exceed the supported texture size."); return; }
            source.Play();
        }
        void OnFrame(VideoPlayer source, long frame)
        {
            DecodedFrames++;
            if (!Prepared)
            {
                Prepared = true; source.Pause();
                Debug.Log($"FLH_REVERSE_READY: {source.width}x{source.height}, fps={source.frameRate:F3}, frames={source.frameCount}, originalRate={usingOriginal}");
                if (Switching) Position();
                return;
            }
            if (Switching && !seeking && Math.Abs(source.time - target) < .08)
                Activate();
        }
        void OnSeek(VideoPlayer source) { seeking = false; }
        void OnEnd(VideoPlayer source) { desiredPlaying = false; source.Pause(); }
        public bool Begin(double timeline)
        {
            if (Failed) return false;
            desiredPlaying = true;
            if (Active && !Switching)
            {
                if (TimelineTime > .015) Player.Play();
                return true;
            }
            requestedTimeline = timeline; Switching = true; switchStarted = Time.realtimeSinceStartup;
            if (Prepared) Position();
            return true;
        }
        void Position()
        {
            target = Math.Max(0, Math.Min(Endpoint, Endpoint - requestedTimeline));
            if (Math.Abs(Player.time - target) < .5 / Player.frameRate) { Activate(); return; }
            seeking = true; SeekOperations++; Player.time = target;
        }
        void Activate()
        {
            Active = true; Switching = false; viewer.ShowVideoTexture(texture);
            if (desiredPlaying && TimelineTime > .015 && !viewer.MenuOpen) Player.Play();
            else Player.Pause();
        }
        public void Pause()
        {
            desiredPlaying = false;
            if (Player != null && Player.isPrepared && Player.isActiveAndEnabled) Player.Pause();
        }
        public void Cancel()
        {
            Pause(); Switching = false; Active = false;
        }
        void OnError(VideoPlayer source, string error)
        {
            if (usingOriginal)
            {
                Debug.LogWarning("Original-rate reverse decode failed; trying compatible 4K reverse: " + error);
                usingOriginal = false; source.Stop(); Prepared = false; seeking = false;
                source.url = CompatiblePath(); source.Prepare(); return;
            }
            Fail(error);
        }
        void Fail(string error)
        {
            Cancel(); Failed = true;
            Debug.LogError("FLH_REVERSE_ERROR: " + error);
        }
        void Update()
        {
            if (Switching && Time.realtimeSinceStartup - switchStarted > 15) Fail("Reverse decoder did not finish changing direction.");
        }
        void OnDestroy()
        {
            if (Player != null)
            {
                Player.prepareCompleted -= OnPrepared; Player.frameReady -= OnFrame; Player.seekCompleted -= OnSeek;
                Player.errorReceived -= OnError; Player.loopPointReached -= OnEnd; Player.Stop();
            }
            if (decoder != null) Destroy(decoder);
            if (texture != null) { texture.Release(); Destroy(texture); }
        }
    }
}
