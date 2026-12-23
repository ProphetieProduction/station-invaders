using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using StationInvaders.Chemistry;

namespace StationInvaders.CleanerBot
{
    /// <summary>
    /// Automatic check of the cleaner robot test scene, enabled only by -cleanerBotCheck (T-000821).
    /// 1. patrol: the robot visits floor waypoints, climbs the back wall, drives along it and comes back down;
    /// 2. coffee puddle: a puddle appears, the robot leaves its round, reaches it, sucks it up and resumes;
    /// 3. glue escape: the glue is noticed, the robot warns, the glue crawls out of the cone and escapes;
    /// 4. glue caught: a glue that stays still is sucked, caught, spat further away, then the robot resumes;
    /// 5. flattened glue slips out of the suction;
    /// 6. short-circuit: the robot stops for a few seconds, then resumes.
    /// Writes Library/CleanerBotCheck/cleanerbot-check-report.txt and screenshots, quits with 0 (pass) or 3 (fail).
    /// </summary>
    public class CleanerBotCheck : MonoBehaviour
    {
        public CleanerBot bot;
        public CleanerBotGlueTarget glue;
        public Camera captureCamera;
        public Material coffeeMaterial;

        readonly List<string> failures = new List<string>();
        readonly List<string> log = new List<string>();
        readonly List<string> transitions = new List<string>();
        string outDir;
        int shot;

