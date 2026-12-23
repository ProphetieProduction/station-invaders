using UnityEngine;

namespace StationInvaders.UI
{
    /// <summary>Without a headset (editor, desktop), put the camera at standing eye height; with a headset the tracked pose drives it.</summary>
    public class DesktopEyeHeight : MonoBehaviour
    {
        public float eyeHeight = 1.6f;

        void LateUpdate()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            var p = transform.localPosition;
            if (!Mathf.Approximately(p.y, eyeHeight)) transform.localPosition = new Vector3(p.x, eyeHeight, p.z);
        }
    }
}