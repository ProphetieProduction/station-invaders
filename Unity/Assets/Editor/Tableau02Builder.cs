using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;
using StationInvaders.Integration;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;
using StationInvaders.Tableau01;
using StationInvaders.Tableau02;
using StationInvaders.VenusSkybox;

namespace StationInvaders.EditorTools
{
    /// <summary>
    /// Blueprint-driven Unity Editor scene builder and verifier for Tableau 2
    /// ("Traverser le coin vie par la station à café").
    /// Reads LevelDesign/tableau-02/level.blueprint.json and kit.catalogue.json, converts Z-up meters
    /// to Unity Y-up left-handed coordinates (R_u = M * R_bp * M, det = +1), syncs all 22 modular
    /// greybox OBJ pieces into Unity Mesh/Prefab assets, instantiates all 91 modular instances with
    /// exact colliders (preserving 3.8 cm clearance under T2_rail_floor_W and T2_rail_floor_E),
    /// and wires Quart 2 Venus lighting, CoffeeBoostController, CoffeePuddleLure,
    /// StainlessCupReflectionGag (RF2), BioRefugeSource (1.0 m entry plant + 2.5 m H23 mini-greenhouse),
    /// MagneticCleanerBot, PipCompanion (CP-04, hasBioBubble = false), Tableau02Director, and
    /// TableauFlowManager for Tableau 1 -> Tableau 2.
    /// </summary>
    public static class Tableau02Builder
    {
        const string ScenePath = "Assets/Scenes/Tableau02_CoinVieCafe.unity";
        const string ArtRoot = "Assets/Art/LevelDesign/Tableau02";
        const string MeshDir = ArtRoot + "/Meshes";
        const string MatDir = ArtRoot + "/Materials";
        const string PrefabDir = ArtRoot + "/Prefabs";

        const string BlueprintRelPath = "../../LevelDesign/tableau-02/level.blueprint.json";
        const string CatalogueRelPath = "../../LevelDesign/tableau-02/kit.catalogue.json";
        const string GreyboxPiecesRelPath = "../../LevelDesign/tableau-02/greybox/pieces";

        // ---------- Menu Items & Batchmode Entry Points ----------

        [MenuItem("Station Invaders/Build Tableau 2 (Coin vie & Café)")]
        public static void BuildTableau02()
        {
            BuildInternal(batchMode: false);
        }

        public static void BuildTableau02Batch()
        {
            bool ok = BuildInternal(batchMode: true);
            if (!ok) EditorApplication.Exit(1);
        }

        [MenuItem("Station Invaders/Verify Tableau 2")]
        public static void VerifyTableau02()
        {
            VerifyInternal(openSceneIfNeeded: true, batchMode: false);
        }

        public static void VerifyTableau02Batch()
        {
            bool ok = VerifyInternal(openSceneIfNeeded: true, batchMode: true);
            if (!ok) EditorApplication.Exit(1);
        }

        // ---------- Coordinate Conversion (Z-up RH -> Unity Y-up LH) ----------

        /// <summary>
        /// Converts a blueprint Z-up right-handed position (x, y, z) in meters
        /// to Unity Y-up left-handed coordinates (x, z, y).
        /// Matrix M = [[1,0,0],[0,0,1],[0,1,0]], det(M) = -1, M = M^-1.
        /// </summary>
        public static Vector3 BpToUnityPosition(float x, float y, float z)
        {
            return new Vector3(x, z, y);
        }

        /// <summary>
        /// Converts blueprint Euler angles [rx, ry, rz] (degrees, R_bp = Rz * Ry * Rx)
        /// to a proper Unity rotation quaternion via similarity transform R_u = M * R_bp * M
        /// (det(R_u) = +1).
        /// </summary>
        public static Quaternion BpToUnityRotation(float rxDeg, float ryDeg, float rzDeg)
        {
            float ax = rxDeg * Mathf.Deg2Rad;
            float ay = ryDeg * Mathf.Deg2Rad;
            float az = rzDeg * Mathf.Deg2Rad;

            float cx = Mathf.Cos(ax), sx = Mathf.Sin(ax);
            float cy = Mathf.Cos(ay), sy = Mathf.Sin(ay);
            float cz = Mathf.Cos(az), sz = Mathf.Sin(az);

            float[,] rx = { { 1, 0, 0 }, { 0, cx, -sx }, { 0, sx, cx } };
            float[,] ry = { { cy, 0, sy }, { 0, 1, 0 }, { -sy, 0, cy } };
            float[,] rz = { { cz, -sz, 0 }, { sz, cz, 0 }, { 0, 0, 1 } };
            float[,] rbp = Mul3(rz, Mul3(ry, rx));

            int[] idx = { 0, 2, 1 };
            Matrix4x4 mu = Matrix4x4.identity;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    mu[i, j] = rbp[idx[i], idx[j]];

            Vector3 forward = new Vector3(mu[0, 2], mu[1, 2], mu[2, 2]).normalized;
            Vector3 up = new Vector3(mu[0, 1], mu[1, 1], mu[2, 1]).normalized;
            return Quaternion.LookRotation(forward, up);
        }

