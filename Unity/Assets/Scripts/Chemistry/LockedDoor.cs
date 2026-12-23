using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Locked access (test door). Its lock is a <see cref="ChargeReceiver"/>: a sufficient discharge
    /// from the glue unlocks it and the panel slides open.
    /// </summary>
    public class LockedDoor : MonoBehaviour
    {
        public ChargeReceiver doorLock;
        [Tooltip("Panel that slides. Defaults to this transform.")]
        public Transform panel;
        [Tooltip("Local slide when open (m).")]
        public Vector3 openOffset = new Vector3(0f, 0.35f, 0f);
        public float openSpeed = 0.25f;
        public Renderer statusLight;
        public Material lockedMaterial;
        public Material openMaterial;

        public bool IsLocked { get; private set; }
        public bool IsOpen { get; private set; }

        Vector3 closedLocal;
        Collider[] blockers;

        void Awake()
        {
            if (panel == null) panel = transform;
            closedLocal = panel.localPosition;
            blockers = panel.GetComponentsInChildren<Collider>();
            IsLocked = true;
            IsOpen = false;
            if (doorLock == null) doorLock = GetComponentInChildren<ChargeReceiver>();
            if (doorLock != null) doorLock.Triggered += OnUnlocked;
            ApplyLight();
        }

        void OnDestroy()
        {
            if (doorLock != null) doorLock.Triggered -= OnUnlocked;
        }

        void OnUnlocked(float charge)
        {
            Unlock();
        }

        public void Unlock()
        {
            if (!IsLocked) return;
            IsLocked = false;
            if (blockers != null)
                foreach (var c in blockers) if (c != null) c.enabled = false;
            ApplyLight();
        }

        public void Lock()
        {
            IsLocked = true;
            IsOpen = false;
            panel.localPosition = closedLocal;
            if (blockers != null)
                foreach (var c in blockers) if (c != null) c.enabled = true;
            ApplyLight();
        }

        void Update()
        {
            if (IsLocked || panel == null) return;
            Vector3 target = closedLocal + openOffset;
            panel.localPosition = Vector3.MoveTowards(panel.localPosition, target, openSpeed * Time.deltaTime);
            if ((panel.localPosition - target).sqrMagnitude < 0.0000001f) IsOpen = true;
        }

        void ApplyLight()
        {
            if (statusLight == null) return;
            var m = IsLocked ? lockedMaterial : openMaterial;
            if (m != null) statusLight.sharedMaterial = m;
        }
    }
}
