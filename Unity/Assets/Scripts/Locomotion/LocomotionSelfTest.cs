using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace StationInvaders.Locomotion
{
    /// <summary>
    /// Automated check of the glue locomotion, used without a headset.
    /// Active only when the command line contains -glueLocoTest (player) or the environment variable
    /// GLUE_LOCO_TEST=1 (editor play mode). Drives the glue with simulated input, writes a report and a few
    /// screenshots to the folder given by -glueLocoOut (default: persistent data path), then quits.
    /// </summary>
    public class LocomotionSelfTest : MonoBehaviour
    {
        public GlueSurfaceLocomotion glue;
        public GlueLocomotionInput input;
        public Camera viewCamera;

        readonly StringBuilder report = new StringBuilder();
        readonly List<string> failures = new List<string>();
        string outDir;
        bool finished;

        public static bool Requested()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-glueLocoTest") return true;
            return System.Environment.GetEnvironmentVariable("GLUE_LOCO_TEST") == "1";
        }

        static string ArgValue(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        void Start()
        {
            if (!Requested()) { enabled = false; return; }
            outDir = ArgValue("-glueLocoOut") ?? System.Environment.GetEnvironmentVariable("GLUE_LOCO_OUT") ?? Application.persistentDataPath;
            Directory.CreateDirectory(outDir);
            if (glue == null) glue = FindFirstObjectByType<GlueSurfaceLocomotion>();
            if (input == null && glue != null) input = glue.GetComponent<GlueLocomotionInput>();
            if (viewCamera == null) viewCamera = Camera.main;
            Application.targetFrameRate = 72;
            StartCoroutine(Run());
        }

        void Log(string s)
        {
            report.AppendLine(s);
            Debug.Log("[LocoTest] " + s);
        }

        void Check(bool ok, string what)
        {
            Log((ok ? "PASS " : "FAIL ") + what);
            if (!ok) failures.Add(what);
        }

        static string F(Vector3 v)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", v.x, v.y, v.z);
        }

        GlueLocomotionInput.Intent intent;

        void LateUpdate()
        {
            if (!Requested() || finished || input == null) return;
            input.InjectForTest(intent);
        }

        // Input is read in Update (order -50) before LateUpdate injection: inject in a coroutine step before waiting frames.
        void Set(Vector2 move, bool throwHeld = false, bool throwReleased = false, float charge = 0f, Vector3 aim = default(Vector3), bool snapRight = false)
        {
            intent = new GlueLocomotionInput.Intent
            {
                move = move,
                throwHeld = throwHeld,
                throwReleased = throwReleased,
                throwCharge01 = charge,
                aimDirection = aim,
                snapRight = snapRight,
                fromXR = true
            };
            if (input != null) input.InjectForTest(intent);
        }

        IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (input != null) input.InjectForTest(intent);
                yield return null;
            }
        }

        IEnumerator Seconds(float s, System.Action eachFrame = null)
        {
            float t = 0f;
            while (t < s)
            {
                if (input != null) input.InjectForTest(intent);
                if (eachFrame != null) eachFrame();
                t += Time.deltaTime;
                yield return null;
            }
        }

        void Shot(string name)
        {
            if (viewCamera == null) return;
            int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prev = viewCamera.targetTexture;
            viewCamera.targetTexture = rt;
            viewCamera.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            viewCamera.targetTexture = prev;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Destroy(rt); Destroy(tex);
        }

        IEnumerator Run()
        {
            yield return Frames(10);
            Log("Glue locomotion self-test, Unity " + Application.unityVersion + ", XR active: " + UnityEngine.XR.XRSettings.isDeviceActive);
            Log("Start pos " + F(glue.transform.position) + " normal " + F(glue.SurfaceNormal));

            // 1. Crawl on the floor.
            glue.ResetTo(new Vector3(0f, 0f, -1.5f), Vector3.up, Vector3.forward);
            yield return Frames(3);
            Vector3 p0 = glue.transform.position;
            Set(new Vector2(0f, 1f));
            float cruise = 0f;
            yield return Seconds(3f, () => { cruise = Mathf.Max(cruise, glue.Velocity.magnitude); });
            Set(Vector2.zero);
            yield return Seconds(0.8f);
            Vector3 p1 = glue.transform.position;
            float floorDist = Vector3.Distance(Vector3.ProjectOnPlane(p1 - p0, Vector3.up), Vector3.zero);
            Log("Floor crawl: from " + F(p0) + " to " + F(p1) + ", distance " + floorDist.ToString("0.000", CultureInfo.InvariantCulture) + " m, max speed " + cruise.ToString("0.000", CultureInfo.InvariantCulture) + " m/s");
            Check(floorDist > 0.25f && floorDist < 0.6f, "crawl on floor moves gently (0.25-0.6 m in 3 s)");
            Check(cruise <= 0.16f, "crawl speed stays at or below 0.15 m/s");
            Check(Vector3.Dot(glue.SurfaceNormal, Vector3.up) > 0.99f, "still attached to the floor");
            Check(glue.State != GlueLocomotionState.Flying, "attached state on floor");
            Shot("01-floor");

            // 2. Crawl into the +Z wall and climb it.
            glue.ResetTo(new Vector3(0f, 0f, 3.4f), Vector3.up, Vector3.forward);
            yield return Frames(3);
            Set(new Vector2(0f, 1f));
            bool climbed = false;
            float maxY = 0f;
            yield return Seconds(16f, () =>
            {
                if (Vector3.Dot(glue.SurfaceNormal, Vector3.back) > 0.9f) climbed = true;
                if (climbed) maxY = Mathf.Max(maxY, glue.transform.position.y);
            });
            Set(Vector2.zero);
            yield return Seconds(0.6f);
            Log("Wall: climbed=" + climbed + " pos " + F(glue.transform.position) + " normal " + F(glue.SurfaceNormal) + " maxY " + maxY.ToString("0.000", CultureInfo.InvariantCulture));
            Check(climbed, "glue climbs from the floor onto the wall");
            Check(Vector3.Dot(glue.SurfaceNormal, Vector3.back) > 0.9f, "stuck to the wall (normal toward -Z)");
            Check(maxY > 0.4f, "moves upward along the wall");
            Shot("02-wall");

            // 3. Continue up the wall to the ceiling.
            Set(new Vector2(0f, 1f));
            bool ceiling = false;
            yield return Seconds(30f, () =>
            {
                if (Vector3.Dot(glue.SurfaceNormal, Vector3.down) > 0.9f) ceiling = true;
            });
            Set(Vector2.zero);
            yield return Seconds(0.8f);
            Log("Ceiling: reached=" + ceiling + " pos " + F(glue.transform.position) + " normal " + F(glue.SurfaceNormal) + " body up " + F(glue.transform.up));
            Check(ceiling, "glue goes from the wall onto the ceiling");
            Check(Vector3.Dot(glue.SurfaceNormal, Vector3.down) > 0.9f, "stuck to the ceiling (normal toward -Y)");
            Vector3 c0 = glue.transform.position;
            Set(new Vector2(0f, 1f));
            yield return Seconds(2.5f);
            Set(Vector2.zero);
            yield return Seconds(0.6f);
            float ceilDist = Vector3.ProjectOnPlane(glue.transform.position - c0, Vector3.down).magnitude;
            Log("Ceiling crawl distance " + ceilDist.ToString("0.000", CultureInfo.InvariantCulture) + " m, pos " + F(glue.transform.position));
            Check(ceilDist > 0.15f && Vector3.Dot(glue.SurfaceNormal, Vector3.down) > 0.9f, "crawls along the ceiling while staying attached");
            Check(Vector3.Dot(glue.transform.up, Vector3.down) > 0.95f, "body up follows the ceiling normal (progressive realign finished)");
            Shot("03-ceiling");

            // 4. Throw from the floor and reattach.
            glue.ResetTo(new Vector3(0f, 0f, 0f), Vector3.up, Vector3.forward);
            yield return Frames(3);
            int attachesBefore = glue.AttachCount;
            Set(Vector2.zero, true, false, 0.5f);
            yield return Seconds(0.6f);
            Set(Vector2.zero, false, true, 1f, (Vector3.forward + Vector3.up).normalized);
            yield return Frames(2);
            bool flew = glue.State == GlueLocomotionState.Flying;
            float apex = 0f;
            float flightTime = 0f;
            Vector3 launchPos = glue.transform.position;
            bool shotFlight = false;
            while (flightTime < 12f && glue.AttachCount == attachesBefore)
            {
                Set(Vector2.zero);
                if (input != null) input.InjectForTest(intent);
                apex = Mathf.Max(apex, glue.transform.position.y);
                flightTime += Time.deltaTime;
                if (!shotFlight && flightTime > 0.8f) { Shot("04-flight"); shotFlight = true; }
                yield return null;
            }
            yield return Seconds(1.0f);
            Vector3 land = glue.transform.position;
            float range = Vector3.ProjectOnPlane(land - launchPos, Vector3.up).magnitude;
            Log("Throw: flew=" + flew + " speed " + glue.LastThrowSpeed.ToString("0.00", CultureInfo.InvariantCulture) + " m/s, apex " + apex.ToString("0.00", CultureInfo.InvariantCulture) + " m, flight " + flightTime.ToString("0.00", CultureInfo.InvariantCulture) + " s, range " + range.ToString("0.00", CultureInfo.InvariantCulture) + " m, land " + F(land) + " normal " + F(glue.SurfaceNormal) + " state " + glue.State);
            Check(flew, "release after charging launches the glue");
            Check(Mathf.Abs(glue.LastThrowSpeed - 4.5f) < 0.05f, "full charge gives the great throw speed 4.5 m/s");
            Check(glue.AttachCount > attachesBefore, "glue reattaches after the throw");
            Check(glue.State != GlueLocomotionState.Flying, "no longer flying after landing");
            Check(range > 3f, "great throw crosses several metres");
            Shot("05-landed");

            // 5. Small hop.
            int ab = glue.AttachCount;
            glue.ResetTo(new Vector3(-2f, 0f, -2f), Vector3.up, Vector3.forward);
            yield return Frames(3);
            ab = glue.AttachCount;
            Set(Vector2.zero, false, true, 0f, (Vector3.forward + Vector3.up).normalized);
            yield return Frames(2);
            float ft = 0f;
            while (ft < 8f && glue.AttachCount == ab) { Set(Vector2.zero); if (input != null) input.InjectForTest(intent); ft += Time.deltaTime; yield return null; }
            Log("Hop: speed " + glue.LastThrowSpeed.ToString("0.00", CultureInfo.InvariantCulture) + " m/s, reattached=" + (glue.AttachCount > ab) + " pos " + F(glue.transform.position));
            Check(Mathf.Abs(glue.LastThrowSpeed - 0.6f) < 0.05f, "no charge gives the small hop 0.6 m/s");
            Check(glue.AttachCount > ab, "reattaches after a small hop");

            // 6. Throw onto a wall and stick there.
            glue.ResetTo(new Vector3(0f, 0f, 1.0f), Vector3.up, Vector3.forward);
            yield return Frames(3);
            ab = glue.AttachCount;
            Set(Vector2.zero, false, true, 0.35f, (Vector3.forward + Vector3.up * 0.6f).normalized);
            yield return Frames(2);
            ft = 0f;
            while (ft < 8f && glue.AttachCount == ab) { Set(Vector2.zero); if (input != null) input.InjectForTest(intent); ft += Time.deltaTime; yield return null; }
            yield return Seconds(1f);
            Log("Throw to wall: land " + F(glue.transform.position) + " normal " + F(glue.SurfaceNormal) + " state " + glue.State);
            Check(glue.AttachCount > ab, "throw toward the wall ends attached to a surface");

            // 7. Convex edge: crawl off the top of the platform and wrap around its side.
            var platform = GameObject.Find("Platform_Perch");
            if (platform != null)
            {
                var b = platform.GetComponent<Collider>().bounds;
                glue.ResetTo(new Vector3(b.center.x, b.max.y, b.center.z), Vector3.up, Vector3.right);
                yield return Frames(3);
                Set(new Vector2(0f, 1f));
                bool wrapped = false, fell = false;
                yield return Seconds(8f, () =>
                {
                    if (Mathf.Abs(glue.SurfaceNormal.x) > 0.9f && glue.State != GlueLocomotionState.Flying) wrapped = true;
                    if (glue.State == GlueLocomotionState.Flying) fell = true;
                });
                Set(Vector2.zero);
                yield return Seconds(0.5f);
                Log("Convex edge: wrapped=" + wrapped + " fell=" + fell + " pos " + F(glue.transform.position) + " normal " + F(glue.SurfaceNormal) + " platform " + b);
                Check(wrapped, "wraps around the convex edge of the platform");
                Shot("06-edge");
            }
            else Log("Platform_Perch not found, convex edge check skipped");

            // 8. Snap turn: spread over several frames.
            glue.ResetTo(new Vector3(0f, 0f, -1f), Vector3.up, Vector3.forward);
            yield return Seconds(0.3f);
            Vector3 fwdBefore = glue.transform.forward;
            Set(Vector2.zero, false, false, 0f, default(Vector3), true);
            yield return null;
            Set(Vector2.zero);
            int snapFrames = 0;
            float maxStep = 0f;
            Vector3 prev = glue.transform.forward;
            for (int i = 0; i < 40; i++)
            {
                if (input != null) input.InjectForTest(intent);
                yield return null;
                float step = Vector3.Angle(prev, glue.transform.forward);
                if (step > 0.05f) snapFrames++;
                maxStep = Mathf.Max(maxStep, step);
                prev = glue.transform.forward;
            }
            float turned = Vector3.Angle(Vector3.ProjectOnPlane(fwdBefore, Vector3.up), Vector3.ProjectOnPlane(glue.transform.forward, Vector3.up));
            Log("Snap turn: turned " + turned.ToString("0.0", CultureInfo.InvariantCulture) + " deg over " + snapFrames + " frames, max step " + maxStep.ToString("0.0", CultureInfo.InvariantCulture) + " deg");
            Check(Mathf.Abs(turned - 30f) < 2f, "snap turn turns by 30 degrees");
            Check(snapFrames >= 3 && maxStep < 20f, "snap turn is spread over several frames (no single-frame jump)");

            Log("Max realign speed outside snap turns: " + glue.MaxRealignSpeedSeen.ToString("0.0", CultureInfo.InvariantCulture) + " deg/s (cap " + glue.maxRealignSpeed + ")");
            Check(glue.MaxRealignSpeedSeen <= glue.maxRealignSpeed + 1f, "surface realignment never exceeds the comfort cap");

            Log(failures.Count == 0 ? "RESULT PASS" : "RESULT FAIL (" + failures.Count + ")");
            File.WriteAllText(Path.Combine(outDir, "locomotion-selftest.txt"), report.ToString());
            finished = true;
            yield return null;
            Application.Quit(failures.Count == 0 ? 0 : 3);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures.Count == 0 ? 0 : 3);
#endif
        }
    }
}
