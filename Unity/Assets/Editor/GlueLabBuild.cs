using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using StationInvaders.Lab;

public static class GlueLabBuild
{
    const string ScenePath = "Assets/Scenes/GlueLab.unity";

    internal static string[] PlayerScenes()
    {
        var scenes = EditorBuildSettings.scenes;
        if (scenes.Length != 1 || !scenes[0].enabled || scenes[0].path != ScenePath ||
            !AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            throw new UnityEditor.Build.BuildFailedException(
                "Build Settings must contain only the enabled scene " + ScenePath);
        return new[] { scenes[0].path };
    }

#if UNITY_EDITOR_WIN
    public static void Prepare()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lab = new GameObject("Glue Lab").AddComponent<GlueLab>();
            lab.surface = Shader.Find("Universal Render Pipeline/Lit");
            lab.gel = Shader.Find("StationInvaders/LabGel");
            if (!lab.surface || !lab.gel || !EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.Exception("Lab scene creation failed");
        }
        var active = EditorSceneManager.OpenScene(ScenePath);
        var player = Object.FindFirstObjectByType<GlueLab>();
        player.station = TerminusBayBuilder.GetOrCreate();
        var sound = player.GetComponent<GlueLabAudio>();
        if (!sound) sound = player.gameObject.AddComponent<GlueLabAudio>();
        AudioClip Load(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+name+".wav");
            if (!clip) throw new System.Exception(name);
            return clip;
        }
        sound.ambience = Load("Ambience/AMB_Nef_Terminus_Venus_Loop");
        sound.crawl = Load("SFX/SFX_Glue_Deplacement_Ventouse_Loop");
        sound.grip = Load("SFX/SFX_Glue_Collage");
        sound.stretch = Load("SFX/SFX_Glue_Vessie_Gonflement");
        sound.release = Load("SFX/SFX_Glue_Propulsion");
        sound.flatten = Load("SFX/SFX_Glue_Vessie_Degonflement");
        sound.rise = sound.stretch;
        sound.swallow = Load("SFX/SFX_Glue_Cafe_Absorption");
        sound.chirp = Load("SFX/SFX_Glue_Cold");
        EditorSceneManager.MarkSceneDirty(active);
        if (!EditorSceneManager.SaveScene(active)) throw new System.Exception(ScenePath);
    }

    public static void Build()
    {
        Prepare();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = PlayerScenes(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = "Builds/TerminusLab/TerminusLab.exe"
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Glue Lab build failed");
    }

    // Batch mode with graphics. Departure ends the editor after its camera study.
    public static void BuildAndVisit()
    {
        Build();
        TerminusTraversal.Departure();
    }

    // Run with graphics and without -quit. The input replay exits the editor
    // after the verdict, second question and crew memory have been checked.
    public static void BuildAndReunion()
    {
        Build();
        TerminusTraversal.Reunion();
    }

    public static void BuildAndCutting()
    {
        Build();
        TerminusTraversal.Cutting();
    }
    public static void BuildAndClouds()
    {
        Build();
        TerminusTraversal.Clouds();
    }
#endif
}
