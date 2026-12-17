using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FLH27.Editor
{
    public static class FLHJoystickValidation
    {
        [MenuItem("FLH 2.7/Validate right joystick")]
        public static void Validate()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/FLHControls.inputactions");
            Check(controls != null, "Input asset exists");
            Check(controls.FindAction("Viewer/Look", true).bindings[0].path == "<XRController>{RightHand}/thumbstick", "Right stick binding");
            Check(controls.FindAction("Viewer/Scrub", true).bindings[0].path == "<XRController>{LeftHand}/thumbstick", "Left stick binding preserved");
            bool armed = false;
            float yaw = FLHViewer.CalculateSnapYaw(90, Vector2.right, ref armed);
            Check(yaw == 90, "Held stick on startup cannot turn");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.zero, ref armed);
            Check(armed, "Neutral arms a turn");
            Check(FLHViewer.CalculateSnapYaw(yaw, new Vector2(.64f, 0), ref armed) == 90, "Deliberate push threshold");
            yaw = FLHViewer.CalculateSnapYaw(yaw, Vector2.right, ref armed);
            Check(yaw == 120 && !armed, "Right turns exactly 30 degrees");
            for (int i = 0; i < 300; i++) yaw = FLHViewer.CalculateSnapYaw(yaw, Vector2.right, ref armed);
            Check(yaw == 120, "Holding cannot repeat regardless of frame rate");
            Check(FLHViewer.CalculateSnapYaw(yaw, Vector2.left, ref armed) == 120, "Direction change requires release");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.zero, ref armed);
            yaw = FLHViewer.CalculateSnapYaw(yaw, Vector2.left, ref armed);
            Check(yaw == 90, "Left turns exactly 30 degrees after release");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.zero, ref armed);
            Check(FLHViewer.CalculateSnapYaw(yaw, Vector2.up, ref armed) == yaw, "Up cannot tilt or turn");
            Check(FLHViewer.CalculateSnapYaw(yaw, Vector2.down, ref armed) == yaw, "Down cannot tilt or turn");
            Check(FLHViewer.CalculateSnapYaw(yaw, new Vector2(.7f, 1), ref armed) == yaw, "Mostly vertical push cannot accidentally turn");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.right, ref armed, true);
            Check(!armed && FLHViewer.CalculateSnapYaw(yaw, Vector2.right, ref armed) == yaw, "Menu/loading requires release afterwards");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.zero, ref armed);
            Check(FLHViewer.CalculateSnapYaw(170, Vector2.right, ref armed) == -160, "Yaw wraps without changing angle");
            FLHViewer.CalculateSnapYaw(yaw, Vector2.zero, ref armed);
            Check(FLHViewer.CalculateSnapYaw(55, Vector2.right, ref armed) == 85, "Recenter continuity");
            Check(FLHViewer.ShouldShowMotionVignette(true, true, true, false, false), "VR playback enables motion edges");
            Check(!FLHViewer.ShouldShowMotionVignette(false, true, true, false, false), "Desktop remains unaffected");
            Check(!FLHViewer.ShouldShowMotionVignette(true, true, false, false, false), "Pause clears edges");
            Check(!FLHViewer.ShouldShowMotionVignette(true, true, true, true, false), "Preparing/seeking clears edges");
            Check(!FLHViewer.ShouldShowMotionVignette(true, true, true, false, true), "Menu clears edges");
            var shader = Resources.Load<Shader>("FLHComfortVignette");
            Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Comfort shader imports and compiles");
            Debug.Log("FLH_JOYSTICK_TEST_OK: 30-degree snap yaw, release latch, no artificial pitch, menu/loading blocks and motion comfort gating passed. Physical headset test still required.");
        }

        static void Check(bool passed, string test)
        {
            if (!passed) throw new Exception("Right joystick validation failed: " + test);
        }
    }
}
