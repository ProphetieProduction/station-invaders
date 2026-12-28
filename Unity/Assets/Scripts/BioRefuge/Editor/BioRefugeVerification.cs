using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.BioRefuge;

namespace StationInvaders.BioRefuge.EditorTools
{
    /// <summary>
    /// Vérification de T-000819 en mode Play (batchmode) :
    /// Unity.exe -batchmode -executeMethod StationInvaders.BioRefuge.EditorTools.BioRefugeVerification.Run -bioRefugeReport <fichier>
    /// Contrôle : énergie stable dans l'aura, baisse dehors, plante-relais, aura qui suit l'humain factice, aucun HUD.
    /// </summary>
    [InitializeOnLoad]
    public static class BioRefugeVerification
    {
        const string Key = "BioRefugeVerification.Active";
        static List<string> lines { get { var s = SessionState.GetString(Key + ".lines", ""); return s.Length == 0 ? new List<string>() : new List<string>(s.Split('\n')); } }
        static void SaveLines() { SessionState.SetString(Key + ".lines", string.Join("\n", lines)); }
        static int failures { get => SessionState.GetInt(Key + ".fail", 0); set => SessionState.SetInt(Key + ".fail", value); }
        static int step;
        static float stepStart;
        static float energyMark;
        static Vector3 humanMark, auraMark, glueMark;
        static double wallStart;

        static BioRefugeVerification()
        {
            if (SessionState.GetBool(Key, false))
            {
                EditorApplication.update += Update;
                wallStart = EditorApplication.timeSinceStartup;
            }
        }

        static string ReportPath()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-bioRefugeReport") return args[i + 1];
            return Path.Combine(Path.GetTempPath(), "biorefuge-verification.txt");
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene(BioRefugeTestSceneBuilder.ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".step", 0);
            EditorApplication.EnterPlaymode();
        }

        static void Check(bool ok, string what)
        {
            var l = lines; l.Add((ok ? "OK    " : "ECHEC ") + what); SessionState.SetString(Key + ".lines", string.Join("\n", l));
            if (!ok) failures = failures + 1;
        }

