using UnityEngine;
using UnityEngine.UI;

namespace StationInvaders.UI
{
    /// <summary>Black fade for stereo VR: a world-space canvas parented to the camera, just beyond the near clip.</summary>
    public class VrFade : MonoBehaviour
    {
        public CanvasGroup group;
        public Image image;

        public float Alpha
        {
            get { return group != null ? group.alpha : 0f; }
            set { if (group != null) group.alpha = value; }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (transform.parent != cam.transform) transform.SetParent(cam.transform, false);
            float d = Mathf.Max(cam.nearClipPlane * 2f, 0.012f);
            transform.localPosition = new Vector3(0f, 0f, d);
            transform.localRotation = Quaternion.identity;
            float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.6f;
            var rt = transform as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(1000f, 1000f);
                rt.localScale = Vector3.one * (h / 1000f) * 2f;
            }
        }
    }
}
