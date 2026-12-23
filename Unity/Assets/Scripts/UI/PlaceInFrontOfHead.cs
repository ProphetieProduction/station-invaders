using System.Collections;
using UnityEngine;

namespace StationInvaders.UI
{
    /// <summary>Keeps a world-space panel in front of the player's head once, at start, at a comfortable distance.</summary>
    public class PlaceInFrontOfHead : MonoBehaviour
    {
        public Transform head;
        public float distance = 2.2f;
        public float verticalOffset = -0.15f;
        public bool followWhileTurning = false;

        IEnumerator Start()
        {
            // Wait a few frames so the tracked pose is valid.
            for (int i = 0; i < 3; i++) yield return null;
            Place();
        }

        public void Place()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            Vector3 f = head.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.001f) f = Vector3.forward;
            f.Normalize();
            Vector3 p = head.position + f * distance + Vector3.up * verticalOffset;
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        }
    }
}
