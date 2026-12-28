using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.Crew;

/// <summary>
/// Builds the crew schedule asset and the crew test scene with dummy points of interest (T-000822).
/// Unity.exe -batchmode -projectPath &lt;Unity folder&gt; -executeMethod CrewTestSceneBuilder.Build -logFile Logs/crew-build.log
/// Does not touch EditorBuildSettings, BootTest or any other scene.
/// </summary>
public static class CrewTestSceneBuilder
{
    const string CrewDir = "Assets/Scripts/AI/Crew";
    const string DataDir = CrewDir + "/Data";
    const string MatDir = CrewDir + "/Data/Materials";
    const string SchedulePath = DataDir + "/CrewSchedule_3Quarts.asset";
    public const string ScenePath = "Assets/Scenes/CrewRoutineTest.unity";

    // Palette (level design v3, section 14), sRGB.
    static readonly Color Enamel = Hex(0xA93926);
    static readonly Color Graphite = Hex(0x33302D);
    static readonly Color Steel = Hex(0xC8C5BD);
    static readonly Color Rubber = Hex(0x272624);
    static readonly Color Ivory = Hex(0xDED6C4);
    static readonly Color Signal = Hex(0xD74724);
    static readonly Color AquaMint = new Color(0.62f, 0.93f, 0.84f);
    static readonly Color CoffeeBrown = new Color(0.36f, 0.22f, 0.12f);
    static readonly Color WarmGold = new Color(1.0f, 0.86f, 0.66f);

    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    static void Log(string s) => Debug.Log("[CrewTestSceneBuilder] " + s);