        static float[,] Mul3(float[,] a, float[,] b)
        {
            float[,] r = new float[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    r[i, j] = a[i, 0] * b[0, j] + a[i, 1] * b[1, j] + a[i, 2] * b[2, j];
            return r;
        }

        // ---------- Main Build Pipeline ----------

        static bool BuildInternal(bool batchMode)
        {
            string bpPath = Path.GetFullPath(Path.Combine(Application.dataPath, BlueprintRelPath));
            string catPath = Path.GetFullPath(Path.Combine(Application.dataPath, CatalogueRelPath));
            string objDir = Path.GetFullPath(Path.Combine(Application.dataPath, GreyboxPiecesRelPath));

            if (!File.Exists(bpPath) || !File.Exists(catPath))
            {
                Debug.LogError("[Tableau02Builder] Missing blueprint or catalogue JSON: " + bpPath);
                return false;
            }

            var bp = MiniJson.Parse(File.ReadAllText(bpPath, Encoding.UTF8)) as Dictionary<string, object>;
            var cat = MiniJson.Parse(File.ReadAllText(catPath, Encoding.UTF8)) as Dictionary<string, object>;
            if (bp == null || cat == null)
            {
                Debug.LogError("[Tableau02Builder] Failed to parse blueprint or catalogue JSON.");
                return false;
            }

            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Art");
            EnsureFolder("Assets/Art/LevelDesign");
            EnsureFolder(ArtRoot);
            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);
            EnsureFolder(PrefabDir);

            // 1. Build URP materials ("familier, mais inconfortable", +10% cartoon saturation).
            var materials = CreateUrpMaterials();

            // 2. Sync all 22 OBJ greybox pieces -> Unity Mesh .asset + modular Prefabs with accurate colliders.
            var catPieces = GetList(cat, "pieces");
            var prefabMap = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (var item in catPieces)
            {
                var pDict = item as Dictionary<string, object>;
                if (pDict == null) continue;
                string prefabName = GetStr(pDict, "prefab");
                string layer = GetStr(pDict, "layer");
                string objPath = Path.Combine(objDir, prefabName + ".obj");
                if (!File.Exists(objPath))
                {
                    Debug.LogError("[Tableau02Builder] Missing greybox OBJ: " + objPath);
                    return false;
                }

                Mesh mesh = SyncObjToUnityMeshAsset(objPath, prefabName);
                Material mat = PickMaterialForPrefab(prefabName, layer, materials);
                GameObject prefab = BuildModularPrefab(prefabName, layer, pDict, mesh, mat);
                prefabMap[prefabName] = prefab;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Create clean Tableau 2 scene.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Golden-amber Venusian sky & Quart 2 (Pause café / cartes / sport) crew-shift lighting.
            VenusSkyEnvironment venusEnv = BuildVenusLighting();

            // 5. Instantiate all 91 modular pieces from level.blueprint.json.
            GameObject kitRoot = new GameObject("Tableau02_ModularKit");
            Transform structGroup = new GameObject("Structural").transform;
            Transform archiGroup = new GameObject("Architectural").transform;
            Transform dressGroup = new GameObject("Dressing").transform;
            structGroup.SetParent(kitRoot.transform, false);
            archiGroup.SetParent(kitRoot.transform, false);
            dressGroup.SetParent(kitRoot.transform, false);

            var bpPieces = GetList(bp, "pieces");
            var instanceMap = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (var item in bpPieces)
            {
                var pDict = item as Dictionary<string, object>;
                if (pDict == null) continue;

                string id = GetStr(pDict, "id");
                string prefabName = GetStr(pDict, "prefab");
                string layer = GetStr(pDict, "layer");
                Vector3 posBp = GetVec3(pDict, "pos");
                Vector3 rotBp = GetVec3(pDict, "rot");

                if (!prefabMap.TryGetValue(prefabName, out GameObject prefabAsset) || prefabAsset == null)
                {
                    Debug.LogError("[Tableau02Builder] Prefab not found for piece: " + id + " -> " + prefabName);
                    return false;
                }

                Transform parent = layer == "structural" ? structGroup : (layer == "architectural" ? archiGroup : dressGroup);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, scene);
                inst.name = id;
                inst.transform.SetParent(parent, false);
                inst.transform.position = BpToUnityPosition(posBp.x, posBp.y, posBp.z);
                inst.transform.rotation = BpToUnityRotation(rotBp.x, rotBp.y, rotBp.z);
                instanceMap[id] = inst;
            }

            // 6. Wire LowClearanceCoverZone (3.8 cm clearance) onto T2_rail_floor_W and T2_rail_floor_E.
            AttachHandrailCoverZone(instanceMap, "T2_rail_floor_W", "sous_poignee_W");
            AttachHandrailCoverZone(instanceMap, "T2_rail_floor_E", "sous_poignee_E");

            // 7. Wire Biological Refuges: entry BioPlant (1.0 m) + target H23 Mini-Greenhouse (2.5 m).
            BioRefugeSource entryRefuge = WireBioRefuge(instanceMap, "T2_bioplant_entry", BioRefugeKind.BioPlant, 1.0f);
            BioRefugeSource greenhouseRefuge = WireBioRefuge(instanceMap, "T2_mini_greenhouse", BioRefugeKind.Greenhouse, 2.5f);

            // 8. Spawn points & Halden / R-12 exit beacon.
            GameObject gameplayRoot = new GameObject("Tableau02_Gameplay");
            var beats = ParseBlueprintBeats(bp);
            Vector3 spawnPos = beats.Count > 0 ? beats[0].unityPosition + new Vector3(0f, 0.04f, 0f) : BpToUnityPosition(-9f, -1.8f, 0.09f);

            GameObject entrySpawnGo = new GameObject("Spawn_Entry_Beat1");
            entrySpawnGo.transform.SetParent(gameplayRoot.transform, false);
            entrySpawnGo.transform.position = spawnPos;

            GameObject haldenExitBeacon = new GameObject("Target_Halden_Lab_R12_Exit");
            haldenExitBeacon.transform.SetParent(gameplayRoot.transform, false);
            haldenExitBeacon.transform.position = BpToUnityPosition(-3.8f, -3.5f, 0.5f);

            // 9. Place Player Glue (reuse Glue_Player.prefab if available, else clean viscoelastic fallback).
            GameObject playerGlue = SpawnPlayerGlue(gameplayRoot.transform, spawnPos, materials);

            // 10. Place Magnetic Cleaner Robot AI with patrouille_coin_vie waypoints.
            MagneticCleanerBot cleanerBot = BuildMagneticCleanerBot(
                bp, gameplayRoot.transform, playerGlue, entrySpawnGo.transform, materials);

            // 11. Wire Coffee Boost (H22), Coffee Lure Puddle (T2_puddle_decoy), and RF2 Stainless Cup Gag.
            CoffeeBoostController coffeeBoost = WireCoffeeBoost(instanceMap, playerGlue);
            CoffeePuddleLure puddleLure = WireCoffeePuddleLure(instanceMap, playerGlue, coffeeBoost, cleanerBot);
            StainlessCupReflectionGag cupGag = WireStainlessCupGag(instanceMap, playerGlue);

            // 12. Place Pip (Comp/Guardian CP-04, hasBioBubble = false) in T2_pip_niche.
            Transform greenhouseTransform = instanceMap.TryGetValue("T2_mini_greenhouse", out GameObject ghGo) ? ghGo.transform : null;
            Transform safeRailTransform = instanceMap.TryGetValue("T2_rail_floor_E", out GameObject railEGo) ? railEGo.transform : null;
            PipCompanion pip = BuildPipCompanion(
                bp, gameplayRoot.transform, greenhouseTransform, safeRailTransform, haldenExitBeacon.transform, materials);

            // 13. Wire TableauFlowManager.
            TableauFlowManager flowManager = BuildTableauFlowManager(
                gameplayRoot.transform, playerGlue.transform, haldenExitBeacon.transform);

            // 14. Build Tableau02Director (7 beats + Quart 2 ambience + human gibberish hooks).
            BuildTableau02Director(
                gameplayRoot.transform, playerGlue.transform, entrySpawnGo.transform,
                pip, cleanerBot, entryRefuge, greenhouseRefuge,
                coffeeBoost, puddleLure, cupGag, venusEnv, flowManager,
                haldenExitBeacon.transform, beats);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("[Tableau02Builder] Failed to save scene: " + ScenePath);
                return false;
            }

            Debug.Log($"[Tableau02Builder] Built Tableau 2 scene at {ScenePath} with {instanceMap.Count} modular instances and {beats.Count} beats.");
            return VerifyInternal(openSceneIfNeeded: false, batchMode: batchMode);
        }

        // ---------- OBJ Sync & Modular Prefabs ----------

