using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Chemistry of the 6 cm glue (T-000820): coffee and electric charge.
    ///
    /// Coffee (level design v3, section 9.5): absorbing coffee grows the glue slightly (+20 %) and gives a
    /// speed boost (about x1.5 for about 15 s). While boosted, the glue leaves coffee puddles behind it.
    /// Crossing a puddle drains the boost. The puddles are published through <see cref="CoffeePuddleRegistry"/>.
    ///
    /// Electricity (section 9.6): on a Prop_ElecNode the glue charges like a small capacitor. The charge
    /// leaks slowly (limited in time). Touching a receiver (door lock, access panel) discharges it:
    /// a full enough discharge opens the access or short-circuits the target.
    ///
    /// Speed: <see cref="SpeedMultiplier"/> is the value other systems read. When the locomotion of T-000817
    /// (GlueSurfaceLocomotion, public field speedMultiplier) is on the same object, it is driven from here
    /// without editing that task's files. If another system also writes speedMultiplier, they must be combined
    /// at assembly time (T-000825).
    /// </summary>
    public class GlueChemistry : MonoBehaviour
    {
        [Header("Body")]
        [Tooltip("Visual root scaled by the coffee volume. Defaults to the first child, else this transform.")]
        public Transform visualRoot;
        [Tooltip("Centre of the glue body used for contact tests. Defaults to this transform.")]
        public Transform bodyPoint;
        [Tooltip("Approximate body radius (m).")]
        public float bodyRadius = 0.03f;

        [Header("Coffee (level design 9.5)")]
        [Tooltip("Linear size multiplier after absorbing coffee. +20 %.")]
        public float coffeeVolumeScale = 1.20f;
        [Tooltip("Speed multiplier at full boost. About x1.5.")]
        public float coffeeBoostMultiplier = 1.5f;
        [Tooltip("Seconds for a full boost to fade on its own, without puddles.")]
        public float boostDurationSeconds = 15f;
        [Tooltip("Seconds for the extra volume to fade back to normal.")]
        public float volumeDurationSeconds = 30f;
        [Tooltip("Boost drained per second while the glue is inside a coffee puddle.")]
        public float puddleDrainPerSecond = 0.45f;

        [Header("Puddles")]
        [Tooltip("Maximum travel per frame before the trail breaks, in scene units.")]
        public float maxTrailStep = .30f;
        [Tooltip("Distance (m) travelled between two puddles.")]
        public float puddleSpacing = 0.14f;
        [Tooltip("Radius (m) of a new puddle.")]
        public float puddleRadius = 0.05f;
        [Tooltip("Seconds before a puddle dries out.")]
        public float puddleLifetimeSeconds = 90f;
        [Tooltip("Maximum puddles alive at once (PICO budget: 6).")]
        public int maxPuddles = 6;
        public Material puddleMaterial;
        [Tooltip("Boost lost each time a puddle is left behind.")]
        public float puddleDropCost = 0.03f;

        [Header("Electric charge (level design 9.6)")]
        [Tooltip("Seconds of contact with a node to charge from 0 to 1.")]
        public float chargeSeconds = 2.5f;
        [Tooltip("Seconds for a full charge to leak away when not on a node.")]
        public float chargeHoldSeconds = 25f;
        [Tooltip("Minimum charge needed to open an access.")]
        public float dischargeThreshold = 0.6f;

        [Header("Locomotion link")]
        [Tooltip("Drive GlueSurfaceLocomotion.speedMultiplier when that component is present.")]
        public bool driveLocomotion = true;

        public float Coffee01 { get; private set; }
        public float Boost01 { get; private set; }
        public float VolumeScale { get; private set; }
        public float SpeedMultiplier { get; private set; }
        public float Charge01 { get; private set; }
        public bool IsCharging { get; private set; }
        public bool IsBoosted { get { return Boost01 > 0.001f; } }
        public bool HasCharge { get { return Charge01 >= dischargeThreshold; } }
        public int PuddlesDropped { get; private set; }
        public int DischargeCount { get; private set; }
        public float BoostDrainedByPuddles { get; private set; }
        public bool InsidePuddle { get; private set; }

        public Vector3 BodyPoint { get { return bodyPoint != null ? bodyPoint.position : transform.position; } }

        readonly List<CoffeePuddle> myPuddles = new List<CoffeePuddle>();
        Vector3 lastPuddlePosition;
        bool hasLastPuddle;
        Vector3 lastPosition;
        Vector3 visualBaseScale = Vector3.one;
        bool visualBaseStored;
        float dischargeFlash;

        FieldInfo locoSpeedField;
        Component loco;
        bool locoSearched;
        float locoBase = 1f;
        bool locoBaseStored;

        public event System.Action CoffeeAbsorbed;
        public event System.Action<float> Discharged;

        void Awake()
        {
            if (visualRoot == null && transform.childCount > 0) visualRoot = transform.GetChild(0);
            if (visualRoot == null) visualRoot = transform;
            StoreVisualBase();
            VolumeScale = 1f;
            SpeedMultiplier = 1f;
            lastPosition = BodyPoint;
        }

        void StoreVisualBase()
        {
            if (visualBaseStored || visualRoot == null) return;
            visualBaseScale = visualRoot.localScale;
            visualBaseStored = true;
        }

        /// <summary>Absorb coffee: volume grows and the speed boost starts.</summary>
        public void AbsorbCoffee(float amount = 1f)
        {
            amount = Mathf.Clamp01(amount);
            if (amount <= 0f) return;
            Coffee01 = Mathf.Clamp01(Mathf.Max(Coffee01, amount));
            Boost01 = Mathf.Clamp01(Mathf.Max(Boost01, amount));
            hasLastPuddle = false;
            if (CoffeeAbsorbed != null) CoffeeAbsorbed();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 body = BodyPoint;

            UpdateCoffeeSources();
            UpdatePuddles(body, dt);
            UpdateBoostAndVolume(dt);
            if (!ExternalContacts) UpdateElectric(body, dt);
            ApplyVisuals(dt);
            DriveLocomotion();

            lastPosition = body;
        }

        void UpdateCoffeeSources()
        {
            var sources = FindObjectsByType<CoffeeSource>(FindObjectsSortMode.None);
            for (int i = 0; i < sources.Length; i++)
                sources[i].TryServe(this);
        }

        void UpdatePuddles(Vector3 body, float dt)
        {
            // Leave puddles behind while coffee is still in the glue and it is moving.
            if (Coffee01 > 0.05f)
            {
                if (!hasLastPuddle)
                {
                    lastPuddlePosition = body;
                    hasLastPuddle = true;
                }
                else if (Vector3.Distance(body, lastPosition) > maxTrailStep)
                {
                    // Teleport or respawn: no puddle trail across the jump.
                    lastPuddlePosition = body;
                }
                else if (Vector3.Distance(body, lastPuddlePosition) >= puddleSpacing)
                {
                    Vector3 move = body - lastPosition;
                    Vector3 behind = move.sqrMagnitude > 0.0000001f ? -move.normalized : -transform.forward;
                    SpawnPuddle(body + behind * (bodyRadius * 0.8f));
                    lastPuddlePosition = body;
                    Boost01 = Mathf.Max(0f, Boost01 - puddleDropCost);
                }
            }

            InsidePuddle = false;
            var puddles = CoffeePuddleRegistry.ActivePuddles;
            for (int i = 0; i < puddles.Count; i++)
            {
                if (puddles[i].Contains(body) || puddles[i].Contains(transform.position))
                {
                    InsidePuddle = true;
                    break;
                }
            }
        }

        void SpawnPuddle(Vector3 near)
        {
            Vector3 normal = Vector3.up;
            Vector3 point = near;
            RaycastHit hit;
            if (Physics.Raycast(near + Vector3.up * 0.05f, Vector3.down, out hit, 0.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                normal = hit.normal;
            }
            else
            {
                point = new Vector3(near.x, near.y - bodyRadius, near.z);
            }

            // Budget: at most maxPuddles alive; recycle the oldest.
            myPuddles.RemoveAll(p => p == null);
            int alive = CoffeePuddleRegistry.Count;
            if (alive >= Mathf.Max(1, maxPuddles))
            {
                var oldest = OldestAlive();
                if (oldest != null) oldest.Clean();
            }

            var go = new GameObject("Prop_CoffeePuddle");
            go.transform.position = point + normal * 0.0008f;
            var puddle = go.AddComponent<CoffeePuddle>();

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Visual";
            var col = disc.GetComponent<Collider>();
            if (col != null) Destroy(col);
            disc.transform.SetParent(go.transform, false);
            disc.transform.localPosition = Vector3.zero;
            disc.transform.localScale = new Vector3(puddleRadius * 2f, 0.0015f, puddleRadius * 2f);
            var rend = disc.GetComponent<Renderer>();
            if (rend != null)
            {
                if (puddleMaterial != null) rend.sharedMaterial = puddleMaterial;
                else
                {
                    var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    var brown = new Color(0.36f, 0.22f, 0.12f);
                    m.color = brown;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", brown);
                    rend.sharedMaterial = m;
                }
            }

            puddle.Init(normal, puddleRadius, puddleLifetimeSeconds, this, disc.transform);
            myPuddles.Add(puddle);
            PuddlesDropped++;
        }

        CoffeePuddle OldestAlive()
        {
            for (int i = 0; i < myPuddles.Count; i++)
                if (myPuddles[i] != null && myPuddles[i].IsActive) return myPuddles[i];
            var all = CoffeePuddleRegistry.ActivePuddles;
            for (int i = 0; i < all.Count; i++)
            {
                var cp = all[i] as CoffeePuddle;
                if (cp != null) return cp;
            }
            return null;
        }

        void UpdateBoostAndVolume(float dt)
        {
            if (Boost01 > 0f)
            {
                float decay = boostDurationSeconds > 0f ? dt / boostDurationSeconds : 1f;
                Boost01 = Mathf.Max(0f, Boost01 - decay);
                if (InsidePuddle)
                {
                    float drain = puddleDrainPerSecond * dt;
                    float before = Boost01;
                    Boost01 = Mathf.Max(0f, Boost01 - drain);
                    BoostDrainedByPuddles += before - Boost01;
                }
            }

            if (Coffee01 > 0f)
            {
                float decay = volumeDurationSeconds > 0f ? dt / volumeDurationSeconds : 1f;
                Coffee01 = Mathf.Max(0f, Coffee01 - decay);
            }

            SpeedMultiplier = 1f + (coffeeBoostMultiplier - 1f) * Boost01;
            VolumeScale = 1f + (coffeeVolumeScale - 1f) * Coffee01;
        }

        void UpdateElectric(Vector3 body, float dt)
        {
            IsCharging = false;
            var nodes = FindObjectsByType<ElecNode>(FindObjectsSortMode.None);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].IsInReach(body))
                {
                    IsCharging = true;
                    break;
                }
            }

            AdvanceCharge(IsCharging, dt);
            CheckReceivers(body);
        }

        // Transform-driven worlds supply their own contacts and simulation clock.
        public bool ExternalContacts { get; set; }

        public void RestoreCharge(float amount)
        {
            Charge01 = Mathf.Clamp01(amount);
            dischargeFlash = 0;
            IsCharging = false;
        }

        public void AdvanceCharge(bool contact, float dt)
        {
            IsCharging = contact;
            if (IsCharging)
            {
                float rate = chargeSeconds > 0f ? dt / chargeSeconds : 1f;
                Charge01 = Mathf.Clamp01(Charge01 + rate);
            }
            else if (Charge01 > 0f)
            {
                float leak = chargeHoldSeconds > 0f ? dt / chargeHoldSeconds : 0f;
                Charge01 = Mathf.Max(0f, Charge01 - leak);
            }
        }

        void CheckReceivers(Vector3 body)
        {
            // Touching a receiver discharges the capacitor into it.
            if (Charge01 > 0.001f)
            {
                var receivers = FindObjectsByType<ChargeReceiver>(FindObjectsSortMode.None);
                for (int i = 0; i < receivers.Length; i++)
                {
                    if (receivers[i].IsInReach(body))
                    {
                        DischargeInto(receivers[i]);
                        break;
                    }
                }
            }
        }

        /// <summary>Discharge into the nearest receiver in reach. Returns true if a receiver was reached.</summary>
        public bool TryDischarge()
        {
            var receivers = FindObjectsByType<ChargeReceiver>(FindObjectsSortMode.None);
            ChargeReceiver best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < receivers.Length; i++)
            {
                float d = Vector3.Distance(BodyPoint, receivers[i].ContactPoint);
                if (d < bestDist) { bestDist = d; best = receivers[i]; }
            }
            if (best == null || !best.IsInReach(BodyPoint)) return false;
            return DischargeInto(best);
        }

        bool DischargeInto(ChargeReceiver receiver)
        {
            if (receiver == null || Charge01 <= 0.001f) return false;
            DrainCharge(receiver);
            return true;
        }

        public float DrainCharge(ChargeReceiver receiver = null)
        {
            if (Charge01 <= 0f) return 0f;
            float given = Charge01;
            Charge01 = 0f;
            DischargeCount++;
            dischargeFlash = 0.4f;
            if (receiver != null) receiver.ReceiveDischarge(given, this);
            if (Discharged != null) Discharged(given);
            return given;
        }

        void ApplyVisuals(float dt)
        {
            StoreVisualBase();
            if (visualRoot != null)
                visualRoot.localScale = visualBaseScale * VolumeScale;

            if (dischargeFlash > 0f) dischargeFlash -= dt;
        }

        /// <summary>Crackle strength for a visual effect: charge, with a flash on discharge.</summary>
        public float Crackle01 { get { return Mathf.Clamp01(Mathf.Max(Charge01, dischargeFlash > 0f ? 1f : 0f)); } }

        void DriveLocomotion()
        {
            if (!driveLocomotion) return;
            if (!locoSearched)
            {
                locoSearched = true;
                var behaviours = GetComponents<MonoBehaviour>();
                for (int i = 0; i < behaviours.Length; i++)
                {
                    if (behaviours[i] == null) continue;
                    if (behaviours[i].GetType().Name == "GlueSurfaceLocomotion")
                    {
                        loco = behaviours[i];
                        locoSpeedField = loco.GetType().GetField("speedMultiplier", BindingFlags.Public | BindingFlags.Instance);
                        break;
                    }
                }
            }
            if (loco == null || locoSpeedField == null || locoSpeedField.FieldType != typeof(float)) return;
            if (!locoBaseStored)
            {
                locoBase = (float)locoSpeedField.GetValue(loco);
                if (locoBase <= 0f) locoBase = 1f;
                locoBaseStored = true;
            }
            // Only override while boosted, so another system can own the multiplier otherwise.
            if (IsBoosted) locoSpeedField.SetValue(loco, locoBase * SpeedMultiplier);
            else if (Boost01 <= 0f && Coffee01 <= 0f) { /* leave locomotion alone */ }
        }
    }
}
