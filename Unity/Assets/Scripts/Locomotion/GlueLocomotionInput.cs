using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;

namespace StationInvaders.Locomotion
{
    /// <summary>
    /// Reads the glue's locomotion controls from the PICO controllers (Input System XR layouts)
    /// and, when no headset/controller is active, from a keyboard + mouse fallback.
    /// Produces a small intent struct consumed by <see cref="GlueSurfaceLocomotion"/>.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GlueLocomotionInput : MonoBehaviour
    {
        [Header("Emulator / desktop fallback")]
        [Tooltip("Use keyboard and mouse when no XR controller is active (PICO emulator without controllers, Unity editor).")]
        public bool keyboardFallback = true;
        [Tooltip("Degrees of view rotation per mouse pixel (desktop fallback only, applied to the glue heading, never as a sudden jump).")]
        public float mouseSensitivity = 0.12f;

        [Header("Throw")]
        [Tooltip("Seconds the throw button must be held to reach the strongest throw.")]
        public float fullChargeSeconds = 1.2f;

        public struct Intent
        {
            public Vector2 move;          // crawl on the surface (x = right, y = forward)
            public float turn;            // -1..1 smooth/snap turn request
            public bool snapLeft;         // discrete snap requests (keyboard / stick flick)
            public bool snapRight;
            public bool throwHeld;        // charging
            public bool throwReleased;    // released this frame
            public float throwCharge01;   // 0..1 at release
            public Vector3 aimDirection;  // world direction to throw (zero = use view forward)
            public bool recenter;
            public bool fromXR;
        }

        public Intent Current { get; private set; }
        public bool XrControllersActive { get; private set; }

        InputAction leftStick, rightStick, rightTrigger, leftTrigger, rightGrip;
        InputAction rightAimRotation, rightAimPosition;
        float chargeTime;
        bool wasHeld;
        bool snapArmed = true;
        float desktopYaw;
        Camera cam;

        void Awake()
        {
            leftStick = new InputAction("GlueMove", InputActionType.Value, "<XRController>{LeftHand}/primary2DAxis");
            rightStick = new InputAction("GlueTurn", InputActionType.Value, "<XRController>{RightHand}/primary2DAxis");
            rightTrigger = new InputAction("GlueThrow", InputActionType.Value, "<XRController>{RightHand}/trigger");
            leftTrigger = new InputAction("GlueThrowLeft", InputActionType.Value, "<XRController>{LeftHand}/trigger");
            rightGrip = new InputAction("GlueRecenter", InputActionType.Button, "<XRController>{RightHand}/gripPressed");
            rightAimRotation = new InputAction("GlueAimRot", InputActionType.Value, "<XRController>{RightHand}/deviceRotation");
            rightAimPosition = new InputAction("GlueAimPos", InputActionType.Value, "<XRController>{RightHand}/devicePosition");
        }

        void OnEnable()
        {
            leftStick.Enable(); rightStick.Enable(); rightTrigger.Enable(); leftTrigger.Enable();
            rightGrip.Enable(); rightAimRotation.Enable(); rightAimPosition.Enable();
        }

        void OnDisable()
        {
            leftStick.Disable(); rightStick.Disable(); rightTrigger.Disable(); leftTrigger.Disable();
            rightGrip.Disable(); rightAimRotation.Disable(); rightAimPosition.Disable();
        }

        void OnDestroy()
        {
            leftStick.Dispose(); rightStick.Dispose(); rightTrigger.Dispose(); leftTrigger.Dispose();
            rightGrip.Dispose(); rightAimRotation.Dispose(); rightAimPosition.Dispose();
        }

        static bool ControllerTracked(InputAction stick)
        {
            var c = stick.activeControl;
            if (c == null || c.device == null) return false;
            if (c.device is UnityEngine.InputSystem.XR.XRController) return true;
            foreach (var u in c.device.usages)
                if (u == UnityEngine.InputSystem.CommonUsages.LeftHand || u == UnityEngine.InputSystem.CommonUsages.RightHand) return true;
            return false;
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            bool xr = XRSettings.isDeviceActive && (ControllerTracked(leftStick) || ControllerTracked(rightStick) || rightTrigger.activeControl != null);
            XrControllersActive = xr;

            var it = new Intent { fromXR = xr };
            bool held = false;

            if (xr)
            {
                it.move = Vector2.ClampMagnitude(leftStick.ReadValue<Vector2>(), 1f);
                Vector2 rs = rightStick.ReadValue<Vector2>();
                // Stick flick = snap turn request; re-arm when the stick returns to centre.
                if (snapArmed && Mathf.Abs(rs.x) > 0.7f)
                {
                    if (rs.x > 0) it.snapRight = true; else it.snapLeft = true;
                    snapArmed = false;
                }
                if (Mathf.Abs(rs.x) < 0.3f) snapArmed = true;
                it.turn = Mathf.Abs(rs.x) > 0.2f ? rs.x : 0f;

                float trig = Mathf.Max(rightTrigger.ReadValue<float>(), leftTrigger.ReadValue<float>());
                held = trig > 0.6f || rightGrip.IsPressed();

                Quaternion aimRot = rightAimRotation.ReadValue<Quaternion>();
                if (aimRot != Quaternion.identity || rightAimPosition.ReadValue<Vector3>() != Vector3.zero)
                {
                    Vector3 dir = aimRot * Vector3.forward;
                    Transform origin = transform; // controller pose is in tracking space == XR Origin space
                    var xrOrigin = GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
                    if (xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null) origin = xrOrigin.CameraFloorOffsetObject.transform;
                    it.aimDirection = origin.TransformDirection(dir);
                }
                it.recenter = false;
            }

            if (!xr && keyboardFallback)
            {
                var kb = Keyboard.current;
                var mouse = Mouse.current;
                if (kb != null)
                {
                    Vector2 m = Vector2.zero;
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) m.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) m.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) m.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) m.x -= 1f;
                    it.move = Vector2.ClampMagnitude(m, 1f);
                    it.snapLeft = kb.qKey.wasPressedThisFrame;
                    it.snapRight = kb.eKey.wasPressedThisFrame;
                    held = kb.spaceKey.isPressed;
                    it.recenter = kb.rKey.wasPressedThisFrame;
                }
                if (mouse != null)
                {
                    if (mouse.rightButton.isPressed)
                    {
                        float dx = mouse.delta.ReadValue().x * mouseSensitivity;
                        desktopYaw += dx;
                    }
                    if (mouse.leftButton.isPressed) held = true;
                    it.throwReleased = false;
                }
                // Desktop aim = view direction.
                if (cam != null) it.aimDirection = cam.transform.forward;
                it.turn = desktopYaw; // consumed below as a smooth delta in degrees
            }

            // Charge tracking (shared).
            if (held) chargeTime += Time.deltaTime;
            it.throwHeld = held;
            bool released = wasHeld && !held;
            it.throwReleased = released;
            it.throwCharge01 = Mathf.Clamp01(chargeTime / Mathf.Max(0.05f, fullChargeSeconds));
            if (released || !held && !wasHeld) { if (released) chargeTime = 0f; }
            if (!held && !released) chargeTime = 0f;
            wasHeld = held;

            if (overrideIntent.HasValue)
            {
                it = overrideIntent.Value;
                overrideIntent = null;
            }

            Current = it;
        }

        Intent? overrideIntent;
        /// <summary>Used by the automated self-test to drive the glue without devices.</summary>
        public void InjectForTest(Intent intent) { overrideIntent = intent; }

        /// <summary>Desktop mouse yaw accumulated since last read (degrees); consumed by the locomotion.</summary>
        public float ConsumeDesktopYaw()
        {
            float y = desktopYaw;
            desktopYaw = 0f;
            return y;
        }
    }
}