    public static void Build()
    {
        EnsureFolder(DataDir);
        EnsureFolder(MatDir);
        var schedule = BuildSchedule();
        BuildScene(schedule);
        AssetDatabase.SaveAssets();
        Log("Done.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material Mat(string name, Color c, bool transparent = false)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Schedule data ----------
    static CrewScheduleEntry E(CrewMemberId m, int shift, float start, string poi, CrewActivity a, float tell = 8f, string[] patrol = null, float dwell = 12f)
        => new CrewScheduleEntry { member = m, shiftIndex = shift, startSeconds = start, poiId = poi, activity = a, departureTellSeconds = tell, patrolPoiIds = patrol ?? new string[0], patrolDwellSeconds = dwell };

    static CrewSchedule BuildSchedule()
    {
        var s = AssetDatabase.LoadAssetAtPath<CrewSchedule>(SchedulePath);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<CrewSchedule>();
            AssetDatabase.CreateAsset(s, SchedulePath);
        }
        s.walkSpeed = 1.1f;
        s.shifts.Clear();
        // Board time, not solar time. Durations are production values for the test; the slice can retune them in the asset.
        s.shifts.Add(new CrewShift { id = "Q1", label = "Quart 1 - Travail / labo", durationSeconds = 240f, interiorLightLevel = 1.0f, interiorLightTint = Color.white });
        s.shifts.Add(new CrewShift { id = "Q2", label = "Quart 2 - Pause cafe / sport / cartes", durationSeconds = 240f, interiorLightLevel = 0.85f, interiorLightTint = new Color(1f, 0.95f, 0.88f) });
        s.shifts.Add(new CrewShift { id = "Q3", label = "Quart 3 - Veille / repos", durationSeconds = 240f, interiorLightLevel = 0.35f, interiorLightTint = new Color(0.85f, 0.88f, 1f) });

        s.entries.Clear();
        // Mara, maintenance chief: suitports and sample collection, then coffee, cards, sleep.
        s.entries.Add(E(CrewMemberId.Mara, 0, 0f, "POI_Suitports", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.Mara, 0, 120f, "POI_SasCollecte", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.Mara, 1, 0f, "POI_Cafe_Mara", CrewActivity.Cafe));
        s.entries.Add(E(CrewMemberId.Mara, 1, 110f, "POI_Cartes_Mara", CrewActivity.Cartes));
        s.entries.Add(E(CrewMemberId.Mara, 2, 0f, "POI_Couchette_Mara", CrewActivity.Sommeil));
        // Idris, technician: racks, sport facing the bay, cards, then the watch round.
        s.entries.Add(E(CrewMemberId.Idris, 0, 0f, "POI_RacksBromo", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.Idris, 0, 130f, "POI_PostePerso", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.Idris, 1, 0f, "POI_Sport_Tapis", CrewActivity.Sport));
        s.entries.Add(E(CrewMemberId.Idris, 1, 110f, "POI_Cartes_Idris", CrewActivity.Cartes));
        s.entries.Add(E(CrewMemberId.Idris, 2, 0f, "POI_Ronde_Labo", CrewActivity.Ronde, 8f,
            new[] { "POI_Ronde_Postes", "POI_Ronde_Serre", "POI_Ronde_Suitports" }, 14f));
        // Soo-jin, analyst: Halden lab and R-12, coffee, cards, sleep.
        s.entries.Add(E(CrewMemberId.SooJin, 0, 0f, "POI_LaboHalden", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.SooJin, 0, 140f, "POI_LaboHalden_R12", CrewActivity.Travail));
        s.entries.Add(E(CrewMemberId.SooJin, 1, 0f, "POI_Cafe_SooJin", CrewActivity.Cafe));
        s.entries.Add(E(CrewMemberId.SooJin, 1, 110f, "POI_Cartes_SooJin", CrewActivity.Cartes));
        s.entries.Add(E(CrewMemberId.SooJin, 2, 0f, "POI_Couchette_SooJin", CrewActivity.Sommeil));

        s.greeting = new GreetingPlan
        {
            stealthUntilSeconds = 300f, // during the pause of shift 2: after the stealth beginning of shift 1
            firstGreeter = CrewMemberId.Idris,
            noticeRadius = 4f,
            noticeSeconds = 1.5f,
            greetingSeconds = 3f,
            repeatCooldownSeconds = 25f
        };
        EditorUtility.SetDirty(s);
        foreach (var p in s.Validate()) Debug.LogWarning("[CrewTestSceneBuilder] Schedule: " + p);
        Log("Schedule written: " + SchedulePath);
        return s;
    }

    // ---------- Scene ----------
    // Level design frame: origin centre of the floor, +X length, +Y bay, +Z up.
    // Unity frame: X = x, Y = z (up), Z = y (bay side).
    static Vector3 U(float x, float y, float z) => new Vector3(x, z, y);

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static CrewPointOfInterest Poi(string id, string label, Vector3 stand, Vector3 look, Transform parent, Material mat)
    {
        var go = new GameObject(id);
        go.transform.SetParent(parent, false);
        go.transform.position = stand;
        var poi = go.AddComponent<CrewPointOfInterest>();
        poi.id = id;
        poi.label = label;
        var lt = new GameObject("Look").transform;
        lt.SetParent(go.transform, false);
        lt.position = look;
        poi.lookTarget = lt;
        var marker = Prim(PrimitiveType.Cylinder, "Marker", stand + Vector3.up * 0.005f, new Vector3(0.7f, 0.005f, 0.7f), mat, go.transform);
        marker.transform.position = stand + Vector3.up * 0.005f;
        return poi;
    }

    static void BuildScene(CrewSchedule schedule)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var mFloor = Mat("Crew_Floor", Graphite);
        var mWall = Mat("Crew_Wall", Ivory);
        var mBay = Mat("Crew_BaySide_VenusWarm", WarmGold);
        var mPoi = Mat("Crew_PoiMarker", Steel);
        var mProp = Mat("Crew_Prop", Enamel);
        var mSteel = Mat("Crew_Steel", Steel);
        var mGlue = Mat("Crew_GluePlaceholder", new Color(AquaMint.r, AquaMint.g, AquaMint.b, 0.7f), true);
        var mMara = Mat("Crew_Placeholder_Mara", Enamel);
        var mIdris = Mat("Crew_Placeholder_Idris", Steel);
        var mSoojin = Mat("Crew_Placeholder_Soojin", Ivory);
        var mRubber = Mat("Crew_Rubber", Rubber);
        var mSignal = Mat("Crew_Signal", Signal);
        var mCoffee = Mat("Crew_Coffee", CoffeeBrown);

        // Dummy nave: floor 24 x 14 m, low walls, warm bay side on +Z (level design +Y).
        var env = new GameObject("Nef_Factice").transform;
        Prim(PrimitiveType.Cube, "Sol", new Vector3(0f, -0.05f, 0f), new Vector3(24f, 0.1f, 14f), mFloor, env, true);
        Prim(PrimitiveType.Cube, "Paroi_-Z", new Vector3(0f, 1.5f, -7f), new Vector3(24f, 3f, 0.1f), mWall, env);
        Prim(PrimitiveType.Cube, "Paroi_-X", new Vector3(-12f, 1.5f, 0f), new Vector3(0.1f, 3f, 14f), mWall, env);
        Prim(PrimitiveType.Cube, "Paroi_+X", new Vector3(12f, 1.5f, 0f), new Vector3(0.1f, 3f, 14f), mWall, env);
        Prim(PrimitiveType.Cube, "Baie_+Z", new Vector3(0f, 1.5f, 7f), new Vector3(18f, 3f, 0.1f), mBay, env);

        // Interior lights: two point lights, dimmed per shift by the director. The directional light stands for the warm bay light.
        var lights = new GameObject("Lumieres_Interieures").transform;
        var sun = new GameObject("Lumiere_Baie_Chaude");
        sun.transform.SetParent(lights, false);
        var dl = sun.AddComponent<Light>();
        dl.type = LightType.Directional;
        dl.color = WarmGold;
        dl.intensity = 0.9f;
        sun.transform.rotation = Quaternion.Euler(45f, 200f, 0f);
        var p1 = new GameObject("Plafonnier_A").AddComponent<Light>();
        p1.transform.SetParent(lights, false);
        p1.transform.position = new Vector3(-5f, 5f, -2f);
        p1.type = LightType.Point; p1.range = 18f; p1.intensity = 2.2f;
        var p2 = new GameObject("Plafonnier_B").AddComponent<Light>();
        p2.transform.SetParent(lights, false);
        p2.transform.position = new Vector3(5f, 5f, -2f);
        p2.type = LightType.Point; p2.range = 18f; p2.intensity = 2.2f;

        // Dummy points of interest (positions from the level design, section 5 and perches).
        var pois = new GameObject("Points_Interet_Factices").transform;
        Poi("POI_SasCollecte", "Sas de collecte", U(-10.8f, 0f, 0f), U(-11.8f, 0f, 0f), pois, mPoi);
        Poi("POI_LaboHalden", "Labo Halden Instruments", U(-9.0f, -1.8f, 0f), U(-9.0f, -0.6f, 0f), pois, mPoi);
        Poi("POI_LaboHalden_R12", "Labo, sous R-12", U(-7.6f, 0.6f, 0f), U(-7.5f, 1.2f, 0f), pois, mPoi);
        Poi("POI_Cafe_Mara", "Coin vie, cafe", U(-8.9f, -5.1f, 0f), U(-8.8f, -5.6f, 0f), pois, mPoi);
        Poi("POI_Cafe_SooJin", "Coin vie, cafe", U(-8.0f, -5.0f, 0f), U(-8.8f, -5.6f, 0f), pois, mPoi);
        Poi("POI_PostePerso", "Poste personnel", U(-3.0f, -5.3f, 0f), U(-3.0f, -6.2f, 0f), pois, mPoi);
        Poi("POI_RacksBromo", "Racks Bromo", U(4.2f, -4.8f, 0f), U(4.2f, -5.6f, 0f), pois, mPoi);
        Poi("POI_Suitports", "Suitports Terminus", U(10.0f, -3.0f, 0f), U(10.8f, -3.0f, 0f), pois, mPoi);
        Poi("POI_Sport_Tapis", "Sport face a la baie", U(-8.0f, 4.6f, 0f), U(-8.0f, 6.8f, 0f), pois, mPoi);
        Poi("POI_Cartes_Mara", "Table de cartes", U(-7.4f, -4.2f, 0f), U(-6.9f, -4.6f, 0f), pois, mPoi);
        Poi("POI_Cartes_Idris", "Table de cartes", U(-6.3f, -4.6f, 0f), U(-6.9f, -4.6f, 0f), pois, mPoi);
        Poi("POI_Cartes_SooJin", "Table de cartes", U(-7.0f, -5.1f, 0f), U(-6.9f, -4.6f, 0f), pois, mPoi);
        Poi("POI_Couchette_Mara", "Couchette", U(-5.6f, -4.9f, 0f), U(-5.6f, -6.9f, 0f), pois, mPoi);
        Poi("POI_Couchette_SooJin", "Couchette", U(-4.4f, -4.9f, 0f), U(-4.4f, -6.9f, 0f), pois, mPoi);
        Poi("POI_Ronde_Labo", "Ronde : labo", U(-8.4f, -0.4f, 0f), U(-9.0f, -0.6f, 0f), pois, mPoi);
        Poi("POI_Ronde_Postes", "Ronde : postes", U(-2.6f, -4.6f, 0f), U(-3.0f, -6.2f, 0f), pois, mPoi);
        Poi("POI_Ronde_Serre", "Ronde : serre", U(7.0f, -3.6f, 0f), U(7.5f, -4.6f, 0f), pois, mPoi);
        Poi("POI_Ronde_Suitports", "Ronde : suitports", U(9.4f, -2.4f, 0f), U(10.8f, -3.0f, 0f), pois, mPoi);

        // Dummy furniture, only to read the zones.
        var deco = new GameObject("Mobilier_Factice").transform;
        Prim(PrimitiveType.Cube, "Prop_CoffeeStation_Factice", U(-8.8f, -5.8f, 0.55f), new Vector3(0.6f, 1.1f, 0.4f), mSteel, deco);
        Prim(PrimitiveType.Cylinder, "Table_Cartes_Factice", U(-6.9f, -4.6f, 0.38f), new Vector3(0.8f, 0.38f, 0.8f), mProp, deco);
        Prim(PrimitiveType.Cube, "Paillasse_Halden_Factice", U(-9.0f, -0.5f, 0.45f), new Vector3(2.2f, 0.9f, 0.7f), mSteel, deco);
        Prim(PrimitiveType.Cube, "Racks_Bromo_Factice", U(4.6f, -6.2f, 1.1f), new Vector3(2.4f, 2.2f, 0.8f), mRubber, deco);
        Prim(PrimitiveType.Cube, "Suitports_Factice", U(11.2f, -3.0f, 1.1f), new Vector3(0.6f, 2.2f, 2.0f), mSteel, deco);
        Prim(PrimitiveType.Cube, "Tapis_Sport_Factice", U(-8.0f, 5.4f, 0.03f), new Vector3(1.2f, 0.06f, 2.0f), mRubber, deco);
        Prim(PrimitiveType.Cube, "Couchette_Mara_Factice", U(-5.6f, -5.9f, 0.35f), new Vector3(0.8f, 0.3f, 0.5f), mProp, deco);
        Prim(PrimitiveType.Cube, "Couchette_SooJin_Factice", U(-4.4f, -5.9f, 0.35f), new Vector3(0.8f, 0.3f, 0.5f), mProp, deco);

        // Crew placeholders.
        var crewRoot = new GameObject("Equipage").transform;
        var mara = Placeholder(crewRoot, CrewMemberId.Mara, "Mara", mMara, mRubber, mSignal, mCoffee, mSteel);
        var idris = Placeholder(crewRoot, CrewMemberId.Idris, "Idris", mIdris, mRubber, mSignal, mCoffee, mSteel);
        var soojin = Placeholder(crewRoot, CrewMemberId.SooJin, "Soo-jin", mSoojin, mRubber, mSignal, mCoffee, mSteel);

        // Glue placeholder: small aqua-mint sphere, 6 cm.
        var glueGo = Prim(PrimitiveType.Sphere, "Glue_Factice", new Vector3(-3f, 0.03f, 2f), Vector3.one * 0.06f, mGlue);
        var glue = glueGo.AddComponent<GluePresence>();
        glue.isInTheOpen = true;

        // Director.
        var dirGo = new GameObject("CrewDirector");
        var dir = dirGo.AddComponent<CrewDirector>();
        dir.schedule = schedule;
        dir.crew = new[] { mara, idris, soojin };
        dir.glue = glue;
        dir.interiorLights = new[] { p1, p2 };
        dir.timeScale = 1f;

        // Cameras: one overview for checks, one glue-height camera.
        var camGo = new GameObject("Camera_Ensemble");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 60f;
        camGo.transform.position = new Vector3(0f, 11f, -13f);
        camGo.transform.LookAt(new Vector3(0f, 0f, -0.5f));
        camGo.AddComponent<AudioListener>();

        var check = dirGo.AddComponent<CrewRoutineCheck>();
        check.director = dir;
        check.glue = glue;
        check.captureCamera = cam;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Log("Scene saved: " + ScenePath);
    }

