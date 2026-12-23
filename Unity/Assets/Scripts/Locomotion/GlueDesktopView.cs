using UnityEngine;

namespace StationInvaders.Locomotion
{
    /// <summary>
    /// Keyboard/mouse fallback: when no XR display runs (Unity editor, desktop), put the camera at the glue's eyes.
    /// With a headset the tracked pose drives the camera instead.
    /// </summary>
    public class GlueDesktopView : MonoBehaviour
    {
        public Camera viewCamera;
        public Transform cameraOffset;
        float pitch;
        public float mouseSensitivity = 0.12f;

        void LateUpdate()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                pitch -= mouse.delta.ReadValue().y * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, -80f, 80f);
            }
            if (cameraOffset != null)
            {
                cameraOffset.localPosition = Vector3.zero;
                cameraOffset.localRotation = Quaternion.identity;
            }
            viewCamera.transform.localPosition = Vector3.zero;
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
