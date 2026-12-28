using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Video;
using UnityEngine.XR;

namespace FLH27
{
    public enum MenuBackground { CampusPhoto, ReceptionPhoto, RealRoom }

    [RequireComponent(typeof(VideoPlayer))]
    public sealed class FLHViewer : MonoBehaviour
    {
        public Camera viewCamera;
        public Material panorama;
        public RenderTexture videoTexture;
        public Texture2D poster;
        public InputActionAsset controls;
        public string videoFile = "flh27.mp4";
        public string originalFile = "flh27-original.mp4";
        [Tooltip("Initial horizontal look direction; does not modify the source video.")]
        public float initialYaw = 90;
        public bool loop;
        [Header("Design options - untick to go back to the original design")]
        [Tooltip("Opening screen with the HELP logo and a Start Tour button.")]
        public bool welcomeScreen = true;
        [Tooltip("Menu cards grow slightly, click softly and vibrate the controller when pointed at.")]
        public bool cardEffects = true;
        [Tooltip("Polished fonts, colours, cards and spacing for the menu and opening screen.")]
        public bool professionalLook = true;
        [Tooltip("Show the campus photo behind the opening screen. Untick to see the classroom instead.")]
        public bool campusPhoto = true;
        [Tooltip("Picture behind the menu pages. Real Room shows the user's surroundings in the headset, or the tour on a computer.")]
        public MenuBackground menuBackground = MenuBackground.CampusPhoto;
        [Tooltip("Gentle movement on the Start Tour button.")]
        public bool startButtonMotion = true;
        public bool IsVR { get; private set; }
        public bool Ready => player != null && player.isPrepared && hasFrame;
        public bool Playing => (player != null && player.isPlaying) || (SmoothReverse != null && SmoothReverse.Playing);
        public bool Rewinding => stickBackwardActive;
        public double Duration => player != null && player.isPrepared ? player.length : 19.267;
        public double TimeSeconds => !Ready ? 0 : switchingToForward ? forwardSwitchTarget :
            SmoothReverse != null && (SmoothReverse.Active || SmoothReverse.Switching) ? SmoothReverse.TimelineTime : player.time;
        public string Status { get; private set; } = "Preparing the lecture room...";
        public VideoPlayer Player => player;
        public FLHRay ControllerRay { get; private set; }
        public CampusMenu Menu { get; private set; }
        public ClassroomDoorPanel Doors { get; private set; }
        public FLHSmoothReverse SmoothReverse { get; private set; }
        public FLHComfortVignette Comfort { get; private set; }
        public bool UsingOriginal => usingOriginal;
        public bool LoadingLocation => loadingLocation;
        public int LocationPresentations { get; private set; }
        public double PresentedLocationTime { get; private set; }
        public string CurrentLocationId { get; private set; } = "flh27";
        public bool Seeking => loadingLocation || seeking || switchingToForward || (SmoothReverse != null && SmoothReverse.Switching);
        public bool MenuOpen => Menu != null && Menu.IsOpen;
        public string TourTitle { get; private set; } = "FLH 2.7";
        VideoPlayer player;
        Material originalSky, sky;
        InputActionAsset actions;
        float yaw, pitch;
        bool snapTurnArmed;
        RenderTexture heldLocationFrame;
        bool loadingLocation, loadSeekIssued, loadSeekSettled, loadTargetFrameSeen;
        double loadTarget, decodedLoadTime;
        bool hasFrame, seeking, wasPlayingBeforeFocusLoss, stickForwardActive, usingOriginal, smokeTesting;
        double queuedSeek = -1;
        float seekStarted;
        bool playAfterSeek;
        bool stickBackwardActive;
        bool switchingToForward;
        double forwardSwitchTarget;
        bool requireMovementRelease;
        double restoreLocationTime = -1;
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        Coroutine prepareWatchdog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void ConfigureQuestQuality()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Set once at startup, not every frame: reallocating XR eye buffers is expensive.
            QualitySettings.antiAliasing = 4;
            if (!Mathf.Approximately(XRSettings.eyeTextureResolutionScale, 1.25f))
                XRSettings.eyeTextureResolutionScale = 1.25f;
            XRSettings.renderViewportScale = 1f;
#endif
        }

        public InputAction Action(string name) => actions.FindAction("Viewer/" + name, true);

