using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace StationInvaders.Chemistry
{
    /// <summary>
    /// Automatic check of the chemistry test scene, enabled only by -chemistryCheck.
    /// 1. before coffee: volume 1, speed multiplier 1, door locked;
    /// 2. absorbing coffee: volume grows and speed boost starts;
    /// 3. moving while boosted: coffee puddles are left behind and readable through CoffeePuddleRegistry;
    /// 4. standing in a puddle drains the boost faster than standing outside;
    /// 5. on Prop_ElecNode the charge accumulates, then touching the lock discharges it and opens the door.
    /// Writes Library/ChemistryCheck/chemistry-check-report.txt and quits with 0 (pass) or 3 (fail).
    /// </summary>
    public class ChemistryCheck : MonoBehaviour
    {
        public GlueChemistry chemistry;
        public LockedDoor door;
        public CoffeeSource coffee;
        public ElecNode node;
        public Camera captureCamera;

        readonly List<string> failures = new List<string>();
        readonly List<string> log = new List<string>();
        string outDir;
        ChemistryTestGlueDriver driver;

        static bool Requested()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "-chemistryCheck") return true;
            return false;
        }

        void Start()
        {
            if (!Requested()) { enabled = false; return; }
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "ChemistryCheck"));
            Directory.CreateDirectory(outDir);
            driver = GetComponent<ChemistryTestGlueDriver>();
            if (driver != null) driver.paused = true;
            StartCoroutine(Run());
        }

        void Check(bool ok, string what)
        {
            log.Add((ok ? "OK    " : "ECHEC ") + what);
            if (!ok) failures.Add(what);
            Debug.Log("[ChemistryCheck] " + (ok ? "OK " : "FAIL ") + what);
        }

        static string F(float v) { return v.ToString("0.000", CultureInfo.InvariantCulture); }

        IEnumerator MoveTo(Vector3 target, float speed, float timeout)
        {
            float t = 0f;
            while (t < timeout)
            {
                Vector3 p = transform.position;
                transform.position = Vector3.MoveTowards(p, target, speed * Time.deltaTime);
                if ((transform.position - target).sqrMagnitude < 0.0000004f) yield break;
                t += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator Run()
        {
            yield return null;
            if (chemistry == null || door == null || coffee == null || node == null)
            {
                Finish("Missing references.");
                yield break;
            }

            // 1. initial state
            Check(Mathf.Abs(chemistry.VolumeScale - 1f) < 0.01f, "avant cafe : volume " + F(chemistry.VolumeScale));
            Check(Mathf.Abs(chemistry.SpeedMultiplier - 1f) < 0.01f, "avant cafe : multiplicateur de vitesse " + F(chemistry.SpeedMultiplier));
            Check(door.IsLocked && !door.IsOpen, "porte verrouillee au depart");
            Check(CoffeePuddleRegistry.Count == 0, "aucune flaque au depart (" + CoffeePuddleRegistry.Count + ")");

            // 2. coffee
            Vector3 drop = coffee.SurfacePoint;
            Vector3 approach = new Vector3(drop.x, transform.position.y, drop.z);
            yield return MoveTo(approach, 0.25f, 8f);
            float wait = 0f;
            while (chemistry.Coffee01 < 0.5f && wait < 4f) { wait += Time.deltaTime; yield return null; }
            yield return null;
            Check(coffee.AbsorbCount > 0, "cafe absorbe (absorptions : " + coffee.AbsorbCount + ")");
            Check(chemistry.VolumeScale > 1.10f, "volume accru apres cafe : " + F(chemistry.VolumeScale));
            Check(chemistry.SpeedMultiplier > 1.30f, "boost de vitesse apres cafe : " + F(chemistry.SpeedMultiplier));
            Shot("01-apres-cafe");

            // 3. puddles left behind while moving (short trip so the boost is still measurable afterwards)
            Vector3 lane = new Vector3(transform.position.x, transform.position.y, -0.18f);
            yield return MoveTo(lane, 0.3f, 4f);
            Vector3 end = new Vector3(-0.10f, transform.position.y, -0.18f);
            yield return MoveTo(end, 0.22f, 8f);
            yield return null;
            log.Add("info  boost apres le trajet : " + F(chemistry.Boost01) + ", coffee " + F(chemistry.Coffee01));
            int puddles = CoffeePuddleRegistry.Count;
            Check(puddles >= 2, "flaques laissees derriere la glue : " + puddles);
            Check(puddles <= 6, "au plus 6 flaques (budget) : " + puddles);
            bool readable = true;
            foreach (var p in CoffeePuddleRegistry.ActivePuddles)
            {
                if (p == null || p.Radius <= 0f) readable = false;
            }
            Check(readable && puddles > 0, "flaques lisibles via ICoffeePuddle / CoffeePuddleRegistry");
            Shot("02-flaques");

            // 4. puddles drain the boost
            // Move to a spot outside any puddle, measure boost loss over 1 s.
            Vector3 outside = FindOutsideSpot();
            transform.position = outside; // teleport: walking there would leave new puddles on the way and at the stop
            yield return new WaitForSeconds(0.1f);
            bool outsideInside = chemistry.InsidePuddle;
            log.Add("info  glue " + transform.position.ToString("F3") + " cible hors flaque " + outside.ToString("F3") + " boost " + F(chemistry.Boost01));
            foreach (var pp in CoffeePuddleRegistry.ActivePuddles)
                log.Add("info  flaque " + pp.Position.ToString("F3") + " r=" + F(pp.Radius) + " n=" + pp.SurfaceNormal.ToString("F2") + " contient=" + pp.Contains(chemistry.BodyPoint));
            float b0 = chemistry.Boost01;
            yield return new WaitForSeconds(1f);
            float outsideLoss = b0 - chemistry.Boost01;

            var nearest = CoffeePuddleRegistry.FindNearest(transform.position);
            if (nearest != null)
            {
                Vector3 onPuddle = new Vector3(nearest.Position.x, transform.position.y, nearest.Position.z);
                transform.position = onPuddle;
            }
            yield return new WaitForSeconds(0.05f);
            bool inPuddle = chemistry.InsidePuddle;
            float b1 = chemistry.Boost01;
            float drainedBefore = chemistry.BoostDrainedByPuddles;
            yield return new WaitForSeconds(1f);
            float insideLoss = b1 - chemistry.Boost01;
            float drained = chemistry.BoostDrainedByPuddles - drainedBefore;

            Check(!outsideInside, "point de mesure hors flaque");
            Check(inPuddle, "glue dans une flaque pour la mesure de drainage");
            Check(insideLoss > outsideLoss + 0.08f, "la flaque reduit le boost : perte en 1 s hors flaque " + F(outsideLoss) + ", dans la flaque " + F(insideLoss));
            Check(drained > 0.1f, "boost draine par les flaques : " + F(drained));
            log.Add("info  boost avant mesure hors flaque " + F(b0) + ", avant mesure dans la flaque " + F(b1));
            Shot("03-drainage");

            // 5. charge then discharge
            Check(door.IsLocked, "porte encore verrouillee avant la charge");
            Vector3 nodePoint = node.ContactPoint;
            Vector3 atNode = new Vector3(nodePoint.x, transform.position.y, nodePoint.z - 0.01f);
            yield return MoveTo(atNode, 0.35f, 8f);
            float chargeWait = 0f;
            while (chemistry.Charge01 < 0.95f && chargeWait < 6f) { chargeWait += Time.deltaTime; yield return null; }
            Check(chemistry.Charge01 >= 0.9f, "charge accumulee sur Prop_ElecNode : " + F(chemistry.Charge01));
            Check(door.IsLocked, "porte toujours verrouillee pendant la charge");
            Shot("04-charge");

            var receiver = door.doorLock;
            Vector3 lockPoint = receiver != null ? receiver.ContactPoint : door.transform.position;
            Vector3 atLock = new Vector3(lockPoint.x, transform.position.y, lockPoint.z - 0.01f);
            int dischargesBefore = chemistry.DischargeCount;
            yield return MoveTo(atLock, 0.35f, 8f);
            float openWait = 0f;
            while (door.IsLocked && openWait < 3f) { openWait += Time.deltaTime; yield return null; }
            Check(chemistry.DischargeCount > dischargesBefore, "charge dechargee dans la serrure (decharges : " + chemistry.DischargeCount + ")");
            Check(!door.IsLocked, "la decharge deverrouille la porte");
            float slideWait = 0f;
            while (!door.IsOpen && slideWait < 4f) { slideWait += Time.deltaTime; yield return null; }
            Check(door.IsOpen, "la porte de test est ouverte");
            Check(chemistry.Charge01 < 0.05f, "condensateur vide apres decharge : " + F(chemistry.Charge01));
            Shot("05-porte-ouverte");

            Finish(null);
        }

        Vector3 FindOutsideSpot()
        {
            Vector3 y = transform.position;
            for (int i = 0; i < 40; i++)
            {
                Vector3 c = new Vector3(-1.0f + i * 0.055f, y.y, 0.48f);
                if (!CoffeePuddleRegistry.IsInsideAnyPuddle(c)) return c;
            }
            return new Vector3(transform.position.x, y.y, 0.52f);
        }

        void Shot(string name)
        {
            if (captureCamera == null) return;
            try
            {
                int w = 960, h = 540;
                var rt = new RenderTexture(w, h, 24);
                var prev = captureCamera.targetTexture;
                captureCamera.targetTexture = rt;
                captureCamera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                captureCamera.targetTexture = prev;
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                Destroy(rt);
                Destroy(tex);
            }
            catch (Exception e) { log.Add("capture " + name + " : " + e.Message); }
        }

        void Finish(string fatal)
        {
            if (fatal != null) { failures.Add(fatal); log.Add("ECHEC " + fatal); }
            log.Add(failures.Count == 0 ? "RESULTAT : PASS" : "RESULTAT : FAIL (" + failures.Count + ")");
            File.WriteAllLines(Path.Combine(outDir, "chemistry-check-report.txt"), log);
            Debug.Log("[ChemistryCheck] " + log[log.Count - 1]);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures.Count == 0 ? 0 : 3);
#endif
        }
    }
}