        static Mesh SyncObjToUnityMeshAsset(string objPath, string prefabName)
        {
            var rawVerts = new List<Vector3>();
            var triangles = new List<int>();

            foreach (string rawLine in File.ReadLines(objPath))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                if (line.StartsWith("v ", StringComparison.Ordinal))
                {
                    string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        float x = float.Parse(parts[1], CultureInfo.InvariantCulture);
                        float y = float.Parse(parts[2], CultureInfo.InvariantCulture);
                        float z = float.Parse(parts[3], CultureInfo.InvariantCulture);
                        rawVerts.Add(BpToUnityPosition(x, y, z));
                    }
                }
                else if (line.StartsWith("f ", StringComparison.Ordinal))
                {
                    string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        int[] idx = new int[parts.Length - 1];
                        for (int i = 1; i < parts.Length; i++)
                        {
                            string tok = parts[i].Split('/')[0];
                            idx[i - 1] = int.Parse(tok, CultureInfo.InvariantCulture) - 1;
                        }
                        // Fan triangulation with reversed winding because det(M) = -1.
                        for (int i = 1; i + 1 < idx.Length; i++)
                        {
                            triangles.Add(idx[0]);
                            triangles.Add(idx[i + 1]);
                            triangles.Add(idx[i]);
                        }
                    }
                }
            }

            var verts = new Vector3[triangles.Count];
            var tris = new int[triangles.Count];
            for (int i = 0; i < triangles.Count; i++)
            {
                verts[i] = rawVerts[triangles[i]];
                tris[i] = i;
            }

            string meshAssetPath = $"{MeshDir}/{prefabName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
            Mesh mesh = existing != null ? existing : new Mesh();
            mesh.Clear();
            mesh.name = prefabName;
            if (verts.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (existing == null)
                AssetDatabase.CreateAsset(mesh, meshAssetPath);
            else
                EditorUtility.SetDirty(mesh);

            return mesh;
        }

        static GameObject BuildModularPrefab(
            string prefabName, string layer, Dictionary<string, object> catPiece, Mesh mesh, Material mat)
        {
            GameObject root = new GameObject(prefabName);
            // Keep coffee puddle dynamic so CoffeePuddleLure can animate scale cleanly during cleaning.
            root.isStatic = !prefabName.Contains("Coffee_Puddle");

            var mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            AddAccurateColliders(root, prefabName, catPiece, mesh);

            string prefabPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        static void AddAccurateColliders(
            GameObject root, string prefabName, Dictionary<string, object> catPiece, Mesh mesh)
        {
            Vector3 sizeBp = GetVec3(catPiece, "size");
            if (sizeBp.sqrMagnitude < 1e-6f)
            {
                Bounds b = mesh.bounds;
                sizeBp = new Vector3(b.size.x, b.size.z, b.size.y);
            }

            // IVA handrails MUST preserve exact 3.8 cm clearance beneath the bar for flattened 2 cm glue.
            if (prefabName.StartsWith("SM_SI_Archi_Handrail_IVA_", StringComparison.Ordinal))
            {
                float sx = sizeBp.x > 0.01f ? sizeBp.x : (prefabName.Contains("25cm") ? 0.25f : 0.50f);
                float sy = sizeBp.y > 0.005f ? sizeBp.y : 0.03f;
                float sz = sizeBp.z > 0.04f ? sizeBp.z : 0.053f;
                const float under = 0.038f;
                const float foot = 0.03f;

                AddBpBoxCollider(root, new Vector3(-sx * 0.5f, -sy * 0.5f, under), new Vector3(sx * 0.5f, sy * 0.5f, sz));
                AddBpBoxCollider(root, new Vector3(-sx * 0.5f, -sy * 0.5f, 0f), new Vector3(-sx * 0.5f + foot, sy * 0.5f, under));
                AddBpBoxCollider(root, new Vector3(sx * 0.5f - foot, -sy * 0.5f, 0f), new Vector3(sx * 0.5f, sy * 0.5f, under));
                return;
            }

            // Crew dining table: tabletop + central pedestal so the glue can crawl underneath freely.
            if (prefabName == "SM_SI_Archi_Crew_Table_01")
            {
                float sx = sizeBp.x > 0.1f ? sizeBp.x : 1.30f;
                float sy = sizeBp.y > 0.1f ? sizeBp.y : 0.70f;
                float sz = sizeBp.z > 0.1f ? sizeBp.z : 0.75f;
                AddBpBoxCollider(root, new Vector3(-sx * 0.5f, -sy * 0.5f, sz - 0.05f), new Vector3(sx * 0.5f, sy * 0.5f, sz));
                AddBpBoxCollider(root, new Vector3(-0.12f, -0.12f, 0f), new Vector3(0.12f, 0.12f, sz - 0.05f));
                return;
            }

            // Crew bench: seat plank + end legs so the glue can crawl cleanly beneath the bench.
            if (prefabName == "SM_SI_Dress_Crew_Bench_01")
            {
                float sx = sizeBp.x > 0.1f ? sizeBp.x : 1.20f;
                float sy = sizeBp.y > 0.1f ? sizeBp.y : 0.34f;
                float sz = sizeBp.z > 0.1f ? sizeBp.z : 0.45f;
                AddBpBoxCollider(root, new Vector3(-sx * 0.5f, -sy * 0.5f, sz - 0.05f), new Vector3(sx * 0.5f, sy * 0.5f, sz));
                AddBpBoxCollider(root, new Vector3(-sx * 0.5f, -sy * 0.5f, 0f), new Vector3(-sx * 0.5f + 0.06f, sy * 0.5f, sz - 0.05f));
                AddBpBoxCollider(root, new Vector3(sx * 0.5f - 0.06f, -sy * 0.5f, 0f), new Vector3(sx * 0.5f, sy * 0.5f, sz - 0.05f));
                return;
            }

            // Coffee puddle: non-blocking floor trigger so glue glides over smoothly.
            if (prefabName == "SM_SI_Dress_Coffee_Puddle_01")
            {
                Bounds pb = mesh.bounds;
                var trig = root.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = pb.center;
                trig.size = new Vector3(Mathf.Max(0.24f, pb.size.x), 0.04f, Mathf.Max(0.24f, pb.size.z));
                return;
            }

            // Non-blocking wall dressing props.
            if (prefabName.Contains("Indicator_Lamp") || prefabName.Contains("Strap") || prefabName.Contains("Cable_Loop"))
                return;

            Bounds mb = mesh.bounds;
            var bc = root.AddComponent<BoxCollider>();
            bc.center = mb.center;
            bc.size = new Vector3(
                Mathf.Max(0.01f, mb.size.x),
                Mathf.Max(0.01f, mb.size.y),
                Mathf.Max(0.01f, mb.size.z));
        }

        static void AddBpBoxCollider(GameObject go, Vector3 bpMin, Vector3 bpMax)
        {
            Vector3 uMin = BpToUnityPosition(bpMin.x, bpMin.y, bpMin.z);
            Vector3 uMax = BpToUnityPosition(bpMax.x, bpMax.y, bpMax.z);
            Vector3 min = Vector3.Min(uMin, uMax);
            Vector3 max = Vector3.Max(uMin, uMax);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = (min + max) * 0.5f;
            bc.size = max - min;
        }

        // ---------- URP Materials ("familier, mais inconfortable", +10% cartoon saturation) ----------

        static Dictionary<string, Material> CreateUrpMaterials()
        {
            var map = new Dictionary<string, Material>(StringComparer.Ordinal);
            map["structural"] = MakeUrpMat("M_T2_Structural_Slate", "#7A8794", 0.32f, 0.35f);
            map["grate"] = MakeUrpMat("M_T2_Structural_Grate", "#596470", 0.45f, 0.55f);
            map["architectural"] = MakeUrpMat("M_T2_Archi_WarmCream", "#DDD0B9", 0.25f, 0.10f);
            map["wood"] = MakeUrpMat("M_T2_Archi_OiledWood", "#B07240", 0.36f, 0.05f);
            map["handrail"] = MakeUrpMat("M_T2_Archi_HandrailAmber", "#E6AA3A", 0.52f, 0.30f);
            map["galley"] = MakeUrpMat("M_T2_Archi_GalleySteel", "#C4BEB0", 0.58f, 0.42f);
            map["table"] = MakeUrpMat("M_T2_Archi_CrewTable", "#C89B68", 0.42f, 0.12f);
            map["greenhouse"] = MakeUrpMat("M_T2_Archi_MiniGreenhouse", "#46C472", 0.55f, 0.12f, "#288547", 0.75f);
            map["dressing"] = MakeUrpMat("M_T2_Dress_HaldenTeal", "#3D9A8B", 0.40f, 0.15f);
            map["bioplant"] = MakeUrpMat("M_T2_Dress_BioPlant", "#3BB364", 0.48f, 0.05f, "#1E6B3A", 0.45f);
            map["dispenser"] = MakeUrpMat("M_T2_Dress_CoffeeDispenser", "#6A5648", 0.62f, 0.45f, "#A65B1E", 0.35f);
            map["stainless_cup"] = MakeUrpMat("M_T2_Dress_StainlessCupRF2", "#DCE3EA", 0.92f, 0.95f);
            map["coffee_puddle"] = MakeUrpMat("M_T2_Dress_CoffeePuddle", "#4A2711", 0.88f, 0.08f, "#3A1C0A", 0.25f);
            map["lamp"] = MakeUrpMat("M_T2_Dress_LampGold", "#F5BE49", 0.65f, 0.10f, "#FFB838", 2.4f);
            map["pip_orb"] = MakeUrpMat("M_T2_Pip_Orb", "#ECE8DE", 0.62f, 0.25f);
            map["pip_lens"] = MakeUrpMat("M_T2_Pip_LensGold", "#FFCA45", 0.85f, 0.10f, "#FFBF30", 2.2f);
            map["cleaner_body"] = MakeUrpMat("M_T2_Cleaner_Body", "#45505C", 0.45f, 0.40f);
            map["cleaner_lamp"] = MakeUrpMat("M_T2_Cleaner_Lamp", "#48C7B8", 0.80f, 0.10f, "#48C7B8", 1.8f);
            map["suction_cone"] = MakeUrpTransparentMat("M_T2_Cleaner_SuctionCone", new Color(1f, 0.62f, 0.18f, 0.22f));
            map["glue_fallback"] = MakeUrpTransparentMat("M_T2_Glue_VenusCloud", new Color(0.95f, 0.82f, 0.45f, 0.78f));
            return map;
        }

        static Material PickMaterialForPrefab(string prefabName, string layer, Dictionary<string, Material> mats)
        {
            if (prefabName.Contains("Grate")) return mats["grate"];
            if (prefabName.Contains("Wall_Panel_Wood")) return mats["wood"];
            if (prefabName.Contains("Handrail_IVA")) return mats["handrail"];
            if (prefabName.Contains("Galley_Counter")) return mats["galley"];
            if (prefabName.Contains("Crew_Table") || prefabName.Contains("Crew_Bench")) return mats["table"];
            if (prefabName.Contains("MiniGreenhouse")) return mats["greenhouse"];
            if (prefabName.Contains("BioPlant")) return mats["bioplant"];
            if (prefabName.Contains("Coffee_Dispenser")) return mats["dispenser"];
            if (prefabName.Contains("Coffee_Cup_RF2")) return mats["stainless_cup"];
            if (prefabName.Contains("Coffee_Puddle")) return mats["coffee_puddle"];
            if (prefabName.Contains("Indicator_Lamp")) return mats["lamp"];
            if (layer == "structural") return mats["structural"];
            if (layer == "architectural") return mats["architectural"];
            return mats["dressing"];
        }

        static Material MakeUrpMat(string matName, string hex, float smoothness, float metallic, string emissionHex = null, float emissionMul = 1f)
        {
            string path = $"{MatDir}/{matName}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            ColorUtility.TryParseHtmlString(hex, out Color col);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(emissionHex) && ColorUtility.TryParseHtmlString(emissionHex, out Color em))
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em * emissionMul);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakeUrpTransparentMat(string matName, Color col)
        {
            string path = $"{MatDir}/{matName}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.7f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Lighting, Gameplay & Actors ----------

        static VenusSkyEnvironment BuildVenusLighting()
        {
            GameObject lightRoot = new GameObject("Tableau02_VenusLighting_Quart2");
            Material venusSky = BuildOrLoadVenusSkyMaterial(
                "Assets/Art/Materials/MAT_VenusSky_Quart2.mat",
                new Color(1.00f, 0.86f, 0.66f, 1f),
                1.14f);

            VenusSkyEnvironment venusEnv = lightRoot.AddComponent<VenusSkyEnvironment>();
            venusEnv.watch = VenusWatch.Pause; // Quart 2 · Pause café / cartes / sport
            venusEnv.skyboxMaterial = venusSky;

            // Warm golden-amber directional light filtering from the panoramic Venus bay (+Z in Unity = +Y in blueprint).
            GameObject sunGo = new GameObject("Light_VenusBay_GoldenAmber");
            sunGo.transform.SetParent(lightRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(34f, 198f, 0f);
            Light dirLight = sunGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.00f, 0.80f, 0.46f);
            dirLight.intensity = 1.60f;
            dirLight.shadows = LightShadows.Soft;
            venusEnv.bayLight = dirLight;

            // Localized point lights: warm amber on H22 coffee station + warm-green beacon on H23 mini-greenhouse.
            CreatePointLight("Light_CoffeeStation_H22_Amber", lightRoot.transform,
                BpToUnityPosition(-8.6f, -5.4f, 1.45f), new Color(1.00f, 0.68f, 0.28f), 1.45f, 3.6f);
            CreatePointLight("Light_MiniGreenhouse_H23_Refuge", lightRoot.transform,
                BpToUnityPosition(-5.0f, -5.25f, 1.55f), new Color(0.46f, 0.96f, 0.60f), 1.65f, 4.4f);

            RenderSettings.skybox = venusSky;
            RenderSettings.sun = dirLight;
            venusEnv.ApplySkybox();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.80f, 0.60f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.44f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.23f);
            RenderSettings.ambientIntensity = 1.12f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.60f, 0.44f, 0.25f);
            RenderSettings.fogDensity = 0.009f;

            return venusEnv;
        }

        static Material BuildOrLoadVenusSkyMaterial(string assetPath, Color tint, float exposure)
        {
            string dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir))
            {
                string parentDir = Path.GetDirectoryName(dir).Replace('\\', '/');
                string leaf = Path.GetFileName(dir);
                if (!AssetDatabase.IsValidFolder(parentDir))
                {
                    AssetDatabase.CreateFolder("Assets", "Art");
                }
                AssetDatabase.CreateFolder(parentDir, leaf);
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Material sourceClouds = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VenusSkybox/M_Venus_Clouds.mat");
            if (sourceClouds != null && sourceClouds.shader != null)
            {
                if (mat == null)
                {
                    mat = new Material(sourceClouds);
                    AssetDatabase.CreateAsset(mat, assetPath);
                }
                else
                {
                    mat.shader = sourceClouds.shader;
                    mat.CopyPropertiesFromMaterial(sourceClouds);
                }
                if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", tint);
                if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposure);
                if (mat.HasProperty("_Breathe")) mat.SetFloat("_Breathe", 1f);
            }
            else
            {
                Shader proc = Shader.Find("Skybox/Procedural") ?? Shader.Find("Skybox/Panoramic");
                if (mat == null)
                {
                    mat = new Material(proc);
                    AssetDatabase.CreateAsset(mat, assetPath);
                }
                else if (proc != null)
                {
                    mat.shader = proc;
                }
                if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", new Color(0.95f, 0.72f, 0.36f, 1f));
                if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", new Color(0.55f, 0.38f, 0.20f, 1f));
                if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 1.35f);
                if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposure);
                if (mat.HasProperty("_SunSize")) mat.SetFloat("_SunSize", 0.08f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void SeatVisualOnFloor(Transform visual, float floorWorldY)
        {
            if (visual == null) return;
            Physics.SyncTransforms();
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            bool hasBounds = false;
            float minY = float.PositiveInfinity;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Bounds b = renderers[i].bounds;
                if (b.size.sqrMagnitude < 1e-9f) continue;
                if (b.min.y < minY) minY = b.min.y;
                hasBounds = true;
            }

            if (hasBounds)
            {
                float deltaY = floorWorldY - minY;
                if (Mathf.Abs(deltaY) > 0.0005f)
                {
                    Vector3 p = visual.position;
                    p.y += deltaY;
                    visual.position = p;
                }
            }
        }

        static void CreatePointLight(string name, Transform parent, Vector3 pos, Color col, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static void AttachHandrailCoverZone(Dictionary<string, GameObject> instanceMap, string instanceId, string zoneId)
        {
            if (!instanceMap.TryGetValue(instanceId, out GameObject railGo) || railGo == null) return;
            var zone = railGo.GetComponent<LowClearanceCoverZone>() ?? railGo.AddComponent<LowClearanceCoverZone>();
            zone.zoneId = zoneId;
            zone.clearanceMeters = 0.038f;
            zone.maxProtectedGlueHeight = 0.028f;
            zone.localCenter = new Vector3(0f, 0.019f, 0f);
            zone.localSize = new Vector3(0.44f, 0.038f, 0.08f);
        }

        static BioRefugeSource WireBioRefuge(
            Dictionary<string, GameObject> instanceMap, string instanceId, BioRefugeKind kind, float radius)
        {
            if (!instanceMap.TryGetValue(instanceId, out GameObject go) || go == null)
                return null;

            var src = go.GetComponent<BioRefugeSource>() ?? go.AddComponent<BioRefugeSource>();
            src.Configure(kind, radius);
            src.RefugeActive = true;

            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            trigger.center = new Vector3(0f, kind == BioRefugeKind.Greenhouse ? 0.70f : 0.16f, 0f);
            return src;
        }

        static GameObject SpawnPlayerGlue(Transform parent, Vector3 spawnPos, Dictionary<string, Material> mats)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Glue_Player.prefab");
            GameObject glue;
            if (prefab != null)
            {
                glue = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                glue.transform.SetParent(parent, false);
                glue.transform.position = spawnPos;
            }
            else
            {
                glue = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glue.name = "Glue_Player";
                glue.transform.SetParent(parent, false);
                glue.transform.position = spawnPos;
                glue.transform.localScale = Vector3.one * 0.06f;
                glue.GetComponent<Renderer>().sharedMaterial = mats["glue_fallback"];
                glue.AddComponent<GlueMorphController>();
            }

            if (glue.GetComponent<CleanerBotGlueTarget>() == null)
                glue.AddComponent<CleanerBotGlueTarget>();
            if (glue.GetComponent<GlueViscoelasticBody>() == null)
                glue.AddComponent<GlueViscoelasticBody>();

            if (UnityEngine.Object.FindFirstObjectByType<Camera>() == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(parent, false);
                camGo.transform.position = spawnPos + new Vector3(-0.35f, 0.25f, 0.35f);
                camGo.transform.LookAt(BpToUnityPosition(-7.0f, -4.5f, 0.6f));
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            return glue;
        }

        static CoffeeBoostController WireCoffeeBoost(
            Dictionary<string, GameObject> instanceMap, GameObject playerGlue)
        {
            if (!instanceMap.TryGetValue("T2_coffee_dispenser", out GameObject dispGo) || dispGo == null)
                return null;

            GameObject spout = new GameObject("H22_CoffeeSpout");
            spout.transform.SetParent(dispGo.transform, false);
            spout.transform.localPosition = new Vector3(0f, 0.20f, 0.16f);

            var trigger = dispGo.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.20f, 0.10f);
            trigger.radius = 0.36f;

            var boost = dispGo.GetComponent<CoffeeBoostController>() ?? dispGo.AddComponent<CoffeeBoostController>();
            boost.playerGlue = playerGlue != null ? playerGlue.transform : null;
            boost.glueLocomotion = playerGlue != null ? playerGlue.GetComponentInChildren<GlueSurfaceLocomotion>() : null;
            boost.glueViscoelasticBody = playerGlue != null ? playerGlue.GetComponentInChildren<GlueViscoelasticBody>() : null;
            boost.dispenserSpout = spout.transform;
            boost.contactTriggerRadius = 0.36f;
            boost.speedMultiplier = CoffeeBoostModel.DefaultSpeedMultiplier;
            boost.volumeBonus = CoffeeBoostModel.DefaultVolumeBonus;
            boost.durationSeconds = CoffeeBoostModel.DefaultDurationSeconds;
            boost.decaySeconds = CoffeeBoostModel.DefaultDecaySeconds;
            return boost;
        }

        static CoffeePuddleLure WireCoffeePuddleLure(
            Dictionary<string, GameObject> instanceMap,
            GameObject playerGlue,
            CoffeeBoostController coffeeBoost,
            MagneticCleanerBot cleanerBot)
        {
            GameObject puddleGo = null;
            if (!instanceMap.TryGetValue("T2_puddle_decoy", out puddleGo))
                instanceMap.TryGetValue("T2_coffee_puddle", out puddleGo);
            if (puddleGo == null) return null;

            var lure = puddleGo.GetComponent<CoffeePuddleLure>() ?? puddleGo.AddComponent<CoffeePuddleLure>();
            lure.playerGlue = playerGlue != null ? playerGlue.transform : null;
            lure.coffeeBoostController = coffeeBoost;
            lure.magneticCleanerBot = cleanerBot;
            lure.puddleVisual = puddleGo.transform;
            lure.puddleRenderer = puddleGo.GetComponentInChildren<Renderer>();
            lure.lureDurationSeconds = 9.0f;
            lure.playerTriggerRadius = 0.45f;
            lure.requiresCaffeine = true;
            return lure;
        }

        static StainlessCupReflectionGag WireStainlessCupGag(
            Dictionary<string, GameObject> instanceMap, GameObject playerGlue)
        {
            if (!instanceMap.TryGetValue("T2_coffee_cup_RF2", out GameObject cupGo) || cupGo == null)
                return null;

            var refl = cupGo.GetComponent<ReflectiveSurface>() ?? cupGo.AddComponent<ReflectiveSurface>();
            refl.id = ReflectiveSurfaceId.RF2;
            refl.noticeDistance = 0.42f;
            refl.doubleSided = true;
            refl.reflective = true;

            var gag = cupGo.GetComponent<StainlessCupReflectionGag>() ?? cupGo.AddComponent<StainlessCupReflectionGag>();
            gag.playerGlue = playerGlue != null ? playerGlue.transform : null;
            gag.glueViscoelasticBody = playerGlue != null ? playerGlue.GetComponentInChildren<GlueViscoelasticBody>() : null;
            gag.cupRenderer = cupGo.GetComponentInChildren<Renderer>();
            gag.triggerDistance = 0.42f;
            gag.lookDotThreshold = 0.45f;
            return gag;
        }

        static MagneticCleanerBot BuildMagneticCleanerBot(
            Dictionary<string, object> bp, Transform parent, GameObject playerGlue, Transform entryReset, Dictionary<string, Material> mats)
        {
            var wpPositions = new List<Vector3>();
            float speed = 0.25f;
            float pauseS = 1.5f;
            float senseR = 0.80f;

            var annotations = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            if (annotations != null)
            {
                var patrols = GetList(annotations, "cleaner_patrols");
                if (patrols.Count > 0 && patrols[0] is Dictionary<string, object> patrol)
                {
                    speed = GetFloat(patrol, "speed", 0.25f);
                    pauseS = GetFloat(patrol, "pause_s", 1.5f);
                    senseR = GetFloat(patrol, "sense_radius", 0.80f);
                    foreach (var pt in GetList(patrol, "points"))
                    {
                        if (pt is List<object> arr && arr.Count >= 3)
                            wpPositions.Add(BpToUnityPosition(ToFloat(arr[0]), ToFloat(arr[1]), ToFloat(arr[2])));
                    }
                }
            }

            if (wpPositions.Count < 2)
            {
                wpPositions.Clear();
                wpPositions.Add(BpToUnityPosition(-5.5f, -2.2f, 0f));
                wpPositions.Add(BpToUnityPosition(-5.5f, -4.2f, 0f));
            }

            GameObject wpGroup = new GameObject("MagneticCleaner_PatrolWaypoints");
            wpGroup.transform.SetParent(parent, false);
            var wpTransforms = new List<Transform>();
            for (int i = 0; i < wpPositions.Count; i++)
            {
                GameObject wp = new GameObject($"Patrol_WP_{i + 1}");
                wp.transform.SetParent(wpGroup.transform, false);
                wp.transform.position = wpPositions[i];
                wpTransforms.Add(wp.transform);
            }

            GameObject botGo = new GameObject("MagneticCleanerBot_CoinVie");
            botGo.transform.SetParent(parent, false);
            botGo.transform.position = wpPositions[0];
            if (wpPositions.Count > 1)
            {
                Vector3 dir = wpPositions[1] - wpPositions[0];
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-4f)
                    botGo.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            GameObject visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(botGo.transform, false);

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/CleanerBot/Prop_CleanerBot.fbx");
            float lampHeight = 0.165f;
            if (fbx != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.transform.SetParent(visualRoot.transform, false);
                // Prop_CleanerBot.fbx is authored in Blender Z-up (-Y forward); -90 deg X seats it flat on Unity Y-up deck.
                model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                model.transform.localPosition = Vector3.zero;
                SeatVisualOnFloor(model.transform, botGo.transform.position.y);
            }
            else
            {
                GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                chassis.name = "Chassis";
                chassis.transform.SetParent(visualRoot.transform, false);
                chassis.transform.localPosition = new Vector3(0f, 0.078f, 0f);
                chassis.transform.localScale = new Vector3(0.46f, 0.078f, 0.46f);
                chassis.GetComponent<Renderer>().sharedMaterial = mats["cleaner_body"];
                UnityEngine.Object.DestroyImmediate(chassis.GetComponent<Collider>());
            }

            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "StatusLamp";
            dome.transform.SetParent(visualRoot.transform, false);
            dome.transform.localPosition = new Vector3(0f, lampHeight, 0.08f);
            dome.transform.localScale = new Vector3(0.06f, 0.045f, 0.06f);
            Renderer lampRend = dome.GetComponent<Renderer>();
            lampRend.sharedMaterial = mats["cleaner_lamp"];
            UnityEngine.Object.DestroyImmediate(dome.GetComponent<Collider>());

            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = "MagneticSuctionCone";
            cone.transform.SetParent(visualRoot.transform, false);
            cone.transform.localPosition = new Vector3(0f, 0.05f, 0.32f);
            cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cone.transform.localScale = new Vector3(0.34f, 0.24f, 0.10f);
            Renderer coneRend = cone.GetComponent<Renderer>();
            coneRend.sharedMaterial = mats["suction_cone"];
            coneRend.enabled = false;
            UnityEngine.Object.DestroyImmediate(cone.GetComponent<Collider>());

            var botCol = botGo.AddComponent<CapsuleCollider>();
            botCol.center = new Vector3(0f, 0.065f, 0f);
            botCol.radius = 0.16f;
            botCol.height = 0.13f;

            var bot = botGo.AddComponent<MagneticCleanerBot>();
            bot.patrolWaypoints = wpTransforms;
            bot.patrolSpeed = speed;
            bot.waypointPauseSeconds = pauseS;
            bot.senseRadius = senseR;
            bot.glueTarget = playerGlue != null ? playerGlue.transform : null;
            bot.glueTargetState = playerGlue != null ? playerGlue.GetComponent<CleanerBotGlueTarget>() : null;
            bot.glueMorph = playerGlue != null ? playerGlue.GetComponent<GlueMorphController>() : null;
            bot.cradleResetPoint = entryReset;
            bot.visualRoot = visualRoot.transform;
            bot.statusLampRenderer = lampRend;
            bot.suctionConeRenderer = coneRend;

            bot.humAudioSource = AddSpatialAudio(botGo, "Assets/Audio/Robots/SFX_Cleaner_Hum.wav", loop: true, volume: 0.28f, playOnAwake: true);
            bot.suctionAudioSource = AddSpatialAudio(botGo, "Assets/Audio/Robots/SFX_Cleaner_Suction.wav", loop: true, volume: 0.40f, playOnAwake: false);

            return bot;
        }

        static PipCompanion BuildPipCompanion(
            Dictionary<string, object> bp, Transform parent,
            Transform greenhouseTarget, Transform handrailTarget, Transform labR12Target,
            Dictionary<string, Material> mats)
        {
            Vector3 pipPos = BpToUnityPosition(-7.0f, -5.84f, 2.25f);
            var annotations = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            if (annotations != null)
            {
                var cues = GetList(annotations, "pip_cues");
                if (cues.Count > 0 && cues[0] is Dictionary<string, object> cue)
                {
                    Vector3 p = GetVec3(cue, "pos");
                    if (p.sqrMagnitude > 0.01f) pipPos = BpToUnityPosition(p.x, p.y, p.z);
                }
            }

            GameObject pipGo = new GameObject("Pip_CP04_Companion");
            pipGo.transform.SetParent(parent, false);
            pipGo.transform.position = pipPos;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb_30cm";
            orb.transform.SetParent(pipGo.transform, false);
            orb.transform.localScale = Vector3.one * 0.30f;
            orb.GetComponent<Renderer>().sharedMaterial = mats["pip_orb"];
            UnityEngine.Object.DestroyImmediate(orb.GetComponent<Collider>());

            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lens.name = "OpticalLens";
            lens.transform.SetParent(orb.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.44f);
            lens.transform.localScale = new Vector3(0.38f, 0.38f, 0.22f);
            Renderer lensRend = lens.GetComponent<Renderer>();
            lensRend.sharedMaterial = mats["pip_lens"];
            UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());

            GameObject lightGo = new GameObject("Pip_GoldenPulseLight");
            lightGo.transform.SetParent(orb.transform, false);
            Light pulseLight = lightGo.AddComponent<Light>();
            pulseLight.type = LightType.Point;
            pulseLight.color = new Color(1.00f, 0.84f, 0.36f);
            pulseLight.intensity = 1.4f;
            pulseLight.range = 2.8f;

            LineRenderer beam = pipGo.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.025f;
            beam.endWidth = 0.008f;
            beam.sharedMaterial = mats["pip_lens"];
            beam.startColor = new Color(1f, 0.86f, 0.38f, 0.7f);
            beam.endColor = new Color(1f, 0.86f, 0.38f, 0.05f);
            beam.enabled = false;

            var pip = pipGo.AddComponent<PipCompanion>();
            pip.hasBioBubble = false; // Canon: Pip NEVER has a bio refuge bubble.
            pip.orbVisual = orb.transform;
            pip.lensRenderer = lensRend;
            pip.pulseLight = pulseLight;
            pip.guidanceBeam = beam;
            pip.plantRefugeTarget = greenhouseTarget;
            pip.handrailSafeTarget = handrailTarget;
            pip.labR12BeaconTarget = labR12Target;

            AudioSource voice = pipGo.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.playOnAwake = false;
            voice.volume = 0.50f;
            voice.minDistance = 0.8f;
            voice.maxDistance = 10f;
            pip.voiceAudioSource = voice;
            pip.friendlyClips = LoadClips(new[]
            {
                "Assets/Audio/Robots/SFX_Guardian_Friendly.wav",
                "Assets/Audio/Robots/SFX_Guardian_Affirm.wav",
                "Assets/Audio/Robots/SFX_Guardian_Curious.wav"
            });
            pip.alertClips = LoadClips(new[]
            {
                "Assets/Audio/Robots/SFX_Guardian_Alert.wav"
            });

            return pip;
        }

        static TableauFlowManager BuildTableauFlowManager(
            Transform parent, Transform playerGlue, Transform exitBeacon)
        {
            GameObject flowGo = new GameObject("Tableau02_FlowManager");
            flowGo.transform.SetParent(parent, false);
            var flow = flowGo.AddComponent<TableauFlowManager>();
            flow.currentTableauNumber = 2;
            flow.playerGlue = playerGlue;
            flow.exitTriggerPoint = exitBeacon;
            flow.exitTriggerRadius = 0.85f;
            flow.autoLoadNextOnExit = false; // Tableau 3 not built yet; ready to enable once added.
            return flow;
        }

        static void BuildTableau02Director(
            Transform parent,
            Transform playerGlue,
            Transform entrySpawn,
            PipCompanion pip,
            MagneticCleanerBot cleanerBot,
            BioRefugeSource entryRefuge,
            BioRefugeSource greenhouseRefuge,
            CoffeeBoostController coffeeBoost,
            CoffeePuddleLure puddleLure,
            StainlessCupReflectionGag cupGag,
            VenusSkyEnvironment venusEnv,
            TableauFlowManager flowManager,
            Transform labR12Beacon,
            List<TableauBeatDefinition> beats)
        {
            GameObject dirGo = new GameObject("Tableau02_Director");
            dirGo.transform.SetParent(parent, false);

            var director = dirGo.AddComponent<Tableau02Director>();
            director.playerGlue = playerGlue;
            director.entrySpawnPoint = entrySpawn;
            director.pipCompanion = pip;
            director.magneticCleanerBot = cleanerBot;
            director.entryBioPlantRefuge = entryRefuge;
            director.greenhouseBioRefuge = greenhouseRefuge;
            director.coffeeBoostController = coffeeBoost;
            director.coffeePuddleLure = puddleLure;
            director.stainlessCupGag = cupGag;
            director.venusSkyEnvironment = venusEnv;
            director.tableauFlowManager = flowManager;
            director.activeCrewShift = VenusWatch.Pause; // Quart 2 · Pause café / cartes / sport
            director.beats = beats;

            // Station ambience (Quart 2) + distant R-12 resonance toward Halden lab (+X).
            director.stationAmbienceSource = AddSpatialAudio(
                dirGo, "Assets/Audio/Ambience/AMB_Station_Base.wav", loop: true, volume: 0.28f, playOnAwake: true);
            director.stationAmbienceSource.spatialBlend = 0f;

            GameObject r12Audio = new GameObject("Audio_LabR12_Resonance");
            r12Audio.transform.SetParent(labR12Beacon, false);
            director.labR12ResonanceSource = AddSpatialAudio(
                r12Audio, "Assets/Audio/Ambience/AMB_R12_Resonance.wav", loop: true, volume: 0.24f, playOnAwake: true);

            // Quart 2 off-stage human gibberish (coffee break, card game laughter, sport chatter — non-intelligible).
            GameObject gibGo = new GameObject("Audio_HumanGibberish_Quart2_CoinVie");
            gibGo.transform.SetParent(dirGo.transform, false);
            gibGo.transform.position = BpToUnityPosition(-6.75f, -3.5f, 1.55f);
            AudioSource gib = gibGo.AddComponent<AudioSource>();
            gib.spatialBlend = 1f;
            gib.playOnAwake = false;
            gib.volume = 0.32f;
            gib.minDistance = 1.5f;
            gib.maxDistance = 12f;
            director.humanGibberishSource = gib;
            director.humanGibberishClips = LoadClips(new[]
            {
                "Assets/Audio/Voices/VO_CardsLaugh_Idris.wav",
                "Assets/Audio/Voices/VO_CardsLaugh_Mara.wav",
                "Assets/Audio/Voices/VO_WorkConversation_Soojin.wav",
                "Assets/Audio/Voices/VO_WorkConversation_Idris.wav",
                "Assets/Audio/Voices/VO_EndShiftFatigue_Soojin.wav"
            });
        }

        static List<TableauBeatDefinition> ParseBlueprintBeats(Dictionary<string, object> bp)
        {
            var list = new List<TableauBeatDefinition>();
            var tableau = bp.TryGetValue("tableau", out object tObj) ? tObj as Dictionary<string, object> : null;
            if (tableau == null) return list;
            foreach (var item in GetList(tableau, "beats"))
            {
                if (!(item is Dictionary<string, object> b)) continue;
                Vector3 posBp = GetVec3(b, "pos");
                list.Add(new TableauBeatDefinition
                {
                    number = Mathf.RoundToInt(GetFloat(b, "n", list.Count + 1)),
                    name = GetStr(b, "nom"),
                    unityPosition = BpToUnityPosition(posBp.x, posBp.y, posBp.z),
                    triggerRadius = 0.65f,
                    description = GetStr(b, "texte")
                });
            }
            return list;
        }

        // ---------- Verification ----------

        static bool VerifyInternal(bool openSceneIfNeeded, bool batchMode)
        {
            if (openSceneIfNeeded && SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", ScenePath))))
                {
                    Debug.LogError("[Tableau02Verify] Scene file does not exist yet: " + ScenePath);
                    return false;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var errors = new List<string>();

            // 1. Verify all 91 modular instances under Tableau02_ModularKit.
            GameObject kitRoot = GameObject.Find("Tableau02_ModularKit");
            if (kitRoot == null)
            {
                errors.Add("Missing Tableau02_ModularKit root object.");
            }
            else
            {
                var filters = kitRoot.GetComponentsInChildren<MeshFilter>(true);
                int missingMeshes = 0;
                int missingMaterials = 0;
                foreach (var mf in filters)
                {
                    if (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) missingMeshes++;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || mr.sharedMaterial == null) missingMaterials++;
                }
                if (filters.Length != 91)
                    errors.Add($"Expected 91 modular piece instances, found {filters.Length}.");
                if (missingMeshes > 0)
                    errors.Add($"Found {missingMeshes} instances with missing or empty meshes.");
                if (missingMaterials > 0)
                    errors.Add($"Found {missingMaterials} instances with missing materials.");
            }

            // 2. Verify exact 3.8 cm clearance under T2_rail_floor_W and T2_rail_floor_E.
            foreach (string railId in new[] { "T2_rail_floor_W", "T2_rail_floor_E" })
            {
                GameObject rail = GameObject.Find(railId);
                if (rail == null)
                {
                    errors.Add($"Missing floor IVA handrail instance: {railId}.");
                    continue;
                }
                if (rail.GetComponent<LowClearanceCoverZone>() == null)
                    errors.Add($"{railId} is missing LowClearanceCoverZone.");

                var boxes = rail.GetComponents<BoxCollider>();
                if (boxes.Length < 3)
                {
                    errors.Add($"{railId} should have 3 colliders (bar + 2 feet) preserving 3.8 cm clearance, found {boxes.Length}.");
                }
                else
                {
                    bool foundClearBar = false;
                    foreach (var bc in boxes)
                    {
                        float bottomY = bc.center.y - bc.size.y * 0.5f;
                        if (Mathf.Abs(bottomY - 0.038f) < 0.002f) foundClearBar = true;
                    }
                    if (!foundClearBar)
                        errors.Add($"{railId}: top bar collider does not preserve 3.8 cm clearance above floor.");
                }
            }

            // 3. Verify BioRefuges: T2_bioplant_entry (1.0 m) & T2_mini_greenhouse (Greenhouse, 2.5 m).
            GameObject entryPlant = GameObject.Find("T2_bioplant_entry");
            var entryRefuge = entryPlant != null ? entryPlant.GetComponent<BioRefugeSource>() : null;
            if (entryRefuge == null || !entryRefuge.RefugeActive || Mathf.Abs(entryRefuge.Radius - 1.0f) > 0.05f)
                errors.Add("T2_bioplant_entry is missing an active 1.0 m BioRefugeSource.");

            GameObject greenhouse = GameObject.Find("T2_mini_greenhouse");
            var ghRefuge = greenhouse != null ? greenhouse.GetComponent<BioRefugeSource>() : null;
            if (ghRefuge == null || !ghRefuge.RefugeActive || ghRefuge.Kind != BioRefugeKind.Greenhouse || Mathf.Abs(ghRefuge.Radius - 2.5f) > 0.05f)
                errors.Add("T2_mini_greenhouse is missing an active Greenhouse BioRefugeSource (radius 2.5 m).");

            // 4. Verify CoffeeBoostController on T2_coffee_dispenser.
            GameObject dispenser = GameObject.Find("T2_coffee_dispenser");
            var boost = dispenser != null ? dispenser.GetComponent<CoffeeBoostController>() : null;
            if (boost == null || Mathf.Abs(boost.speedMultiplier - 1.5f) > 0.01f)
                errors.Add("T2_coffee_dispenser is missing CoffeeBoostController (x1.5 speed).");

            // 5. Verify CoffeePuddleLure on T2_puddle_decoy.
            GameObject puddle = GameObject.Find("T2_puddle_decoy");
            var lure = puddle != null ? puddle.GetComponent<CoffeePuddleLure>() : null;
            if (lure == null || lure.lureDurationSeconds < 8f || lure.lureDurationSeconds > 10f)
                errors.Add("T2_puddle_decoy is missing CoffeePuddleLure (8-10 s duration).");

            // 6. Verify StainlessCupReflectionGag on T2_coffee_cup_RF2.
            GameObject cup = GameObject.Find("T2_coffee_cup_RF2");
            var gag = cup != null ? cup.GetComponent<StainlessCupReflectionGag>() : null;
            if (gag == null)
                errors.Add("T2_coffee_cup_RF2 is missing StainlessCupReflectionGag.");

            // 7. Verify MagneticCleanerBot.
            var bot = UnityEngine.Object.FindFirstObjectByType<MagneticCleanerBot>();
            if (bot == null || bot.patrolWaypoints == null || bot.patrolWaypoints.Count < 2)
                errors.Add("MagneticCleanerBot missing or has fewer than 2 patrol waypoints.");

            // 8. Verify Pip (CP-04) has NO bio bubble.
            var pip = UnityEngine.Object.FindFirstObjectByType<PipCompanion>();
            if (pip == null || pip.hasBioBubble)
                errors.Add("PipCompanion missing or violates canon (hasBioBubble must be false).");

            // 9. Verify Tableau02Director has all 7 beats and Quart 2 (Pause).
            var director = UnityEngine.Object.FindFirstObjectByType<Tableau02Director>();
            if (director == null || director.beats == null || director.beats.Count != 7)
                errors.Add("Tableau02Director missing or does not have all 7 blueprint beats.");
            else if (director.activeCrewShift != VenusWatch.Pause)
                errors.Add("Tableau02Director should use Quart 2 (VenusWatch.Pause).");

            // 10. Verify TableauFlowManager.
            var flow = UnityEngine.Object.FindFirstObjectByType<TableauFlowManager>();
            if (flow == null)
                errors.Add("TableauFlowManager is missing from Tableau 2 scene.");

            if (errors.Count == 0)
            {
                Debug.Log("[Tableau02Verify] PASS — 91 instances, 0 missing meshes, 3.8 cm IVA handrail clearance verified (W & E), CoffeeBoost + CoffeePuddleLure + RF2 Gag + 2.5 m Greenhouse Refuge + MagneticCleanerBot + Pip (CP-04) + 7-beat Director + FlowManager ready.");
                return true;
            }

            foreach (string err in errors) Debug.LogError("[Tableau02Verify] FAIL: " + err);
            return false;
        }

        // ---------- Helpers ----------

        static AudioSource AddSpatialAudio(GameObject go, string clipPath, bool loop, float volume, bool playOnAwake)
        {
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            src.loop = loop;
            src.volume = volume;
            src.playOnAwake = playOnAwake;
            src.spatialBlend = 1f;
            src.minDistance = 0.8f;
            src.maxDistance = 10f;
            return src;
        }

        static AudioClip[] LoadClips(string[] paths)
        {
            var list = new List<AudioClip>();
            foreach (string p in paths)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            int slash = assetPath.LastIndexOf('/');
            string parent = assetPath.Substring(0, slash);
            string name = assetPath.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static List<object> GetList(Dictionary<string, object> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out object v) && v is List<object> l ? l : new List<object>();
        }

        static string GetStr(Dictionary<string, object> dict, string key, string fallback = "")
        {
            return dict != null && dict.TryGetValue(key, out object v) && v != null ? v.ToString() : fallback;
        }

        static float GetFloat(Dictionary<string, object> dict, string key, float fallback = 0f)
        {
            return dict != null && dict.TryGetValue(key, out object v) && v != null ? ToFloat(v) : fallback;
        }

        static Vector3 GetVec3(Dictionary<string, object> dict, string key)
        {
            var l = GetList(dict, key);
            if (l.Count < 3) return Vector3.zero;
            return new Vector3(ToFloat(l[0]), ToFloat(l[1]), ToFloat(l[2]));
        }

        static float ToFloat(object o)
        {
            if (o is double d) return (float)d;
            if (o is long l) return l;
            if (o is float f) return f;
            if (o is int i) return i;
            return float.TryParse(o?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ? parsed : 0f;
        }

        // ---------- Minimal Self-Contained JSON Parser ----------

        static class MiniJson
        {
            public static object Parse(string json)
            {
                if (string.IsNullOrEmpty(json)) return null;
                int i = 0;
                return ParseValue(json, ref i);
            }

            static void SkipWs(string s, ref int i)
            {
                while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            }

            static object ParseValue(string s, ref int i)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) return null;
                char c = s[i];
                if (c == '{') return ParseObject(s, ref i);
                if (c == '[') return ParseArray(s, ref i);
                if (c == '"') return ParseString(s, ref i);
                if (c == 't') { i += 4; return true; }
                if (c == 'f') { i += 5; return false; }
                if (c == 'n') { i += 4; return null; }
                return ParseNumber(s, ref i);
            }

            static Dictionary<string, object> ParseObject(string s, ref int i)
            {
                var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                i++;
                while (i < s.Length)
                {
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == '}') { i++; break; }
                    string key = ParseString(s, ref i);
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ':') i++;
                    dict[key] = ParseValue(s, ref i);
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ',') i++;
                }
                return dict;
            }

            static List<object> ParseArray(string s, ref int i)
            {
                var list = new List<object>();
                i++;
                while (i < s.Length)
                {
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ']') { i++; break; }
                    list.Add(ParseValue(s, ref i));
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ',') i++;
                }
                return list;
            }

            static string ParseString(string s, ref int i)
            {
                var sb = new StringBuilder();
                i++;
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') break;
                    if (c == '\\' && i < s.Length)
                    {
                        char e = s[i++];
                        switch (e)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (i + 4 <= s.Length)
                                {
                                    sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                                    i += 4;
                                }
                                break;
                            default: sb.Append(e); break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            static double ParseNumber(string s, ref int i)
            {
                int start = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E'))
                    i++;
                double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double val);
                return val;
            }
        }
    }
}