        void Awake()
        {
            smokeTesting = Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") >= 0;
            if (smokeTesting) Application.runInBackground = true;
            actions = Instantiate(controls);
            actions.Enable();
            var tracking = viewCamera.GetComponent<TrackedPoseDriver>();
            tracking.positionInput = new InputActionProperty(Action("HeadPosition"));
            tracking.rotationInput = new InputActionProperty(Action("HeadRotation"));
            tracking.trackingStateInput = new InputActionProperty(Action("HeadTracking"));
            IsVR = DetectVR();
            ConfigureQuestQuality();
            tracking.enabled = IsVR;
            yaw = initialYaw;
            viewCamera.transform.parent.localRotation = Quaternion.Euler(0, initialYaw, 0);
            if (!IsVR) viewCamera.transform.localRotation = Quaternion.identity;
            originalSky = RenderSettings.skybox;
            sky = new Material(panorama);
            sky.SetTexture("_MainTex", poster);
            RenderSettings.skybox = sky;
            // Own the runtime target; resizing a 6K tour must not mutate the scene's 4K asset.
            videoTexture = new RenderTexture(videoTexture.descriptor) { name = "Forward tour video" };
            videoTexture.Create();
            player = GetComponent<VideoPlayer>();
            player.source = VideoSource.Url;
            player.url = ResolveVideoPath();
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = videoTexture;
            player.playOnAwake = false;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.isLooping = loop;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.SetTargetAudioSource(0, GetComponent<AudioSource>());
            player.prepareCompleted += OnPrepared;
            player.errorReceived += OnError;
            player.seekCompleted += OnSeekCompleted;
            player.loopPointReached += OnEnd;
            player.sendFrameReadyEvents = true;
            player.frameReady += OnFirstFrame;
            var pointer = new GameObject("Right controller ray"); pointer.transform.SetParent(transform, false);
            ControllerRay = pointer.AddComponent<FLHRay>(); ControllerRay.viewer = this;
            Menu = gameObject.AddComponent<CampusMenu>(); Menu.viewer = this;
            Doors = gameObject.AddComponent<ClassroomDoorPanel>(); Doors.viewer = this;
            var walkwayMap = gameObject.AddComponent<FLHWalkwayMap>(); walkwayMap.viewer = this;
            SmoothReverse = gameObject.AddComponent<FLHSmoothReverse>(); SmoothReverse.viewer = this;
            Comfort = viewCamera.gameObject.AddComponent<FLHComfortVignette>();
            gameObject.AddComponent<FLHRealRoom>().viewer = this;
            SmoothReverse.Load();
            BeginLocationPreparation(-1);
            player.Prepare();
            WatchPreparation();
        }

