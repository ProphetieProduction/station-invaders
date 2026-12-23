using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.Morphing;

namespace StationInvaders.Morphing.EditorTools
{
    /// <summary>
    /// Vérification de T-000818 en mode Play (batchmode) :
    /// Unity.exe -batchmode -executeMethod StationInvaders.Morphing.EditorTools.MorphingVerification.Run -morphingReport <fichier>
    /// Contrôle : shape keys pilotées, gonfler fait monter et flotter, dégonfler fait redescendre,
    /// au repos la fente calibrée bloque, aplatie la glue passe, le reflet RF déclenche un sursaut visible et bref,
    /// taille −30 % / +40 %, torsion, camouflage.
    /// </summary>
    [InitializeOnLoad]
    public static class MorphingVerification
    {
        const string Key = "MorphingVerification.Active";
        static int failures { get { return SessionState.GetInt(Key + ".fail", 0); } set { SessionState.SetInt(Key + ".fail", value); } }
        static double wallStart;

        static MorphingVerification()
        {
            if (SessionState.GetBool(Key, false))
            {
                EditorApplication.update += Update;
                wallStart = EditorApplication.timeSinceStartup;
                Application.logMessageReceived += OnLog;
            }
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Add("LOG " + type + " : " + condition);
        }

        static void Add(string s)
        {
            SessionState.SetString(Key + ".lines", SessionState.GetString(Key + ".lines", "") + s + "\n");
        }

        static string ReportPath()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-morphingReport") return args[i + 1];
            return Path.Combine(Path.GetTempPath(), "morphing-verification.txt");
        }

        public static void Run()
        {
            SessionState.SetString(Key + ".lines", "");
            failures = 0;
            EditorSceneManager.OpenScene(MorphingTestSceneBuilder.ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".step", 0);
            EditorApplication.EnterPlaymode();
        }

        static void Check(bool ok, string what)
        {
            Add((ok ? "OK    " : "ECHEC ") + what);
            if (!ok) failures = failures + 1;
        }

        static int step { get { return SessionState.GetInt(Key + ".step", 0); } }
        static void Next() { SessionState.SetInt(Key + ".step", step + 1); SessionState.SetFloat(Key + ".t", Time.time); }
        static float Elapsed { get { return Time.time - SessionState.GetFloat(Key + ".t", 0f); } }
        static void F(string k, float v) { SessionState.SetFloat(Key + "." + k, v); }
        static float F(string k) { return SessionState.GetFloat(Key + "." + k, 0f); }
        static bool driving;
        static void Drive(bool on)
        {
            driving = on;
            driver.autoDrive = on;
            driver.autoVelocity = on ? new Vector3(0.08f, 0f, 0f) : Vector3.zero;
        }

        static GameObject glue;
        static GlueMorphController morph;
        static GlueBuoyancy buoy;
        static GlueReflectionStartle startle;
        static GlueShapeKeys keys;
        static MorphingTestDriver driver;
        static Rigidbody rb;
        static Transform visual;

        static bool Grab()
        {
            glue = GameObject.Find("Glue");
            if (glue == null) return false;
            morph = glue.GetComponent<GlueMorphController>();
            buoy = glue.GetComponent<GlueBuoyancy>();
            startle = glue.GetComponent<GlueReflectionStartle>();
            keys = glue.GetComponent<GlueShapeKeys>();
            driver = glue.GetComponent<MorphingTestDriver>();
            rb = glue.GetComponent<Rigidbody>();
            visual = morph.visual;
            return true;
        }

        static Mesh bakeMesh;
        static float VisualHeight()
        {
            // Hauteur réellement déformée : BakeMesh applique les shape keys.
            if (bakeMesh == null) bakeMesh = new Mesh();
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.BakeMesh(bakeMesh, true);
                foreach (var p in bakeMesh.vertices)
                {
                    float y = smr.transform.TransformPoint(p).y;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (minY == float.MaxValue)
            {
                var rends = visual.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) return 0f;
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                return b.size.y;
            }
            return maxY - minY;
        }

        static float MaxStartleOffsetSeen()
        {
            return F("peak");
        }