    static CrewMember Placeholder(Transform parent, CrewMemberId id, string display, Material suit, Material rubber, Material signal, Material coffee, Material steel)
    {
        var root = new GameObject("Astronaute_" + display.Replace("-", ""));
        root.transform.SetParent(parent, false);

        var body = Prim(PrimitiveType.Capsule, "Corps", Vector3.zero, new Vector3(0.5f, 0.7f, 0.5f), suit, root.transform);
        body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        var head = Prim(PrimitiveType.Sphere, "Tete", Vector3.zero, Vector3.one * 0.28f, ivoryOr(suit), root.transform);
        head.transform.localPosition = new Vector3(0f, 1.58f, 0f);

        var armPivot = new GameObject("Bras_Pivot").transform;
        armPivot.SetParent(root.transform, false);
        armPivot.localPosition = new Vector3(0.28f, 1.38f, 0f);
        var arm = Prim(PrimitiveType.Capsule, "Bras", Vector3.zero, new Vector3(0.11f, 0.28f, 0.11f), suit, armPivot);
        arm.transform.localPosition = new Vector3(0f, -0.26f, 0f);

        var ring = Prim(PrimitiveType.Cylinder, "Anneau_Etat", Vector3.zero, new Vector3(0.9f, 0.01f, 0.9f), steel, root.transform);
        ring.transform.localPosition = new Vector3(0f, 0.012f, 0f);

        var marker = Prim(PrimitiveType.Cube, "Marqueur_Depart", Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), signal, root.transform);
        marker.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        marker.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        marker.SetActive(false);