        string ResolveVideoPath()
        {
            usingOriginal = false;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            string original = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SourceFootage", originalFile));
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg.StartsWith("--video-path=")) original = arg.Substring("--video-path=".Length);
            if (File.Exists(original)) { usingOriginal = true; return original; }
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            // App-specific storage preserves the original HEVC files without doubling the APK.
            string questOriginal = Path.Combine(Application.persistentDataPath, "SourceFootage", originalFile);
            if (File.Exists(questOriginal)) { usingOriginal = true; return questOriginal; }
#endif
            return Path.Combine(Application.streamingAssetsPath, videoFile);
        }

        void WatchPreparation()
        {
            if (prepareWatchdog != null) StopCoroutine(prepareWatchdog);
            prepareWatchdog = StartCoroutine(WaitForVideo());
        }

        IEnumerator WaitForVideo()
        {
            float deadline = UnityEngine.Time.realtimeSinceStartup + 20;
            while (!hasFrame && UnityEngine.Time.realtimeSinceStartup < deadline) yield return null;
            prepareWatchdog = null;
            if (!hasFrame && usingOriginal) OnError(player, "Original decoder did not deliver a frame within 20 seconds.");
        }

        public void PauseForMenu()
        {
            stickForwardActive = false; stickBackwardActive = false; playAfterSeek = false; queuedSeek = -1;
            if (player != null) player.Pause();
            SmoothReverse?.Pause();
        }
        public void LoadLocation(CampusLocation location, double returnTime = -1)
        {
            if (location == null || string.IsNullOrEmpty(location.video)) return;
            Doors?.OnLocationChanging(location.id);
            PauseForMenu(); HoldDisplayedFrame(); player.Stop();
            BeginLocationPreparation(returnTime);
            CurrentLocationId = location.id;
            switchingToForward = false;
            requireMovementRelease = true;
            videoFile = location.video; originalFile = location.original; TourTitle = location.name;
            var nextPoster = Resources.Load<Texture2D>(location.poster);
            if (nextPoster != null) poster = nextPoster;
            initialYaw = location.yaw;
            player.url = ResolveVideoPath(); player.sendFrameReadyEvents = true;
            SmoothReverse.Load();
            Status = "Preparing " + TourTitle + "..."; player.Prepare();
            WatchPreparation();
        }

        IEnumerator Start()
        {
            // XR can finish initializing after scene Awake, especially in the Editor.
            yield return null;
            RefreshVR();
            yield return new WaitForSecondsRealtime(1);
            Debug.Log($"FLH_QUALITY: VR={IsVR}, eye={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight}, scale={XRSettings.eyeTextureResolutionScale}, MSAA={QualitySettings.antiAliasing}");
            float deadline = UnityEngine.Time.realtimeSinceStartup + 30;
            while (!Ready && UnityEngine.Time.realtimeSinceStartup < deadline) yield return null;
            if (!Ready && !Status.StartsWith("Video error")) Status = "Video is taking longer than expected. Use Reload to try again.";
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") >= 0)
                StartCoroutine(SmokeTest());
        }

        bool DetectVR()
        {
            SubsystemManager.GetSubsystems(displays);
            return displays.Exists(d => d.running);
        }

        void RefreshVR()
        {
            bool active = DetectVR();
            if (active == IsVR) return;
            IsVR = active;
            snapTurnArmed = false;
            viewCamera.GetComponent<TrackedPoseDriver>().enabled = active;
            if (!active) ResetView();
            else { pitch = 0; viewCamera.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0); }
            Menu?.ConfigureMode();
            Doors?.ConfigureMode();
        }

        void OnPrepared(VideoPlayer source)
        {
            if (!ResizeVideoTarget(source, videoTexture)) { OnError(source, "Video dimensions exceed the supported texture size."); return; }
            // Decode one frame, then pause. This avoids a black sky while paused at startup.
            source.Play();
            Status = "Decoding first frame...";
        }

        internal static bool ResizeVideoTarget(VideoPlayer source, RenderTexture target)
        {
            int width = (int)source.width, height = (int)source.height;
            if (width <= 0 || height <= 0 || width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize) return false;
            if (target.width == width && target.height == height && target.IsCreated()) return true;
            target.Release(); target.width = width; target.height = height;
            return target.Create();
        }

        void OnFirstFrame(VideoPlayer source, long frame)
        {
            if (hasFrame)
            {
                if (switchingToForward && !seeking && Math.Abs(source.time - forwardSwitchTarget) < .10)
                    FinishForwardSwitch();
                return;
            }
            // Decode/seek off-screen. Never expose frame zero on the way to a saved doorway.
            double frameTime = frame / Math.Max(1, source.frameRate);
            if (!loadSeekIssued)
            {
                source.Pause();
                loadTarget = Math.Max(0, Math.Min(source.length - .10, restoreLocationTime >= 0 ? restoreLocationTime : 0));
                if (Math.Abs(frameTime - loadTarget) <= .10) { PresentLocation(source, frameTime); return; }
                loadSeekIssued = true; loadSeekSettled = false; loadTargetFrameSeen = false;
                seeking = true; seekStarted = UnityEngine.Time.realtimeSinceStartup;
                source.time = loadTarget;
                return;
            }
            if (Math.Abs(frameTime - loadTarget) > Math.Max(.10, 2 / Math.Max(1, source.frameRate))) return;
            decodedLoadTime = frameTime; loadTargetFrameSeen = true;
            if (loadSeekSettled) PresentLocation(source, frameTime);
        }

        void BeginLocationPreparation(double target)
        {
            hasFrame = false; seeking = false; loadingLocation = true;
            loadSeekIssued = loadSeekSettled = loadTargetFrameSeen = false;
            restoreLocationTime = target;
        }

        void HoldDisplayedFrame()
        {
            var displayed = sky.GetTexture("_MainTex") as RenderTexture;
            if (displayed == null || displayed == heldLocationFrame || !displayed.IsCreated()) return;
            if (heldLocationFrame == null || heldLocationFrame.width != displayed.width || heldLocationFrame.height != displayed.height)
            {
                if (heldLocationFrame != null) { heldLocationFrame.Release(); Destroy(heldLocationFrame); }
                var descriptor = displayed.descriptor;
                descriptor.depthBufferBits = 0; descriptor.msaaSamples = 1; descriptor.useMipMap = false;
                heldLocationFrame = new RenderTexture(descriptor) { name = "Held tour transition frame" };
                heldLocationFrame.Create();
            }
            Graphics.Blit(displayed, heldLocationFrame);
            sky.SetTexture("_MainTex", heldLocationFrame);
        }

        void PresentLocation(VideoPlayer source, double frameTime)
        {
            source.Pause(); source.sendFrameReadyEvents = false;
            hasFrame = true; seeking = false; loadingLocation = false; restoreLocationTime = -1;
            PresentedLocationTime = frameTime; LocationPresentations++;
            ResetView(); sky.SetTexture("_MainTex", videoTexture);
            Status = "Ready to explore";
            Debug.Log($"FLH_LOCATION_PRESENTED: {CurrentLocationId}, target={loadTarget:F3}s, decoded={frameTime:F3}s, presentation={LocationPresentations}");
            Debug.Log($"FLH_VIDEO_READY: original={usingOriginal}, size={source.width}x{source.height}, target={videoTexture.width}x{videoTexture.height}, file={Path.GetFileName(source.url)}");
        }

        void OnError(VideoPlayer source, string message)
        {
            if (usingOriginal)
            {
                Debug.LogWarning("Original video could not be decoded; switching to compatible 4K copy: " + message);
                double retryTime = loadingLocation ? restoreLocationTime : TimeSeconds;
                HoldDisplayedFrame(); PauseForMenu();
                usingOriginal = false;
                source.Stop(); hasFrame = false; seeking = false; queuedSeek = -1; stickForwardActive = false; stickBackwardActive = false;
                BeginLocationPreparation(retryTime);
                source.url = Path.Combine(Application.streamingAssetsPath, videoFile);
                SmoothReverse.Load();
                source.sendFrameReadyEvents = true;
                Status = "Preparing compatible 4K video...";
                source.Prepare();
                WatchPreparation();
                return;
            }
            Status = "Video error: " + message;
            Debug.LogError(Status);
            hasFrame = false;
            seeking = false; loadingLocation = false;
            sky.SetTexture("_MainTex", poster);
        }

        void OnEnd(VideoPlayer source)
        {
            if (!loop) Status = "Tour complete - replay or explore this view";
        }

        public void TogglePlay()
        {
            if (!Ready || MenuOpen) return;
            if (stickBackwardActive)
            {
                PauseForMenu(); requireMovementRelease = true;
                Status = "Paused - release the left stick before moving again";
                return;
            }
            if (SmoothReverse.Active || SmoothReverse.Switching)
            {
                SwitchToForward(TimeSeconds, true); return;
            }
            if (seeking) { playAfterSeek = !playAfterSeek; return; }
            if (player.isPlaying) { player.Pause(); Status = "Paused - look around"; }
            else if (player.time >= Duration - 0.15) { Seek(0); playAfterSeek = true; }
            else { player.Play(); Status = "Playing the recorded route"; }
        }

        public void Seek(double seconds)
        {
            if (MenuOpen) return;
            if (stickBackwardActive)
            {
                PauseForMenu(); requireMovementRelease = true;
            }
            if (SmoothReverse.Active || SmoothReverse.Switching)
            {
                SwitchToForward(seconds, false); return;
            }
            SeekInternal(seconds);
        }

        internal void ShowVideoTexture(RenderTexture texture) => sky.SetTexture("_MainTex", texture);
        void SwitchToForward(double seconds, bool resume)
        {
            forwardSwitchTarget = Math.Max(0, Math.Min(Duration - .10, seconds));
            SmoothReverse.Pause(); SmoothReverse.Cancel();
            switchingToForward = true; player.sendFrameReadyEvents = true;
            if (!seeking && Math.Abs(player.time - forwardSwitchTarget) < .025)
            {
                playAfterSeek = resume; FinishForwardSwitch(); return;
            }
            SeekInternal(forwardSwitchTarget); playAfterSeek = resume;
        }
        void FinishForwardSwitch()
        {
            switchingToForward = false; ShowVideoTexture(videoTexture); player.sendFrameReadyEvents = false;
            if (playAfterSeek && !MenuOpen) player.Play(); else player.Pause();
        }

        void SeekInternal(double seconds)
        {
            if (!Ready || MenuOpen) return;
            double target = Math.Max(0, Math.Min(Duration - 0.10, seconds));
            if (seeking) { queuedSeek = target; return; }
            if (Math.Abs(player.time - target) < 0.025) return;
            playAfterSeek = player.isPlaying;
            player.Pause();
            seeking = true;
            seekStarted = UnityEngine.Time.realtimeSinceStartup;
            player.time = target;
        }

        public void ForwardStick(float vertical)
        {
            if (MenuOpen) return;
            // A held movement stick must not start walking in a newly entered room.
            if (requireMovementRelease)
            {
                if (Mathf.Abs(vertical) <= .2f) requireMovementRelease = false;
                return;
            }
            if (!Ready || switchingToForward || seeking) return;
            bool backward = vertical < -(stickBackwardActive ? .2f : .35f);
            if (backward)
            {
                if (!stickBackwardActive)
                {
                    stickForwardActive = false; stickBackwardActive = true;
                    player.Pause(); playAfterSeek = false; queuedSeek = -1;
                    if (!SmoothReverse.Begin(TimeSeconds))
                    {
                        stickBackwardActive = false; requireMovementRelease = true;
                        Status = "Smooth backward video is unavailable - reload or check the reverse files";
                        return;
                    }
                }
                if (SmoothReverse.Failed)
                {
                    stickBackwardActive = false; requireMovementRelease = true;
                    Status = "Smooth backward video failed to decode - reload to try again";
                    return;
                }
                Status = SmoothReverse.Switching ? "Changing to smooth backward playback..." :
                    TimeSeconds <= .02 ? "Start of recorded route - push up to move forward" :
                    "Moving backward smoothly - release stick to stop";
                return;
            }
            if (stickBackwardActive)
            {
                stickBackwardActive = false; queuedSeek = -1; playAfterSeek = false; player.Pause();
                SmoothReverse.Pause();
                Status = "Paused - push left stick up / down to move";
            }
            // Hysteresis avoids rapid play/pause when a thumb rests near the dead zone.
            bool forward = vertical > (stickForwardActive ? 0.2f : 0.35f);
            if (forward && !stickForwardActive && Ready)
            {
                stickForwardActive = true;
                if (!Playing) TogglePlay();
                Status = "Moving along the recorded route - release stick to pause";
            }
            else if (!forward && stickForwardActive)
            {
                stickForwardActive = false;
                playAfterSeek = false;
                player.Pause();
                Status = "Paused - push left stick up / down to move";
            }
        }

        public static float WalkingAxis(float gamepadAxis, bool up, bool down) =>
            up || down ? (up ? 1f : 0f) - (down ? 1f : 0f) : gamepadAxis;

        void OnSeekCompleted(VideoPlayer source)
        {
            if (loadingLocation && loadSeekIssued)
            {
                loadSeekSettled = true;
                if (loadTargetFrameSeen) PresentLocation(source, decodedLoadTime);
                return;
            }
            seeking = false;
            if (queuedSeek >= 0)
            {
                double next = queuedSeek;
                queuedSeek = -1;
                bool resume = playAfterSeek;
                SeekInternal(next);
                playAfterSeek = resume;
                if (seeking) return;
            }
            if (playAfterSeek && !switchingToForward) source.Play();
        }

        public void Restart() { Seek(0); playAfterSeek = true; if (!seeking && Ready) player.Play(); }
        public void ToggleLoop() { loop = !loop; player.isLooping = loop; }
        public void ToggleMute() { var audio = GetComponent<AudioSource>(); audio.mute = !audio.mute; }
        public bool Muted => GetComponent<AudioSource>().mute;
        public void Reload()
        {
            PauseForMenu(); requireMovementRelease = true;
            HoldDisplayedFrame();
            player.Stop(); hasFrame = false; seeking = false; queuedSeek = -1;
            BeginLocationPreparation(-1);
            switchingToForward = false; SmoothReverse.Load();
            player.sendFrameReadyEvents = true;
            Status = "Reloading video..."; player.Prepare();
        }
        public void ResetView()
        {
            if (loadingLocation) return;
            yaw = initialYaw; pitch = 0;
            snapTurnArmed = false;
            if (IsVR)
            {
                float headYaw = viewCamera.transform.localEulerAngles.y;
                yaw = initialYaw - headYaw;
                viewCamera.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0);
                Menu?.PlaceInFront();
            }
            else
            {
                viewCamera.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0);
                viewCamera.transform.localRotation = Quaternion.identity;
                viewCamera.fieldOfView = 75;
            }
        }

        public static float CalculateSnapYaw(float currentYaw, Vector2 stick, ref bool armed, bool blocked = false)
        {
            // One yaw step per deliberate push; holding cannot repeat a turn.
            // Up/down never applies artificial pitch to the tracked headset.
            if (blocked) { armed = false; return currentYaw; }
            if (stick.magnitude <= .2f) { armed = true; return currentYaw; }
            if (!armed || Mathf.Abs(stick.x) < .65f || Mathf.Abs(stick.x) < Mathf.Abs(stick.y)) return currentYaw;
            armed = false;
            return Mathf.Repeat(currentYaw + Mathf.Sign(stick.x) * 30 + 180, 360) - 180;
        }

        void LookWithRightStick(Vector2 stick)
        {
            float next = CalculateSnapYaw(yaw, stick, ref snapTurnArmed, MenuOpen || loadingLocation);
            if (next == yaw) return;
            yaw = next; pitch = 0;
            // Rotate the tracking origin, never overwrite the headset's tracked local pose.
            viewCamera.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        public static bool ShouldShowMotionVignette(bool vr, bool ready, bool playing, bool busy, bool menu) =>
            vr && ready && playing && !busy && !menu;

        void LateUpdate()
        {
            Comfort?.UpdateEffect(ShouldShowMotionVignette(IsVR, Ready, Playing, Seeking, MenuOpen), UnityEngine.Time.unscaledDeltaTime);
        }

        void Update()
        {
            RefreshVR();
            if (seeking && UnityEngine.Time.realtimeSinceStartup - seekStarted > 5)
            {
                if (loadingLocation) OnError(player, "Destination frame did not finish decoding.");
                else { seeking = false; PauseForMenu(); requireMovementRelease = true; Status = "Seek timed out. Try another point or Reload."; }
            }
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) TogglePlay();
                if (keyboard.rKey.wasPressedThisFrame) ResetView();
                if (keyboard.escapeKey.wasPressedThisFrame && !Menu.SkipWelcome()) Menu.Back();
                if (keyboard.mKey.wasPressedThisFrame && !Menu.SkipWelcome()) Menu.Toggle();
                if (keyboard.fKey.wasPressedThisFrame) Screen.fullScreen = !Screen.fullScreen;
            }
            if (IsVR)
            {
                if (Action("PlayPause").WasPressedThisFrame()) TogglePlay();
                if (Action("Menu").WasPressedThisFrame() && !Menu.SkipWelcome()) Menu.Toggle();
                if (Action("Reset").WasPressedThisFrame()) ResetView();
                LookWithRightStick(Action("Look").ReadValue<Vector2>());
                Vector2 joystick = Action("Scrub").ReadValue<Vector2>();
                if (!smokeTesting) ForwardStick(joystick.y);
            }
            else
            {
                if (!smokeTesting) ForwardStick(WalkingAxis(Gamepad.current != null ? Gamepad.current.leftStick.ReadValue().y : 0,
                    keyboard != null && keyboard.upArrowKey.isPressed, keyboard != null && keyboard.downArrowKey.isPressed));
                var mouse = Mouse.current;
                if (!MenuOpen && !loadingLocation && mouse != null && mouse.rightButton.isPressed)
                {
                    var delta = mouse.delta.ReadValue();
                    yaw += delta.x * 0.12f; pitch = Mathf.Clamp(pitch - delta.y * 0.12f, -85, 85);
                }
                if (!MenuOpen && !loadingLocation && keyboard != null)
                {
                    float speed = 60 * UnityEngine.Time.unscaledDeltaTime;
                    if (keyboard.aKey.isPressed) yaw -= speed;
                    if (keyboard.dKey.isPressed) yaw += speed;
                    if (keyboard.wKey.isPressed) pitch = Mathf.Max(-85, pitch - speed);
                    if (keyboard.sKey.isPressed) pitch = Mathf.Min(85, pitch + speed);
                }
                viewCamera.transform.parent.localRotation = Quaternion.Euler(0, yaw, 0);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") >= 0) return;
            if (!focused && Ready) { wasPlayingBeforeFocusLoss = Playing || Rewinding; PauseForMenu(); requireMovementRelease = true; }
            if (focused && wasPlayingBeforeFocusLoss && Ready) { Status = "Paused after losing focus - press Play to continue"; wasPlayingBeforeFocusLoss = false; }
        }

        IEnumerator SmokeTest()
        {
            string dir = Path.Combine(Application.dataPath, "..", "Validation");
            Directory.CreateDirectory(dir);
            if (!Ready) { File.WriteAllText(Path.Combine(dir, "failed.txt"), Status); Application.Quit(2); yield break; }
            yield return new WaitForSecondsRealtime(.5f);
            bool menuPassed = MenuOpen && Menu.ScreenName == "Blocks";
            Capture(Path.Combine(dir, "00-map.png"));
            Menu.ChooseBlock("F"); yield return null;
            menuPassed &= Menu.ScreenName == "Floors";
            Capture(Path.Combine(dir, "00a-floors.png"));
            Menu.ChooseFloor("2"); yield return null;
            menuPassed &= Menu.ScreenName == "Locations";
            Capture(Path.Combine(dir, "00b-classrooms-walkways.png"));
            Menu.OpenFacilities(); yield return null;
            menuPassed &= Menu.ScreenName == "Facilities";
            Capture(Path.Combine(dir, "00c-facilities.png"));
            Menu.Toggle();
            bool menuTogglePassed = !MenuOpen && !Menu.Canvas.gameObject.activeSelf && !Playing;
            Menu.Toggle();
            menuTogglePassed &= MenuOpen && Menu.ScreenName == "Facilities" && Menu.Canvas.gameObject.activeSelf;
            // Exercise the headset-following menu without XR hardware.
            var head = viewCamera.transform;
            Vector3 savedHeadPosition = head.localPosition;
            Quaternion savedHeadRotation = head.localRotation;
            Menu.Canvas.renderMode = RenderMode.WorldSpace;
            Menu.AttachToHead();
            head.localPosition += new Vector3(1, .2f, -1);
            head.localRotation = Quaternion.Euler(20, 95, 8);
            bool menuHeadFollowPassed = Menu.Canvas.transform.parent == head &&
                Vector3.Distance(Menu.Canvas.transform.localPosition,new Vector3(0, -.15f, 2.7f)) < .001f &&
                Quaternion.Angle(Menu.Canvas.transform.localRotation,Quaternion.identity) < .01f;
            head.localPosition = savedHeadPosition; head.localRotation = savedHeadRotation;
            Menu.ConfigureMode();
            Menu.ShowFacility("music"); yield return null;
            menuPassed &= Menu.ScreenName == "Facility";
            Menu.Back(); menuPassed &= Menu.ScreenName == "Facilities";
            Menu.OpenMap(); Menu.ChooseBlock("A"); yield return null;
            Capture(Path.Combine(dir, "00d-unlisted-floors.png"));
            Menu.Back(); menuPassed &= Menu.ScreenName == "Blocks";
            Menu.ChooseBlock("F"); Menu.ChooseFloor("2");
            menuPassed &= Menu.ChooseLocation("flh27") && !MenuOpen;
            float loadDeadline = UnityEngine.Time.realtimeSinceStartup + 30;
            while (!Ready && UnityEngine.Time.realtimeSinceStartup < loadDeadline) yield return null;
            if (!Ready) { File.WriteAllText(Path.Combine(dir, "failed.txt"), Status); Application.Quit(2); yield break; }
            bool originalMain = usingOriginal;
            double mainDuration = Duration;
            yield return new WaitForSecondsRealtime(1);
            Capture(Path.Combine(dir, "01-ready.png"));
            yield return new WaitForSecondsRealtime(1);
            Seek(8);
            float deadline = UnityEngine.Time.realtimeSinceStartup + 10;
            while (seeking && UnityEngine.Time.realtimeSinceStartup < deadline) yield return null;
            yield return new WaitForSecondsRealtime(0.25f);
            double seekResult = TimeSeconds;
            bool seekPassed = Math.Abs(TimeSeconds - 8) < 0.3;
            ForwardStick(0);
            ForwardStick(1);
            yield return new WaitForSecondsRealtime(2);
            bool playbackPassed = TimeSeconds > 9;
            ForwardStick(0);
            double releasedTime = TimeSeconds;
            yield return new WaitForSecondsRealtime(0.5f);
            bool stickPausePassed = !Playing && Math.Abs(TimeSeconds - releasedTime) < 0.06;
            Capture(Path.Combine(dir, "02-seek-playback.png"));
            yield return new WaitForSecondsRealtime(1);
            yaw += 90;
            yield return new WaitForSecondsRealtime(0.5f);
            Capture(Path.Combine(dir, "03-look-around.png"));
            yield return new WaitForSecondsRealtime(1);
            ResetView();
            Menu.OpenMap();
            double menuTime = TimeSeconds; ForwardStick(1);
            yield return new WaitForSecondsRealtime(.3f);
            bool menuPauses = !Playing && Math.Abs(TimeSeconds-menuTime) < .06;
            Menu.ChooseBlock("F"); Menu.ChooseFloor("2");
            bool walkwayPassed = Menu.ChooseLocation("f2-walkway");
            loadDeadline = UnityEngine.Time.realtimeSinceStartup + 30;
            while (!Ready && UnityEngine.Time.realtimeSinceStartup < loadDeadline) yield return null;
            walkwayPassed &= Ready && Duration > 49 && Duration < 51 && player.width == 3840 && player.height == 1920;
            if (Ready)
            {
                Seek(5); loadDeadline = UnityEngine.Time.realtimeSinceStartup + 10;
                while (seeking && UnityEngine.Time.realtimeSinceStartup < loadDeadline) yield return null;
                ForwardStick(0); ForwardStick(1); yield return new WaitForSecondsRealtime(1);
                walkwayPassed &= TimeSeconds > 5.4;
                ForwardStick(0); walkwayPassed &= !Playing;
                Capture(Path.Combine(dir,"04-walkway.png"));
            }
            Menu.OpenMap();
            string report = $"Map / floor / location / facilities navigation: {menuPassed}\nB/M menu toggle preserves page and paused state: {menuTogglePassed}\nMenu follows headset with its lower VR pose: {menuHeadFollowPassed}\nMenu pauses and blocks stick playback: {menuPauses}\nClassroom prepared: True\nSeek to 8s: {seekPassed} (actual {seekResult:F3}s)\nStick up advances playback: {playbackPassed}\nStick release pauses and holds time: {stickPausePassed}\nOriginal classroom source selected: {originalMain}\nClassroom duration: {mainDuration:F3}s\nWalkway loads, seeks and plays at 3840x1920: {walkwayPassed}\nWalkway duration: {Duration:F3}s\nXR active: {IsVR}\nHeadset hardware validation: not performed\n";
            File.WriteAllText(Path.Combine(dir, "results.txt"), report);
            Debug.Log(report);
            Application.Quit(menuPassed && menuTogglePassed && menuHeadFollowPassed && menuPauses && walkwayPassed && seekPassed && playbackPassed && stickPausePassed ? 0 : 3);
        }

        void Capture(string path)
        {
            // Explicitly render so background / batchmode tests also produce real images.
            Canvas[] canvases = { Menu.Canvas };
            var previousModes = new RenderMode[canvases.Length];
            var previousTarget = viewCamera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            target.Create();
            viewCamera.targetTexture = target;
            for (int i=0;i<canvases.Length;++i)
            {
                previousModes[i]=canvases[i].renderMode;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = viewCamera; canvases[i].planeDistance = 1;
            }
            Canvas.ForceUpdateCanvases();
            viewCamera.Render();
            RenderTexture.active = target;
            var screenshot = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); screenshot.Apply();
            File.WriteAllBytes(path, screenshot.EncodeToPNG());
            RenderTexture.active = previousActive; viewCamera.targetTexture = previousTarget;
            for (int i=0;i<canvases.Length;++i) canvases[i].renderMode = previousModes[i];
            Destroy(screenshot); target.Release(); Destroy(target);
        }

        void OnDestroy()
        {
            if (player != null)
            {
                player.prepareCompleted -= OnPrepared; player.frameReady -= OnFirstFrame;
                player.errorReceived -= OnError; player.seekCompleted -= OnSeekCompleted; player.loopPointReached -= OnEnd;
                player.Stop();
            }
            if (actions != null) { actions.Disable(); Destroy(actions); }
            RenderSettings.skybox = originalSky;
            if (sky != null) Destroy(sky);
            if (videoTexture != null) { videoTexture.Release(); Destroy(videoTexture); }
            if (heldLocationFrame != null) { heldLocationFrame.Release(); Destroy(heldLocationFrame); }
        }
    }
}
