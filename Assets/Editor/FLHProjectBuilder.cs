using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Video;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace FLH27.Editor
{
    public static class FLHProjectBuilder
    {
        const string ScenePath = "Assets/Scenes/FLH27.unity";

        [MenuItem("FLH 2.7/Rebuild scene and configure Quest 3")]
        public static void Setup()
        {
            foreach (string folder in new[] { "Scenes", "Materials", "Settings", "Resources" })
                Directory.CreateDirectory("Assets/" + folder);
            AssetDatabase.Refresh();
            PlayerSettings.companyName = "FLH Project";
            PlayerSettings.productName = "FLH 2.7 Virtual Tour";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.flhproject.flh27tour");
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            QualitySettings.antiAliasing = 2;
            QualitySettings.vSyncCount = 0;
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
            ConfigureXR();

            var poster = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/FLH27Poster.png");
            var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/FLH27Poster.png");
            importer.maxTextureSize = 4096; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/Materials/FLH27Video.renderTexture");
            if (rt == null)
            {
                rt = new RenderTexture(3840, 1920, 0, RenderTextureFormat.ARGB32) { name = "FLH27Video", antiAliasing = 1, useMipMap = false };
                AssetDatabase.CreateAsset(rt, "Assets/Materials/FLH27Video.renderTexture");
            }
            var panorama = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FLH27Panorama.mat");
            if (panorama == null) { panorama = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(panorama, "Assets/Materials/FLH27Panorama.mat"); }
            panorama.SetTexture("_MainTex", poster);
            panorama.SetFloat("_Mapping", 1); // Latitude / longitude, matching the 2:1 source.
            panorama.SetFloat("_ImageType", 0); // Full 360 degrees.
            panorama.SetFloat("_Layout", 0); // Monoscopic footage.
            panorama.SetFloat("_Exposure", 1);
            panorama.SetColor("_Tint", Color.gray);
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/FLHRay.mat") == null)
                AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), "Assets/Resources/FLHRay.mat");
            var inputs = BuildInput();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = panorama;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;
            var origin = new GameObject("View origin - seated 360 video");
            origin.transform.rotation = Quaternion.Euler(0, 90, 0);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(TrackedPoseDriver));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(origin.transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox; camera.fieldOfView = 75;
            camera.nearClipPlane = 0.05f; camera.farClipPlane = 100; camera.allowHDR = false;
            var tracking = cameraObject.GetComponent<TrackedPoseDriver>();
            tracking.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var host = new GameObject("FLH 2.7 - video and controls", typeof(VideoPlayer), typeof(AudioSource));
            var audio = host.GetComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 0;
            var video = host.GetComponent<VideoPlayer>(); video.playOnAwake = false;
            video.source = VideoSource.Url; video.url = "Assets/StreamingAssets/flh27.mp4";
            video.renderMode = VideoRenderMode.RenderTexture; video.targetTexture = rt;
            var viewer = host.AddComponent<FLHViewer>();
            viewer.viewCamera = camera; viewer.panorama = panorama; viewer.videoTexture = rt; viewer.poster = poster; viewer.controls = inputs;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUtility.SetDirty(panorama);
            AssetDatabase.SaveAssets();
            Debug.Log("FLH_SETUP_OK: scene, input, video and Android OpenXR configured.");
        }

        static void ConfigureXR()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/Settings/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            general.InitManagerOnStart = true;
            bool assigned = XRPackageMetadataStore.AssignLoader(perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android), "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android);
            if (!assigned) throw new Exception("Cannot assign Android OpenXR loader.");
            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (xr == null) throw new Exception("OpenXR settings unavailable.");
            xr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            var quest = xr.GetFeature<MetaQuestFeature>();
            if (quest == null) throw new Exception("Meta Quest feature unavailable.");
            quest.enabled = true;
            xr.GetFeature<OculusTouchControllerProfile>().enabled = true;
            xr.GetFeature<MetaQuestTouchPlusControllerProfile>().enabled = true;
            EditorUtility.SetDirty(quest); EditorUtility.SetDirty(xr); EditorUtility.SetDirty(general); EditorUtility.SetDirty(perTarget);
            // Standalone deliberately has no XR loader, for ordinary mouse/keyboard testing.
        }

        static InputActionAsset BuildInput()
        {
            var input = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Viewer"); input.AddActionMap(map);
            map.AddAction("HeadPosition", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlLayout: "Vector3");
            map.AddAction("HeadRotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlLayout: "Quaternion");
            map.AddAction("HeadTracking", InputActionType.Value, "<XRHMD>/trackingState", expectedControlLayout: "Integer");
            map.AddAction("PlayPause", InputActionType.Button, "<XRController>{RightHand}/primaryButton");
            map.AddAction("Menu", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
            map.AddAction("Reset", InputActionType.Button, "<XRController>{LeftHand}/primaryButton");
            map.AddAction("Scrub", InputActionType.Value, "<XRController>{LeftHand}/thumbstick", expectedControlLayout: "Vector2");
            map.AddAction("Look", InputActionType.Value, "<XRController>{RightHand}/thumbstick", expectedControlLayout: "Vector2");
            map.AddAction("RightPosition", InputActionType.Value, "<XRController>{RightHand}/pointerPosition", expectedControlLayout: "Vector3");
            map.AddAction("RightRotation", InputActionType.Value, "<XRController>{RightHand}/pointerRotation", expectedControlLayout: "Quaternion");
            map.AddAction("RightTracked", InputActionType.Value, "<XRController>{RightHand}/isTracked", expectedControlLayout: "Button");
            map.AddAction("Select", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            string path = "Assets/Settings/FLHControls.inputactions";
            File.WriteAllText(path, input.ToJson());
            UnityEngine.Object.DestroyImmediate(input);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }

        [MenuItem("FLH 2.7/Build Windows test app")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "../FLH27-Windows/FLH27.exe");
            if (Directory.Exists("SourceFootage"))
            {
                Directory.CreateDirectory("../FLH27-Windows/SourceFootage");
                foreach (string original in Directory.GetFiles("SourceFootage", "*.mp4"))
                    File.Copy(original, "../FLH27-Windows/SourceFootage/" + Path.GetFileName(original), true);
            }
        }

        [MenuItem("FLH 2.7/Build Quest 3 APK")]
        public static void BuildQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "../FLH27-Quest3.apk");
        }

        [MenuItem("FLH 2.7/Build sharper Quest 3 APK")]
        public static void BuildSharpQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.bundleVersion = "1.0.5";
            PlayerSettings.Android.bundleVersionCode = 6;
            FLHJoystickValidation.Validate();
            Build(BuildTarget.Android, "../FLH27-Quest3-Sharp.apk");
        }

        [MenuItem("FLH 2.7/Build classroom door Quest APK")]
        public static void BuildDoorQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.bundleVersion = "1.0.5";
            PlayerSettings.Android.bundleVersionCode = 6;
            FLHDoorValidation.Validate();
            Build(BuildTarget.Android, "../FLH27-Quest3-Door.apk");
        }

        [MenuItem("FLH 2.7/Build backward controls Quest APK")]
        public static void BuildBackwardQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.bundleVersion = "1.0.5";
            PlayerSettings.Android.bundleVersionCode = 6;
            FLHBackwardValidation.Validate();
            Build(BuildTarget.Android, "../FLH27-Quest3-Backwards.apk");
        }

        static void Build(BuildTarget target, string path)
        {
            if (target == BuildTarget.Android)
            {
                // Retain the local test application's identity across laptop/sandbox builds.
                // This is a standard Android debug key, not a production publishing key.
                string key = Path.GetFullPath("BuildSupport/quest-debug.keystore");
                if (!File.Exists(key)) throw new FileNotFoundException("Keep the original Quest test signing key with this project.", key);
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keystorePass = "android";
                PlayerSettings.Android.keyaliasName = "androiddebugkey";
                PlayerSettings.Android.keyaliasPass = "android";
            }
            ConfigureMenuAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, target = target, locationPathName = path, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("FLH build failed: " + report.summary.result);
            Debug.Log($"FLH_BUILD_OK: {target} {report.summary.totalSize} bytes");
        }

        [MenuItem("FLH 2.7/Build smooth forward backward Quest APK")]
        public static void BuildSmoothQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.bundleVersion = "1.0.6";
            PlayerSettings.Android.bundleVersionCode = 7;
            FLHBackwardValidation.Validate();
            foreach (string file in new[] { "flh27-reverse.mp4", "f2-walkway-reverse.mp4" })
                if (!File.Exists("Assets/StreamingAssets/" + file)) throw new FileNotFoundException("Reverse asset missing", file);
            Build(BuildTarget.Android, "../FLH27-Quest3-Smooth.apk");
        }

        [MenuItem("FLH 2.7/Build latest classroom exit Quest APK")]
        public static void BuildExitQuest()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building the Quest update.");
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.bundleVersion = "1.0.13";
            PlayerSettings.Android.bundleVersionCode = 14;
            FLHBackwardValidation.Validate();
            var catalog = CampusCatalog.Load();
            int tours = 0;
            foreach (var block in catalog.blocks ?? Array.Empty<CampusBlock>())
                foreach (var floor in block.floors ?? Array.Empty<CampusFloor>())
                    foreach (var location in floor.locations ?? Array.Empty<CampusLocation>())
                    {
                        if (string.IsNullOrEmpty(location.video)) continue;
                        foreach (string file in new[] { location.video, Path.GetFileNameWithoutExtension(location.video) + "-reverse.mp4" })
                            if (!File.Exists("Assets/StreamingAssets/" + file)) throw new FileNotFoundException("Tour playback asset missing", file);
                        if (Resources.Load<Texture2D>(location.poster) == null || Resources.Load<Texture2D>(location.thumbnail) == null)
                            throw new FileNotFoundException("Tour preview missing", location.id);
                        ++tours;
                    }
            Debug.Log("FLH_LATEST_QUEST_MEDIA_OK: " + tours + " tours, compatible forward/reverse files and previews present.");
            Build(BuildTarget.Android, "../FLH27-Quest3-Exit.apk");
        }

        static void ConfigureMenuAssets()
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles("Assets/Resources/Campus", "*.png", SearchOption.AllDirectories))
            {
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) continue;
                importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
                importer.maxTextureSize = Mathf.Max(4096, Mathf.NextPowerOfTwo(Mathf.Max(sourceWidth, sourceHeight)));
                importer.npotScale = TextureImporterNPOTScale.None;
                // Floor plans are shown much smaller than their source, so they need mipmaps to stay readable.
                string assetName = Path.GetFileNameWithoutExtension(file);
                bool floorPlan = assetName.EndsWith("Plan") || file.Replace('\\', '/').Contains("/GroupTours/Plans/");
                importer.mipmapEnabled = floorPlan; importer.wrapMode = TextureWrapMode.Clamp;
                if (floorPlan)
                {
                    importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                    importer.filterMode = FilterMode.Trilinear; importer.mipMapBias = -.5f;
                }
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        public static void SetupAndBuildWindows() { Setup(); BuildWindows(); }
    }
}