        // Activity props.
        var tablet = Prim(PrimitiveType.Cube, "Prop_Tablette", Vector3.zero, new Vector3(0.22f, 0.3f, 0.02f), rubber, root.transform);
        tablet.transform.localPosition = new Vector3(0f, 1.15f, 0.32f);
        var cup = Prim(PrimitiveType.Cylinder, "Prop_Tasse", Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f), coffee, root.transform);
        cup.transform.localPosition = new Vector3(0.3f, 1.05f, 0.25f);
        var band = Prim(PrimitiveType.Cube, "Prop_Elastique", Vector3.zero, new Vector3(0.7f, 0.02f, 0.02f), signal, root.transform);
        band.transform.localPosition = new Vector3(0f, 1.2f, 0.3f);
        var cards = Prim(PrimitiveType.Cube, "Prop_Cartes", Vector3.zero, new Vector3(0.12f, 0.16f, 0.01f), steel, root.transform);
        cards.transform.localPosition = new Vector3(0f, 1.0f, 0.3f);
        var strap = Prim(PrimitiveType.Cube, "Prop_Sangle", Vector3.zero, new Vector3(0.56f, 0.06f, 0.56f), rubber, root.transform);
        strap.transform.localPosition = new Vector3(0f, 0.9f, 0f);

        var m = root.AddComponent<CrewMember>();
        m.memberId = id;
        m.displayName = display;
        m.body = body.transform;
        m.head = head.transform;
        m.arm = armPivot;
        m.statusRing = ring.GetComponent<Renderer>();

        var v = root.AddComponent<CrewPlaceholderVisual>();
        v.member = m;
        v.statusRing = ring.GetComponent<Renderer>();
        v.departureMarker = marker.transform;
        v.propTravail = tablet;
        v.propCafe = cup;
        v.propSport = band;
        v.propCartes = cards;
        v.propSommeil = strap;
        return m;
    }

    static Material ivoryOr(Material suit) => suit;
}