        static bool Requested()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "-cleanerBotCheck") return true;
            return false;
        }

        void Start()
        {
            if (!Requested()) { enabled = false; return; }
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "CleanerBotCheck"));
            Directory.CreateDirectory(outDir);
            StartCoroutine(Run());
        }

        void Check(bool ok, string what)
        {
            log.Add((ok ? "OK    " : "ECHEC ") + what);
            if (!ok) failures.Add(what);
            Debug.Log("[CleanerBotCheck] " + (ok ? "OK " : "FAIL ") + what);
        }

        static string F(float v) { return v.ToString("0.000", CultureInfo.InvariantCulture); }

        IEnumerator WaitFor(Func<bool> cond, float timeout)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator WaitSeconds(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.deltaTime; yield return null; }
        }

        CoffeePuddle SpawnPuddle(Vector3 pos, Vector3 normal)
        {
            var go = new GameObject("Prop_CoffeePuddle");
            go.transform.position = pos + normal * 0.0008f;
            var puddle = go.AddComponent<CoffeePuddle>();
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Visual";
            var col = disc.GetComponent<Collider>();
            if (col != null) Destroy(col);
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(0.1f, 0.0015f, 0.1f);
            if (coffeeMaterial != null) disc.GetComponent<Renderer>().sharedMaterial = coffeeMaterial;
            puddle.Init(normal, 0.05f, 0f, null, disc.transform);
            return puddle;
        }

        void PlaceGlue(Vector3 surfacePoint, Vector3 normal)
        {
            glue.autoEscape = false;
            glue.flattened = false;
            glue.hidden = false;
            glue.camouflaged = false;
            glue.gameObject.SetActive(true);
            glue.transform.position = surfacePoint + normal * 0.025f;
        }

        IEnumerator Run()
        {
            yield return null;
            if (bot == null || glue == null)
            {
                Finish("Missing references.");
                yield break;
            }
            bot.StateChanged += (a, b) => transitions.Add(Time.time.ToString("0.00", CultureInfo.InvariantCulture) + " s : " + a + " -> " + b);

            // 1. patrol
            Check(bot.State == CleanerBotState.Patrouille, "depart en patrouille (" + bot.State + ")");
            Vector3 start = bot.transform.position;
            bool onWall = false, backOnFloor = false;
            float maxY = 0f;
            float t = 0f;
            bool shotPatrol = false;
            while (t < 60f)
            {
                t += Time.deltaTime;
                Vector3 n = bot.Motor.SurfaceNormal;
                maxY = Mathf.Max(maxY, bot.transform.position.y);
                if (Vector3.Dot(n, Vector3.back) > 0.9f) onWall = true;
                if (onWall && Vector3.Dot(n, Vector3.up) > 0.9f && bot.WaypointsReached >= 5) backOnFloor = true;
                if (!shotPatrol && t > 3f) { shotPatrol = true; Capture("01-patrouille"); }
                if (onWall && shot == 1) Capture("02-sur-le-mur");
                if (backOnFloor) break;
                yield return null;
            }
            Check(bot.Motor.DistanceTravelled > 1f, "le robot se deplace en patrouille (" + F(bot.Motor.DistanceTravelled) + " m, depart " + start.ToString("F2") + ")");
            Check(bot.WaypointsReached >= 3, "points de ronde atteints : " + bot.WaypointsReached);
            Check(onWall, "monte sur le mur arriere (changements de surface : " + bot.Motor.SurfaceChanges + ", hauteur max " + F(maxY) + " m)");
            Check(backOnFloor, "redescend du mur sur le sol et poursuit la ronde");

            // 2. coffee puddle on the floor, ahead of the robot
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille && Vector3.Dot(bot.Motor.SurfaceNormal, Vector3.up) > 0.9f, 20f);
            Vector3 fwd = bot.Motor.Heading;
            Vector3 puddlePos = bot.transform.position + fwd * 0.8f;
            puddlePos.y = 0f;
            puddlePos.x = Mathf.Clamp(puddlePos.x, -1.8f, 1.8f);
            puddlePos.z = Mathf.Clamp(puddlePos.z, -1.1f, 0.9f);
            var puddle = SpawnPuddle(puddlePos, Vector3.up);
            int cleanedBefore = bot.PuddlesCleaned;
            yield return null;
            Check(CoffeePuddleRegistry.Count >= 1, "flaque de cafe posee, lisible par CoffeePuddleRegistry (" + CoffeePuddleRegistry.Count + ")");
            yield return WaitFor(() => bot.State == CleanerBotState.VersFlaque, 5f);
            Check(bot.HasVisited(CleanerBotState.VersFlaque), "le robot quitte sa ronde pour la flaque (" + bot.State + ")");
            yield return WaitFor(() => bot.State == CleanerBotState.AspireFlaque, 25f);
            Check(bot.HasVisited(CleanerBotState.AspireFlaque), "le robot rejoint la flaque et l'aspire");
            Capture("03-aspire-flaque");
            yield return WaitFor(() => bot.PuddlesCleaned > cleanedBefore, 6f);
            Check(bot.PuddlesCleaned > cleanedBefore && CoffeePuddleRegistry.Count == 0, "flaque nettoyee (nettoyees : " + bot.PuddlesCleaned + ", restantes : " + CoffeePuddleRegistry.Count + ")");
            int wpBefore = bot.WaypointsReached;
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille, 5f);
            Check(bot.State == CleanerBotState.Patrouille, "apres la flaque, reprise de la ronde (" + bot.State + ")");
            yield return WaitFor(() => bot.WaypointsReached > wpBefore, 15f);
            Check(bot.WaypointsReached > wpBefore, "la ronde continue (points atteints : " + bot.WaypointsReached + ")");

            // 3. glue escape
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille && Vector3.Dot(bot.Motor.SurfaceNormal, Vector3.up) > 0.9f, 20f);
            yield return WaitSeconds(0.2f);
            fwd = bot.Motor.Heading;
            Vector3 gp = bot.transform.position + fwd * 0.75f;
            gp.x = Mathf.Clamp(gp.x, -1.8f, 1.8f);
            gp.z = Mathf.Clamp(gp.z, -1.1f, 0.9f);
            gp.y = 0f;
            PlaceGlue(gp, Vector3.up);
            glue.autoEscape = true;
            int escapesBefore = bot.GlueEscapes;
            int caughtBefore = bot.GlueCaughtCount;
            yield return WaitFor(() => bot.HasVisited(CleanerBotState.VersGlue) && bot.GlueDetections > 0, 6f);
            Check(bot.GlueDetections > 0, "le robot detecte la glue a decouvert (detections : " + bot.GlueDetections + ")");
            yield return WaitFor(() => bot.State == CleanerBotState.PrepareAspiration || bot.State == CleanerBotState.AspireGlue, 20f);
            Check(bot.TelegraphCount > 0, "le robot s'arrete et previent avant d'aspirer (avertissements : " + bot.TelegraphCount + ")");
            Capture("04-glue-detectee");
            yield return WaitFor(() => bot.GlueEscapes > escapesBefore || bot.GlueCaughtCount > caughtBefore, 12f);
            Check(bot.GlueEscapes > escapesBefore && bot.GlueCaughtCount == caughtBefore, "la glue s'echappe de l'aspiration (" + bot.LastEscapeReason + ")");
            glue.autoEscape = false;
            glue.gameObject.SetActive(false);
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille, 6f);
            Check(bot.State == CleanerBotState.Patrouille, "apres l'echappement, reprise de la ronde (" + bot.State + ")");
            yield return WaitSeconds(bot.glueCooldownSeconds);

            // 4. glue caught and spat
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille && Vector3.Dot(bot.Motor.SurfaceNormal, Vector3.up) > 0.9f, 20f);
            fwd = bot.Motor.Heading;
            gp = bot.transform.position + fwd * 0.7f;
            gp.x = Mathf.Clamp(gp.x, -1.8f, 1.8f);
            gp.z = Mathf.Clamp(gp.z, -1.1f, 0.9f);
            gp.y = 0f;
            PlaceGlue(gp, Vector3.up);
            caughtBefore = bot.GlueCaughtCount;
            int telegraphBeforeCatch = bot.TelegraphCount;
            Vector3 glueBefore = glue.Position;
            yield return WaitFor(() => bot.GlueCaughtCount > caughtBefore || bot.State == CleanerBotState.GlueRecrachee, 30f);
            Check(bot.GlueCaughtCount > caughtBefore && bot.GlueCaughtCount - caughtBefore == 1 && bot.TelegraphCount - telegraphBeforeCatch <= 1, "une glue immobile est aspiree et attrapee (prises : " + bot.GlueCaughtCount + ")");
            Capture("05-glue-aspiree");
            yield return WaitFor(() => bot.State != CleanerBotState.GlueRecrachee && bot.HasVisited(CleanerBotState.GlueRecrachee), 5f);
            float moved = Vector3.Distance(glueBefore, glue.Position);
            Check(bot.HasVisited(CleanerBotState.GlueRecrachee) && moved > 0.25f, "la glue est recrachee plus loin (" + F(moved) + " m)");
            glue.gameObject.SetActive(false);
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille, 6f);
            Check(bot.State == CleanerBotState.Patrouille, "apres avoir recrache la glue, reprise de la ronde (" + bot.State + ")");
            yield return WaitSeconds(bot.glueCooldownSeconds);

            // 5. flattened glue slips out
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille && Vector3.Dot(bot.Motor.SurfaceNormal, Vector3.up) > 0.9f, 20f);
            fwd = bot.Motor.Heading;
            gp = bot.transform.position + fwd * 0.7f;
            gp.x = Mathf.Clamp(gp.x, -1.8f, 1.8f);
            gp.z = Mathf.Clamp(gp.z, -1.1f, 0.9f);
            gp.y = 0f;
            PlaceGlue(gp, Vector3.up);
            escapesBefore = bot.GlueEscapes;
            caughtBefore = bot.GlueCaughtCount;
            yield return WaitFor(() => bot.State == CleanerBotState.PrepareAspiration || bot.State == CleanerBotState.AspireGlue, 25f);
            glue.flattened = true;
            yield return WaitFor(() => bot.GlueEscapes > escapesBefore || bot.GlueCaughtCount > caughtBefore, 6f);
            Check(bot.GlueEscapes > escapesBefore && bot.GlueCaughtCount == caughtBefore, "la glue aplatie glisse hors de l'aspiration (" + bot.LastEscapeReason + ")");
            glue.flattened = false;
            glue.gameObject.SetActive(false);
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille, 6f);

            // 6. short-circuit
            bot.ShortCircuit(2f);
            yield return null;
            Check(bot.State == CleanerBotState.CourtCircuite, "court-circuit : le robot s'arrete (" + bot.State + ")");
            Vector3 stopped = bot.transform.position;
            yield return WaitSeconds(1f);
            Check(Vector3.Distance(stopped, bot.transform.position) < 0.01f, "court-circuit : immobile pendant la pause");
            yield return WaitFor(() => bot.State == CleanerBotState.Patrouille, 6f);
            Check(bot.State == CleanerBotState.Patrouille, "apres le court-circuit, reprise de la ronde (" + bot.State + ")");
            Capture("06-fin");

            Finish(null);
        }

        void Capture(string name)
        {
            if (captureCamera == null) return;
            shot++;
            try
            {
                int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24);
                var prev = captureCamera.targetTexture;
                captureCamera.targetTexture = rt;
                captureCamera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, shot.ToString("00") + "-" + name + ".png"), tex.EncodeToPNG());
                captureCamera.targetTexture = prev;
                RenderTexture.active = null;
                Destroy(rt);
                Destroy(tex);
            }
            catch (Exception e) { log.Add("Screenshot " + name + " failed: " + e.Message); }
        }

        void Finish(string fatal)
        {
            if (fatal != null) failures.Add(fatal);
            var sb = new StringBuilder();
            sb.AppendLine("Cleaner bot check (T-000821) - " + (failures.Count == 0 ? "PASS" : "FAIL"));
            sb.AppendLine("Unity " + Application.unityVersion);
            foreach (var f in failures) sb.AppendLine("FAIL " + f);
            sb.AppendLine();
            foreach (var l in log) sb.AppendLine(l);
            sb.AppendLine();
            sb.AppendLine("Transitions :");
            foreach (var s in transitions) sb.AppendLine(s);
            if (outDir == null) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "CleanerBotCheck"));
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "cleanerbot-check-report.txt"), sb.ToString());
            Debug.Log("[CleanerBotCheck] " + (failures.Count == 0 ? "PASS" : "FAIL " + failures.Count));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures.Count == 0 ? 0 : 3);
#else
            Application.Quit(failures.Count == 0 ? 0 : 3);
#endif
        }
    }
}
