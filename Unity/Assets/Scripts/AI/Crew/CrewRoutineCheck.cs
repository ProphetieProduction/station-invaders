using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Automatic check of the test scene, enabled only by the command-line argument -crewCheck.
    /// Runs the three shifts in accelerated board time and verifies:
    /// 1. each astronaut follows the schedule (activity and POI of every block, once arrived);
    /// 2. each change of place is announced by the departure tell before the astronaut leaves;
    /// 3. no greeting during the stealth beginning, even with the glue in the open;
    /// 4. the casual greeting fires after the stealth beginning, by the planned first greeter (Idris).
    /// Writes Library/CrewCheck/crew-check-report.txt and a few screenshots, then quits with code 0 (pass) or 3 (fail).
    /// In a normal play session the component does nothing.
    /// </summary>
    public class CrewRoutineCheck : MonoBehaviour
    {
        public CrewDirector director;
        public GluePresence glue;
        public Camera captureCamera;
        [Tooltip("Board seconds per real second during the check.")]
        public float checkTimeScale = 6f;

        readonly List<string> failures = new List<string>();
        readonly List<string> log = new List<string>();
        readonly Dictionary<CrewMember, int> tells = new Dictionary<CrewMember, int>();
        readonly Dictionary<CrewMember, string> lastPoi = new Dictionary<CrewMember, string>();
        readonly Dictionary<CrewMember, CrewActivity> lastActivity = new Dictionary<CrewMember, CrewActivity>();
        readonly HashSet<string> shots = new HashSet<string>();
        int greetingsDuringStealth;
        string outDir;

        static bool Requested()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "-crewCheck") return true;
            return false;
        }

        void Start()
        {
            if (!Requested()) { enabled = false; return; }
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "CrewCheck"));
            Directory.CreateDirectory(outDir);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return null; // let Awake of the director run
            if (director == null || director.schedule == null) { Finish("No director or schedule."); yield break; }
            var schedule = director.schedule;
            director.timeScale = checkTimeScale;
            director.SetBoardTime(0f);

            foreach (var m in director.crew)
            {
                if (m == null) continue;
                tells[m] = 0;
                m.DepartureAnnounced += (who, next) => { tells[who]++; log.Add(F(director.BoardTime) + " TELL " + who.displayName + " prepares to leave for " + next); };
                m.ActivityChanged += (who, act, poi) => log.Add(F(director.BoardTime) + " PLAN " + who.displayName + " -> " + act + " @ " + poi);
                m.Greeted += who => log.Add(F(director.BoardTime) + " GREET " + who.displayName + " (stage " + director.Greeting.CurrentStage + ")");
            }
            director.ShiftChanged += (i, s) => log.Add(F(director.BoardTime) + " SHIFT " + s.id + " " + s.label + " light " + s.interiorLightLevel.ToString("0.00", CultureInfo.InvariantCulture));
            director.Greeting.Greeted += (who, t) => { if (t < schedule.greeting.stealthUntilSeconds) greetingsDuringStealth++; };

            float total = schedule.TotalDuration;
            float stealthUntil = schedule.greeting.stealthUntilSeconds;
            bool gluePlacedForTwist = false;
            float sampleTimer = 0f;
            var expectedTells = new Dictionary<CrewMember, int>();
            foreach (var m in director.crew) if (m != null) expectedTells[m] = CountPlaceChanges(schedule, m.memberId);

            while (director.BoardTime < total - 0.5f)
            {
                float t = director.BoardTime;

                // Stealth beginning: put the glue in the open right next to Soo-jin in the lab; nobody must greet.
                if (glue != null && t > 5f && t < stealthUntil)
                {
                    var soojin = FindMember(CrewMemberId.SooJin);
                    if (soojin != null) glue.transform.position = soojin.Position + soojin.transform.right * 0.8f + Vector3.up * 0.9f;
                    glue.isInTheOpen = true;
                }
                // After the stealth beginning: glue in the open near the sport area, where Idris is.
                if (glue != null && t >= stealthUntil && !gluePlacedForTwist)
                {
                    gluePlacedForTwist = true;
                    var idris = FindMember(CrewMemberId.Idris);
                    Vector3 p = idris != null ? idris.Position : Vector3.zero;
                    if (director.PointsOfInterest.TryGetValue("POI_Sport_Tapis", out var sport)) p = sport.Position;
                    glue.transform.position = p + new Vector3(0.9f, 0.9f, 0.6f);
                    glue.isInTheOpen = true;
                    log.Add(F(t) + " TEST glue placed in the open near POI_Sport_Tapis");
                }

                sampleTimer += Time.deltaTime * director.timeScale;
                if (sampleTimer >= 1f)
                {
                    sampleTimer = 0f;
                    CheckMembers(schedule, t);
                }
                Shots(schedule, t);
                yield return null;
            }

            // Final checks
            foreach (var m in director.crew)
            {
                if (m == null) continue;
                if (tells[m] < expectedTells[m])
                    failures.Add(m.displayName + ": " + tells[m] + " departure tells for " + expectedTells[m] + " changes of place.");
                else
                    log.Add("OK " + m.displayName + ": " + tells[m] + " departure tells for " + expectedTells[m] + " changes of place.");
            }
            var g = director.Greeting;
            if (greetingsDuringStealth > 0) failures.Add("A greeting happened during the stealth beginning.");
            if (!g.TwistDone) failures.Add("The casual greeting never happened.");
            else
            {
                if (g.FirstGreetingBoardTime < stealthUntil) failures.Add("The greeting happened before the end of the stealth beginning.");
                if (g.FirstGreeter == null || g.FirstGreeter.memberId != schedule.greeting.firstGreeter)
                    failures.Add("First greeter is " + (g.FirstGreeter != null ? g.FirstGreeter.displayName : "none") + ", expected " + schedule.greeting.firstGreeter + ".");
                log.Add("OK greeting by " + (g.FirstGreeter != null ? g.FirstGreeter.displayName : "?") + " at board time " + F(g.FirstGreetingBoardTime)
                    + " (stealth until " + F(stealthUntil) + "), total greetings " + g.GreetingCount);
            }
            Finish(null);
        }

        static int CountPlaceChanges(CrewSchedule s, CrewMemberId id)
        {
            var list = s.EntriesFor(id);
            int n = 0;
            for (int i = 1; i < list.Count; i++) if (list[i].poiId != list[i - 1].poiId) n++;
            return n;
        }

        CrewMember FindMember(CrewMemberId id)
        {
            foreach (var m in director.crew) if (m != null && m.memberId == id) return m;
            return null;
        }

        void CheckMembers(CrewSchedule schedule, float t)
        {
            foreach (var m in director.crew)
            {
                if (m == null) continue;
                var list = schedule.EntriesFor(m.memberId);
                int idx = schedule.ActiveEntryIndex(list, t);
                if (idx < 0) continue;
                var e = list[idx];
                float since = t - schedule.EntryStart(e);
                // Give time to walk across the nave (24 m at walk speed) before checking arrival.
                float travelBudget = 30f / Mathf.Max(0.1f, schedule.walkSpeed) + 2f;
                bool patrol = e.activity == CrewActivity.Ronde;
                if (since > travelBudget && !m.IsMoving)
                {
                    if (m.CurrentActivity != e.activity)
                        failures.Add(F(t) + " " + m.displayName + ": activity " + m.CurrentActivity + ", expected " + e.activity);
                    if (!patrol && m.CurrentPoiId != e.poiId)
                        failures.Add(F(t) + " " + m.displayName + ": at " + m.CurrentPoiId + ", expected " + e.poiId);
                }
                if (!lastPoi.ContainsKey(m) || lastPoi[m] != m.CurrentPoiId || lastActivity[m] != m.CurrentActivity)
                {
                    log.Add(F(t) + " STATE " + m.displayName + " " + m.CurrentActivity + " @ " + m.CurrentPoiId + " phase " + m.Phase
                        + " pos " + m.Position.ToString("F2") + " next " + m.NextPoiId);
                    lastPoi[m] = m.CurrentPoiId;
                    lastActivity[m] = m.CurrentActivity;
                }
            }
        }

        void Shots(CrewSchedule schedule, float t)
        {
            if (captureCamera == null) return;
            float s2 = schedule.ShiftStart(1), s3 = schedule.ShiftStart(2);
            TryShot("01-quart1-travail", t >= schedule.ShiftStart(0) + 30f);
            TryShot("02-depart-lisible", AnyTell());
            TryShot("03-quart2-pause", t >= s2 + 40f);
            TryShot("04-salut-glue", director.Greeting.TwistDone && t >= director.Greeting.FirstGreetingBoardTime + 1f);
            TryShot("05-quart2-cartes", t >= s2 + 100f);
            TryShot("06-quart3-veille", t >= s3 + 40f);
        }

        bool AnyTell()
        {
            foreach (var m in director.crew) if (m != null && m.IsPreparingToLeave) return true;
            return false;
        }

        void TryShot(string name, bool when)
        {
            if (!when || shots.Contains(name)) return;
            shots.Add(name);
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
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                captureCamera.targetTexture = prev;
                RenderTexture.active = null;
                Destroy(rt);
                Destroy(tex);
            }
            catch (Exception e) { log.Add("Screenshot " + name + " failed: " + e.Message); }
        }

        static string F(float t) => t.ToString("000.0", CultureInfo.InvariantCulture);

        void Finish(string fatal)
        {
            if (fatal != null) failures.Add(fatal);
            var sb = new StringBuilder();
            sb.AppendLine("Crew routine check (T-000822) - " + (failures.Count == 0 ? "PASS" : "FAIL"));
            sb.AppendLine("Unity " + Application.unityVersion);
            foreach (var f in failures) sb.AppendLine("FAIL " + f);
            sb.AppendLine();
            foreach (var l in log) sb.AppendLine(l);
            if (outDir == null) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "CrewCheck"));
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "crew-check-report.txt"), sb.ToString());
            Debug.Log("[CrewCheck] " + (failures.Count == 0 ? "PASS" : "FAIL " + failures.Count));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures.Count == 0 ? 0 : 3);
#else
            Application.Quit(failures.Count == 0 ? 0 : 3);
#endif
        }
    }
}