        static void Place(Vector3 p, Quaternion rot)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = p;
            glue.transform.position = p;
            glue.transform.rotation = rot;
            rb.rotation = rot;
            Drive(false);
            driver.autoVelocity = Vector3.zero;
        }

        static void Update()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup - wallStart > 240) Finish(2, "Le mode Play n'a pas démarré.");
                return;
            }
            if (EditorApplication.timeSinceStartup - wallStart > 300) { Finish(3, "Délai dépassé."); return; }
            if (driving && rb != null)
            {
                var vv = rb.linearVelocity;
                vv.x = 0.08f; rb.MovePosition(rb.position + new Vector3(0.08f * Time.deltaTime, 0f, 0f));
                rb.linearVelocity = vv;
            }
            try { Tick(); }
            catch (Exception e) { Finish(3, "Exception : " + e); }
        }

        static void Tick()
        {
            if (!Grab()) { if (Elapsed > 5f) Finish(3, "Glue introuvable."); return; }

            switch (step)
            {
                case 0:
                    if (Time.time < 0.5f) return;
                    Add("Shape keys liées : " + keys.BoundRendererCount + " renderer(s) : " + keys.Describe());
                    Check(keys.HasShapeKeys, "le modèle de test porte les shape keys gonfle/ecrase");
                    Check(Mathf.Abs(morph.CurrentHeight - 0.06f) < 0.003f, "hauteur au repos ≈ 6 cm (" + morph.CurrentHeight.ToString("F4") + " m)");
                    F("h0", VisualHeight());
                    Add("Hauteur visuelle au repos : " + F("h0").ToString("F4") + " m");
                    // Face à RF2 (+Z), assez près pour voir son reflet.
                    Place(new Vector3(0f, 0f, 0f), Quaternion.LookRotation(Vector3.back));
                    Next();
                    break;

                case 1: // départ dos au reflet : pas de sursaut
                    if (Elapsed < 1.0f) return;
                    Check(startle.StartleCount == 0, "dos au reflet : aucun sursaut (" + startle.StartleCount + ")");
                    glue.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                    rb.rotation = glue.transform.rotation;
                    F("startleStart", -1f);
                    F("peak", 0f);
                    F("peakEnv", 0f);
                    Next();
                    break;

                case 2: // sursaut devant RF2
                {
                    float off = morph.startleOffset.magnitude;
                    if (off > F("peak")) F("peak", off);
                    if (startle.IsStartling && F("startleStart") < 0f) F("startleStart", Time.time);
                    if (F("startleStart") >= 0f && startle.IsStartling) F("startleEnd", Time.time);
                    if (Elapsed < 2.5f) return;
                    Check(startle.StartleCount == 1, "face à RF2 : un sursaut déclenché (" + startle.StartleCount + ", surface " + startle.LastSurfaceId + ")");
                    Check(startle.LastSurfaceId == "RF2", "le sursaut vient de la surface RF2");
                    Check(F("peak") > 0.006f, "sursaut visible : décalage max du visuel " + (F("peak") * 1000f).ToString("F1") + " mm");
                    float dur = F("startleEnd") - F("startleStart");
                    Check(dur > 0.2f && dur < 1.2f, "sursaut bref : " + dur.ToString("F2") + " s");
                    Check(!startle.IsStartling && morph.startleOffset.magnitude < 0.0005f, "après le sursaut, la glue revient à sa pose");
                    Next();
                    break;
                }

                case 3: // toujours face au reflet : pas de répétition
                    if (Elapsed < 1.5f) return;
                    Check(startle.StartleCount == 1, "en restant devant le reflet, le sursaut ne se répète pas (" + startle.StartleCount + ")");
                    // Gonfler
                    Place(new Vector3(-0.2f, 0f, -0.2f), Quaternion.identity);
                    F("y0", glue.transform.position.y);
                    morph.Inflate();
                    Next();
                    break;

                case 4:
                    if (Elapsed < 1.2f) return;
                    F("hg", VisualHeight());
                    Check(morph.Inflate01 > 0.95f, "gonflement atteint (" + morph.Inflate01.ToString("F2") + ")");
                    Check(keys.InflateWeight > 0.95f, "shape key gonfle à " + (keys.InflateWeight * 100f).ToString("F0"));
                    Check(F("hg") > F("h0") * 1.25f, "visuel gonflé : " + F("h0").ToString("F4") + " → " + F("hg").ToString("F4") + " m");
                    Next();
                    break;

                case 5:
                    if (Elapsed < 2.0f) return;
                    {
                        float y = glue.transform.position.y;
                        Check(y > F("y0") + 0.15f, "gonflée, la glue monte : y " + F("y0").ToString("F3") + " → " + y.ToString("F3") + " m");
                        F("yf", y);
                    }
                    Next();
                    break;

                case 6: // flotte : reste en l'air
                    if (Elapsed < 2.0f) return;
                    {
                        float y = glue.transform.position.y;
                        Check(y > 0.15f && y > F("yf") - 0.02f, "gonflée, la glue reste en l'air et flotte : y " + F("yf").ToString("F3") + " → " + y.ToString("F3") + " m, flottaison=" + buoy.IsFloating);
                        Check(Mathf.Abs(rb.linearVelocity.y) <= 0.3f, "vitesse verticale ≤ 0,3 m/s (" + rb.linearVelocity.y.ToString("F3") + ")");
                        F("yf", y);
                        morph.Deflate();
                    }
                    Next();
                    break;

                case 7:
                    if (Elapsed < 9.0f) return;
                    {
                        float y = glue.transform.position.y;
                        Check(y < 0.02f, "dégonflée, la glue redescend au sol : y " + y.ToString("F3") + " m");
                        Check(morph.Inflate01 < 0.05f, "dégonflée");
                    }
                    morph.ResetShape();
                    Next();
                    break;

                case 8: // taille, torsion, camouflage
                    if (Elapsed < 0.8f) return;
                    morph.SetSize(0.7f);
                    Next();
                    break;

                case 9:
                    if (Elapsed < 1.2f) return;
                    Check(Mathf.Abs(morph.CurrentHeight - 0.042f) < 0.003f, "plus petite (−30 %) : hauteur " + morph.CurrentHeight.ToString("F4") + " m");
                    morph.SetSize(1.4f);
                    Next();
                    break;

                case 10:
                    if (Elapsed < 1.6f) return;
                    Check(Mathf.Abs(morph.CurrentHeight - 0.084f) < 0.004f, "plus grosse (+40 %) : hauteur " + morph.CurrentHeight.ToString("F4") + " m");
                    morph.SetSize(1f);
                    morph.SetTwist(1f);
                    Next();
                    break;

                case 11:
                    if (Elapsed < 1.0f) return;
                    {
                        float ang = Quaternion.Angle(visual.localRotation, Quaternion.identity);
                        Check(morph.Twist > 0.95f && ang > 20f, "torsion : visuel tourné de " + ang.ToString("F1") + "°");
                    }
                    morph.SetTwist(0f);
                    // Camouflage contre le panneau enamel.
                    Place(new Vector3(-0.35f, 0f, -0.27f), Quaternion.LookRotation(Vector3.back));
                    morph.SetCamouflage(true);
                    Next();
                    break;

                case 12:
                    if (Elapsed < 1.2f) return;
                    Check(morph.Camouflage01 > 0.95f, "camouflage actif");
                    Check(morph.CamouflageSurfaceFound, "camouflage : couleur de la surface lue " + morph.CamouflageSurfaceColor);
                    Check(morph.CurrentHeight < 0.055f, "camouflage : la glue se moule (hauteur " + morph.CurrentHeight.ToString("F4") + " m)");
                    morph.SetCamouflage(false);
                    Next();
                    break;

                case 13: // fente au repos : bloquée
                    if (Elapsed < 0.8f) return;
                    Place(new Vector3(0.22f, 0f, 0f), Quaternion.LookRotation(Vector3.right));
                    morph.ResetShape();
                    Next();
                    break;

                case 14:
                    if (Elapsed < 0.5f) return;
                    Drive(true);
                    driver.autoVelocity = new Vector3(0.08f, 0f, 0f);
                    Next();
                    break;

                case 15:
                    if (Elapsed < 5f) return;
                    Drive(false);
                    {
                        float x = glue.transform.position.x; var bc = glue.GetComponent<BoxCollider>(); var hits = Physics.OverlapBox(bc.bounds.center, bc.bounds.extents * 1.05f, glue.transform.rotation);
                        Check(x > 0.30f && x < 0.40f, "au repos (6 cm), la glue avance puis est bloquée par la fente de 4,8 cm : x = " + x.ToString("F3") + " m (départ 0,22, porte à 0,40)");
                        Check(Mathf.Abs(morph.CurrentHeight - 0.06f) < 0.003f, "toujours au repos");
                    }
                    Next();
                    break;

                case 16: // aplatie
                    Place(new Vector3(0.22f, 0f, 0f), Quaternion.LookRotation(Vector3.right));
                    morph.Flatten();
                    morph.SetTwist(0.6f);
                    Next();
                    break;

                case 17:
                    if (Elapsed < 1.2f) return;
                    F("hs", VisualHeight());
                    Check(morph.Flatten01 > 0.95f, "aplatissement atteint");
                    Check(keys.SquashWeight > 0.95f, "shape key ecrase à " + (keys.SquashWeight * 100f).ToString("F0"));
                    Check(morph.CurrentHeight < MorphingTestSceneBuilder.SlotClearance - 0.003f, "hauteur aplatie " + morph.CurrentHeight.ToString("F4") + " m < fente 0,048 m");
                    Check(F("hs") < F("h0") * 0.8f, "visuel aplati : " + F("h0").ToString("F4") + " → " + F("hs").ToString("F4") + " m");
                    Drive(true);
                    driver.autoVelocity = new Vector3(0.08f, 0f, 0f);
                    Next();
                    break;

                case 18:
                    if (Elapsed < 5f) return;
                    Drive(false);
                    {
                        float x = glue.transform.position.x; var bc = glue.GetComponent<BoxCollider>(); var hits = Physics.OverlapBox(bc.bounds.center, bc.bounds.extents * 1.05f, glue.transform.rotation);
                        Check(x > 0.47f, "aplatie et tordue, la glue passe la fente de 4,8 cm : x = " + x.ToString("F3") + " m");
                    }
                    Finish(failures == 0 ? 0 : 1, failures == 0 ? "Tous les contrôles passent." : failures + " contrôle(s) en échec.");
                    break;
            }
        }

        static void Finish(int code, string message)
        {
            Add("FIN " + message);
            try { File.WriteAllText(ReportPath(), SessionState.GetString(Key + ".lines", "")); } catch (Exception) { }
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Update;
            EditorApplication.Exit(code);
        }
    }
}