        static T Find<T>(string name) where T : Component
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<T>() : null;
        }

        static void Next() { step++; stepStart = Time.time; SessionState.SetFloat(Key + ".t", stepStart); SessionState.SetInt(Key + ".step", step); }
        static float Elapsed => Time.time - SessionState.GetFloat(Key + ".t", 0f);

        static void Update()
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (!EditorApplication.isPlaying) {
                if (EditorApplication.timeSinceStartup - wallStart > 180) Finish(2, "Le mode Play n'a pas démarré.");
                return;
            }
            step = SessionState.GetInt(Key + ".step", 0);
            try { Tick(); }
            catch (Exception e) { Finish(3, "Exception : " + e); }
        }

        static void Tick()
        {
            var glue = Find<GlueVitality>("Glue");
            var human = GameObject.Find("Dummy_Astronaut");
            var plant = GameObject.Find("Prop_BioPlant");
            if (glue == null || human == null || plant == null) { Finish(3, "Objets de la scène introuvables."); return; }
            var aura = human.GetComponent<BioRefugeSource>();
            var mover = human.GetComponent<DummyAstronautMover>();
            var driver = glue.GetComponent<BioRefugeTestGlueDriver>();
            if (driver != null) driver.enabled = false;

            switch (step)
            {
                case 0:
                    SessionState.SetString(Key + ".lines", ""); failures = 0;
                    lines.Add("Vérification BioRefuge — " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                    Check(aura != null && Mathf.Approximately(aura.Radius, 3f), "L'humain factice porte une aura de rayon " + (aura ? aura.Radius : -1f) + " m");
                    var plantSrc = plant.GetComponent<BioRefugeSource>();
                    Check(plantSrc != null && plantSrc.Kind == BioRefugeKind.BioPlant && Mathf.Approximately(plantSrc.Radius, 1f),
                        "Prop_BioPlant porte un refuge de rayon " + (plantSrc ? plantSrc.Radius : -1f) + " m");
                    var gh = GameObject.Find("Zone_Greenhouse");
                    var ghSrc = gh ? gh.GetComponent<BioRefugeSource>() : null;
                    Check(ghSrc != null && Mathf.Approximately(ghSrc.Radius, 2.5f), "Zone_Greenhouse porte un refuge de rayon " + (ghSrc ? ghSrc.Radius : -1f) + " m");
                    if (mover) mover.Moving = false;
                    Next();
                    break;

                case 1: // glue dans l'aura, humain immobile
                    glue.transform.position = aura.Center + new Vector3(1.0f, 0f, 0f);
                    glue.ResetVitality();
                    Next();
                    break;
                case 2:
                    if (Elapsed < 0.5) break;
                    energyMark = glue.Energy;
                    Next();
                    break;
                case 3:
                    if (Elapsed < 4.0) break;
                    Check(glue.InRefuge, "Glue à 1 m de l'humain : dans l'aura");
                    Check(Mathf.Abs(glue.Energy - energyMark) < 1e-3f && glue.Energy > 0.999f,
                        "Dans l'aura, énergie stable pendant 4 s : " + energyMark.ToString("F3") + " -> " + glue.Energy.ToString("F3"));
                    Next();
                    break;

                case 4: // l'humain s'éloigne, la glue reste
                    humanMark = human.transform.position;
                    auraMark = aura.Center;
                    human.transform.position += new Vector3(9f, 0f, 0f);
                    Next();
                    break;
                case 5:
                    if (Elapsed < 0.3) break;
                    Check((aura.Center - human.transform.position - (auraMark - humanMark)).magnitude < 1e-3f,
                        "L'aura suit l'humain déplacé de " + (human.transform.position - humanMark).ToString("F2"));
                    Check(!glue.InRefuge, "Après le départ de l'humain, la glue est hors refuge");
                    energyMark = glue.Energy;
                    Next();
                    break;
                case 6:
                    if (Elapsed < 4.0) break;
                    Check(glue.Energy < energyMark - 0.1f, "Hors zone, l'énergie baisse : " + energyMark.ToString("F3") + " -> " + glue.Energy.ToString("F3"));
                    Check(glue.SpeedMultiplier < 1f, "Hors zone, la glue ralentit : multiplicateur " + glue.SpeedMultiplier.ToString("F2"));
                    Next();
                    break;

                case 7: // plante-relais
                    glue.transform.position = plant.transform.position + new Vector3(0.4f, 0.05f, 0f);
                    Next();
                    break;
                case 8:
                    if (Elapsed < 1.5) break; // laisse remonter un peu si besoin, puis mesure
                    Check(glue.InRefuge && glue.LastSample.nearest != null && glue.LastSample.nearest.Kind == BioRefugeKind.BioPlant,
                        "Glue à 0,4 m de la plante, loin de l'humain : dans le refuge de la plante");
                    energyMark = glue.Energy;
                    Next();
                    break;
                case 9:
                    if (Elapsed < 4.0) break;
                    Check(glue.Energy >= energyMark - 1e-3f, "Près de la plante (relais), l'énergie ne baisse pas : " + energyMark.ToString("F3") + " -> " + glue.Energy.ToString("F3"));
                    Next();
                    break;
                case 10: // sortir de la plante
                    glue.transform.position = plant.transform.position + new Vector3(0f, 0f, -3f);
                    Next();
                    break;
                case 11:
                    if (Elapsed < 0.3) break;
                    energyMark = glue.Energy;
                    Next();
                    break;
                case 12:
                    if (Elapsed < 3.0) break;
                    Check(!glue.InRefuge && glue.Energy < energyMark - 0.05f, "Loin de la plante et de l'humain, l'énergie baisse : " + energyMark.ToString("F3") + " -> " + glue.Energy.ToString("F3"));
                    Next();
                    break;

                case 13: // l'aura suit l'humain factice en mouvement
                    human.transform.position = new Vector3(-4f, 0f, 0f);
                    if (mover) mover.Moving = true;
                    humanMark = human.transform.position;
                    Next();
                    break;
                case 14:
                    if (Elapsed < 3.0) break;
                    float moved = (human.transform.position - humanMark).magnitude;
                    Check(moved > 0.5f, "L'humain factice se déplace : " + moved.ToString("F2") + " m en 3 s");
                    glue.transform.position = aura.Center + new Vector3(0.5f, 0f, 0f);
                    Next();
                    break;
                case 15:
                    if (Elapsed < 2.0) break;
                    Check(glue.InRefuge, "La glue placée près de l'humain en mouvement reste dans son aura (" + (human.transform.position - humanMark).magnitude.ToString("F2") + " m parcourus)");
                    Next();
                    break;

                case 16: // aucun HUD
                    var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Check(canvases.Length == 0, "Aucun Canvas/HUD dans la scène de test (" + canvases.Length + ")");
                    var fb = glue.GetComponent<GlueVitalityFeedback>();
                    Check(fb != null, "Retour diégétique GlueVitalityFeedback présent sur la glue");
                    { var l = lines; l.Add("INFO  couleur du corps de la glue : " + (fb ? fb.CurrentBodyColor.ToString("F2") : "-") + ", hauteur du battement : " + (fb ? fb.CurrentBeatPitch.ToString("F2") : "-")); SessionState.SetString(Key + ".lines", string.Join("\n", l)); }
                    Finish(failures == 0 ? 0 : 1, null);
                    break;
            }
        }

        static void Finish(int code, string error)
        {
            SessionState.SetBool(Key, false);
            var lines = BioRefugeVerification.lines;
            if (error != null) { lines.Add("ERREUR " + error); }
            lines.Add(code == 0 && failures == 0 ? "RESULTAT : SUCCES" : "RESULTAT : ECHEC (" + failures + ")");
            foreach (var l in lines) Debug.Log("[BioRefugeVerification] " + l);
            File.WriteAllLines(ReportPath(), lines);
            EditorApplication.update -= Update;
            EditorApplication.Exit(code);
        }
    }
}
