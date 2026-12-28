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
using StationInvaders.Morphing;
using StationInvaders.Tableau01;
using StationInvaders.VenusSkybox;

namespace StationInvaders.EditorTools
{
    /// <summary>
    /// Blueprint-driven Unity Editor scene builder and verifier for Tableau 1 ("Sortir du sas de collecte").
    /// Reads LevelDesign/tableau-01/level.blueprint.json and kit.catalogue.json, converts Z-up meters
    /// to Unity Y-up left-handed coordinates, syncs all 21 modular greybox pieces into Unity Mesh/Prefab
    /// assets, instantiates all 68 pieces with exact colliders (preserving 3.8 cm IVA handrail clearance),
    /// and wires golden-amber Venus lighting, MagneticCleanerBot, PipCompanion (CP-04), BioRefugeSource,
    /// and Tableau01Director.
    /// </summary>
    public static class Tableau01Builder
    {
        const string ScenePath = "Assets/Scenes/Tableau01_SasDeCollecte.unity";
        const string ArtRoot = "Assets/Art/LevelDesign/Tableau01";
        const string MeshDir = ArtRoot + "/Meshes";
        const string MatDir = ArtRoot + "/Materials";
        const string PrefabDir = ArtRoot + "/Prefabs";

        const string BlueprintRelPath = "../../LevelDesign/tableau-01/level.blueprint.json";
        const string CatalogueRelPath = "../../LevelDesign/tableau-01/kit.catalogue.json";
        const string GreyboxPiecesRelPath = "../../LevelDesign/tableau-01/greybox/pieces";

        // ---------- Menu Items & Batchmode Entry Points ----------

        [MenuItem("Station Invaders/Build Tableau 1 (Sas de collecte)")]
        public static void BuildTableau01()
        {
            BuildInternal(batchMode: false);
        }

        public static void BuildTableau01Batch()
        {
            bool ok = BuildInternal(batchMode: true);
            if (!ok) EditorApplication.Exit(1);
        }

        [MenuItem("Station Invaders/Verify Tableau 1")]
        public static void VerifyTableau01()
        {
            VerifyInternal(openSceneIfNeeded: true, batchMode: false);
        }

        public static void VerifyTableau01Batch()
        {
            bool ok = VerifyInternal(openSceneIfNeeded: true, batchMode: true);
            if (!ok) EditorApplication.Exit(1);
        }

        // ---------- Coordinate Conversion (Z-up RH -> Unity Y-up LH) ----------

        /// <summary>
        /// Converts a blueprint Z-up right-handed position (x, y, z) in meters
        /// to Unity Y-up left-handed coordinates (x, z, y):
        ///   +X = toward Halden lab / nave
        ///   +Y = up (floor at y = 0)
        ///   +Z = toward Venus panoramic bay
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

            // R_bp = Rz * Ry * Rx
            float[,] rx = { { 1, 0, 0 }, { 0, cx, -sx }, { 0, sx, cx } };
            float[,] ry = { { cy, 0, sy }, { 0, 1, 0 }, { -sy, 0, cy } };
            float[,] rz = { { cz, -sz, 0 }, { sz, cz, 0 }, { 0, 0, 1 } };
            float[,] rbp = Mul3(rz, Mul3(ry, rx));

            // M swaps row/col 1 and 2: R_u[i,j] = R_bp[swap(i), swap(j)]
            int[] map = { 0, 2, 1 };
            Vector3 colY = new Vector3(rbp[map[0], map[1]], rbp[map[1], map[1]], rbp[map[2], map[1]]);
            Vector3 colZ = new Vector3(rbp[map[0], map[2]], rbp[map[1], map[2]], rbp[map[2], map[2]]);
            return Quaternion.LookRotation(colZ.normalized, colY.normalized);
        }

        static float[,] Mul3(float[,] a, float[,] b)
        {
            float[,] c = new float[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    c[i, j] = a[i, 0] * b[0, j] + a[i, 1] * b[1, j] + a[i, 2] * b[2, j];
            return c;
        }

        // ---------- Main Build Pipeline ----------

        static bool BuildInternal(bool batchMode)
        {
            string bpPath = Path.GetFullPath(Path.Combine(Application.dataPath, BlueprintRelPath));
            string catPath = Path.GetFullPath(Path.Combine(Application.dataPath, CatalogueRelPath));
            string objDir = Path.GetFullPath(Path.Combine(Application.dataPath, GreyboxPiecesRelPath));

            if (!File.Exists(bpPath) || !File.Exists(catPath))
            {
                Debug.LogError("[Tableau01Builder] Missing blueprint or catalogue JSON: " + bpPath);
                return false;
            }

            var bp = MiniJson.Parse(File.ReadAllText(bpPath, Encoding.UTF8)) as Dictionary<string, object>;
            var cat = MiniJson.Parse(File.ReadAllText(catPath, Encoding.UTF8)) as Dictionary<string, object>;
            if (bp == null || cat == null)
            {
                Debug.LogError("[Tableau01Builder] Failed to parse blueprint or catalogue JSON.");
                return false;
            }

            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Art");
            EnsureFolder("Assets/Art/LevelDesign");
            EnsureFolder(ArtRoot);
            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);
            EnsureFolder(PrefabDir);

            // 1. Build URP materials matching "familier, mais inconfortable" (+10% cartoon saturation).
            var materials = CreateUrpMaterials();

            // 2. Sync OBJ meshes -> Unity Mesh .asset + modular Prefabs with accurate colliders.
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
                    Debug.LogError("[Tableau01Builder] Missing greybox OBJ: " + objPath);
                    return false;
                }

                Mesh mesh = SyncObjToUnityMeshAsset(objPath, prefabName);
                Material mat = PickMaterialForPrefab(prefabName, layer, materials);
                GameObject prefab = BuildModularPrefab(prefabName, layer, pDict, mesh, mat);
                prefabMap[prefabName] = prefab;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Create clean Tableau 1 scene.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 4. Golden-amber Venusian sky & Quart 1 (Travail / labo) crew-shift lighting (no solar cycle).
            VenusSkyEnvironment venusEnv = BuildVenusLighting();

            // 5. Instantiate all 68 modular pieces from level.blueprint.json.
            GameObject kitRoot = new GameObject("Tableau01_ModularKit");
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
                    Debug.LogError("[Tableau01Builder] Prefab not found for piece: " + id + " -> " + prefabName);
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

            // 6. Wire LowClearanceCoverZone (3.8 cm clearance) onto T1_rail_wall_S and T1_rail_wall_N.
            AttachHandrailCoverZone(instanceMap, "T1_rail_wall_S", "sous_poignee_iva_S");
            AttachHandrailCoverZone(instanceMap, "T1_rail_wall_N", "sous_poignee_iva_N");

            // 7. Wire Biological Refuge trigger onto T1_bioplant.
            BioRefugeSource bioRefuge = WireBioRefuge(bp, instanceMap);

            // 8. Spawn points & R-12 beacon target.
            GameObject gameplayRoot = new GameObject("Tableau01_Gameplay");
            var beats = ParseBlueprintBeats(bp);
            Vector3 spawnPos = beats.Count > 0 ? beats[0].unityPosition + new Vector3(0f, 0.04f, 0f) : new Vector3(-12.3f, 1.24f, 0f);
            GameObject cradleSpawnGo = new GameObject("Spawn_Cradle_Beat1");
            cradleSpawnGo.transform.SetParent(gameplayRoot.transform, false);
            cradleSpawnGo.transform.position = spawnPos;

            GameObject labR12Beacon = new GameObject("Target_Lab_R12_Beacon");
            labR12Beacon.transform.SetParent(gameplayRoot.transform, false);
            labR12Beacon.transform.position = BpToUnityPosition(-10f, -1f, 8.5f);

            // 9. Place Player Glue (reuse Glue_Player.prefab if available, else clean fallback).
            GameObject playerGlue = SpawnPlayerGlue(gameplayRoot.transform, spawnPos, materials);

            // 10. Place Magnetic Cleaner Robot AI with blueprint patrol waypoints.
            MagneticCleanerBot cleanerBot = BuildMagneticCleanerBot(
                bp, gameplayRoot.transform, playerGlue, cradleSpawnGo.transform, materials);

            // 11. Place Pip (Comp/Guardian CP-04) in T1_pip_niche.
            Transform plantTransform = instanceMap.TryGetValue("T1_bioplant", out GameObject plantGo) ? plantGo.transform : null;
            Transform safeRailTransform = instanceMap.TryGetValue("T1_rail_wall_S", out GameObject railSGo) ? railSGo.transform : null;
            PipCompanion pip = BuildPipCompanion(
                bp, gameplayRoot.transform, plantTransform, safeRailTransform, labR12Beacon.transform, materials);

            // 12. Build Tableau01Director (7 beats + Quart 1 ambience + human gibberish hooks).
            BuildTableau01Director(
                gameplayRoot.transform, playerGlue.transform, cradleSpawnGo.transform,
                pip, cleanerBot, bioRefuge, venusEnv, labR12Beacon.transform, beats);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("[Tableau01Builder] Failed to save scene: " + ScenePath);
                return false;
            }

            Debug.Log($"[Tableau01Builder] Built Tableau 1 scene at {ScenePath} with {instanceMap.Count} modular instances and {beats.Count} beats.");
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

            // Split vertices per triangle for crisp flat-shaded modular greybox normals.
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
            root.isStatic = true;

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
            var fp = catPiece.TryGetValue("footprint", out object fpObj) ? fpObj as Dictionary<string, object> : null;
            Vector3 bpMin = fp != null ? GetVec3(fp, "min") : Vector3.zero;
            Vector3 bpMax = fp != null ? GetVec3(fp, "max") : Vector3.one * 0.1f;

            // 1. IVA Handrails: 2 foot colliders + 1 bar collider starting at y = 0.038 m -> exact 3.8 cm gap!
            if (prefabName.Contains("Handrail_IVA"))
            {
                const float under = 0.038f;
                const float foot = 0.03f;
                AddBpBoxCollider(root, new Vector3(bpMin.x, bpMin.y, bpMin.z), new Vector3(bpMin.x + foot, bpMax.y, under));
                AddBpBoxCollider(root, new Vector3(bpMax.x - foot, bpMin.y, bpMin.z), new Vector3(bpMax.x, bpMax.y, under));
                AddBpBoxCollider(root, new Vector3(bpMin.x, bpMin.y, under), new Vector3(bpMax.x, bpMax.y, bpMax.z));
                return;
            }

            // 2. Sample Cradle: 4 leg colliders + 1 deck collider so dessous_berceau (0.98 m) stays open!
            if (prefabName.Contains("Cradle_Sample"))
            {
                const float leg = 0.08f;
                const float deck = 0.05f;
                float[] xs = { bpMin.x, bpMax.x - leg };
                float[] ys = { bpMin.y, bpMax.y - leg };
                foreach (float sx in xs)
                    foreach (float sy in ys)
                        AddBpBoxCollider(root, new Vector3(sx, sy, bpMin.z), new Vector3(sx + leg, sy + leg, bpMax.z - deck));
                AddBpBoxCollider(root, new Vector3(bpMin.x, bpMin.y, bpMax.z - deck), bpMax);
                return;
            }

            // 3. Hollow airlock shells & hatch rings: non-convex MeshCollider so the doorway stays passable.
            if (prefabName.Contains("Airlock_Shell") || prefabName.Contains("Hatch_Ring"))
            {
                var mc = root.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = false;
                return;
            }

            // 4. Standard solid modular piece: BoxCollider from catalogue footprint.
            AddBpBoxCollider(root, bpMin, bpMax);
        }

        static void AddBpBoxCollider(GameObject go, Vector3 bpMin, Vector3 bpMax)
        {
            Vector3 uMin = BpToUnityPosition(bpMin.x, bpMin.y, bpMin.z);
            Vector3 uMax = BpToUnityPosition(bpMax.x, bpMax.y, bpMax.z);
            Vector3 min = Vector3.Min(uMin, uMax);
            Vector3 max = Vector3.Max(uMin, uMax);

            var box = go.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = Vector3.Max(max - min, new Vector3(0.005f, 0.005f, 0.005f));
        }

        // ---------- URP Materials ("familier, mais inconfortable", +10% cartoon saturation) ----------

        static Dictionary<string, Material> CreateUrpMaterials()
        {
            var map = new Dictionary<string, Material>(StringComparer.Ordinal);
            map["structural"] = MakeUrpMat("M_T1_Structural_Slate", "#7A8794", 0.32f, 0.35f);
            map["grate"] = MakeUrpMat("M_T1_Structural_Grate", "#596470", 0.45f, 0.55f);
            map["architectural"] = MakeUrpMat("M_T1_Archi_WarmCream", "#D9CDB8", 0.25f, 0.10f);
            map["wood"] = MakeUrpMat("M_T1_Archi_OiledWood", "#A86C3E", 0.35f, 0.05f);
            map["handrail"] = MakeUrpMat("M_T1_Archi_HandrailAmber", "#E3A739", 0.52f, 0.30f);
            map["dressing"] = MakeUrpMat("M_T1_Dress_HaldenTeal", "#3D9A8B", 0.40f, 0.15f);
            map["bioplant"] = MakeUrpMat("M_T1_Dress_BioPlant", "#3BB364", 0.48f, 0.05f, "#1E6B3A", 0.45f);
            map["lamp"] = MakeUrpMat("M_T1_Dress_LampGold", "#F5BE49", 0.65f, 0.10f, "#FFB838", 2.4f);
            map["pip_orb"] = MakeUrpMat("M_T1_Pip_Orb", "#ECE8DE", 0.62f, 0.25f);
            map["pip_lens"] = MakeUrpMat("M_T1_Pip_LensGold", "#FFCA45", 0.85f, 0.10f, "#FFBF30", 2.2f);
            map["cleaner_body"] = MakeUrpMat("M_T1_Cleaner_Body", "#45505C", 0.45f, 0.40f);
            map["cleaner_lamp"] = MakeUrpMat("M_T1_Cleaner_Lamp", "#48C7B8", 0.80f, 0.10f, "#48C7B8", 1.8f);
            map["suction_cone"] = MakeUrpTransparentMat("M_T1_Cleaner_SuctionCone", new Color(1f, 0.62f, 0.18f, 0.22f));
            map["glue_fallback"] = MakeUrpTransparentMat("M_T1_Glue_VenusCloud", new Color(0.95f, 0.82f, 0.45f, 0.78f));
            return map;
        }

        static Material PickMaterialForPrefab(string prefabName, string layer, Dictionary<string, Material> mats)
        {
            if (prefabName.Contains("Grate")) return mats["grate"];
            if (prefabName.Contains("Wall_Panel_Wood")) return mats["wood"];
            if (prefabName.Contains("Handrail_IVA")) return mats["handrail"];
            if (prefabName.Contains("BioPlant")) return mats["bioplant"];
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
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Lighting, Gameplay & Actors ----------

        static VenusSkyEnvironment BuildVenusLighting()
        {
            GameObject lightRoot = new GameObject("Tableau01_Lighting_VenusQuart1");

            // Directional golden-amber bay light from +Z (Venus panoramic bay) toward -Z. No solar day-night cycle.
            GameObject dirGo = new GameObject("Directional_VenusBay_Amber");
            dirGo.transform.SetParent(lightRoot.transform, false);
            dirGo.transform.rotation = Quaternion.Euler(32f, 162f, 0f);
            Light bayLight = dirGo.AddComponent<Light>();
            bayLight.type = LightType.Directional;
            bayLight.color = new Color(1.00f, 0.78f, 0.44f);
            bayLight.intensity = 1.45f;
            bayLight.shadows = LightShadows.Soft;

            // Two warm interior work lights (Quart 1 · Travail / labo) within budget.
            CreatePointLight("Light_Airlock_Cradle", lightRoot.transform, BpToUnityPosition(-12.25f, 0f, 2.25f), new Color(1.00f, 0.88f, 0.68f), 2.0f, 6.0f);
            CreatePointLight("Light_Threshold_Refuge", lightRoot.transform, BpToUnityPosition(-9.6f, -0.8f, 2.35f), new Color(0.95f, 0.90f, 0.74f), 2.2f, 7.0f);

            Material venusSky = BuildOrLoadVenusSkyMaterial(
                "Assets/Art/Materials/MAT_VenusSky_Quart1.mat",
                new Color(1.00f, 0.90f, 0.72f, 1f),
                1.18f);

            VenusSkyEnvironment venusEnv = lightRoot.AddComponent<VenusSkyEnvironment>();
            venusEnv.bayLight = bayLight;
            venusEnv.watch = VenusWatch.Travail;
            venusEnv.skyboxMaterial = venusSky;
            RenderSettings.skybox = venusSky;
            RenderSettings.sun = bayLight;
            venusEnv.ApplySkybox();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.62f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.41f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.19f);
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.46f, 0.26f);
            RenderSettings.fogDensity = 0.010f;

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
            var zone = railGo.AddComponent<LowClearanceCoverZone>();
            zone.zoneId = zoneId;
            zone.clearanceMeters = 0.038f;
            zone.maxProtectedGlueHeight = 0.028f;
            zone.localCenter = new Vector3(0f, 0.019f, 0f);
            zone.localSize = new Vector3(0.44f, 0.038f, 0.08f);
        }

        static BioRefugeSource WireBioRefuge(Dictionary<string, object> bp, Dictionary<string, GameObject> instanceMap)
        {
            if (!instanceMap.TryGetValue("T1_bioplant", out GameObject plantGo) || plantGo == null) return null;

            float radius = 1.0f;
            var ann = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            var refuges = ann != null ? GetList(ann, "bio_refuges") : null;
            if (refuges != null && refuges.Count > 0 && refuges[0] is Dictionary<string, object> r0)
            {
                radius = GetFloat(r0, "radius", 1.0f);
            }

            BioRefugeSource refuge = plantGo.GetComponent<BioRefugeSource>() ?? plantGo.AddComponent<BioRefugeSource>();
            refuge.Configure(BioRefugeKind.BioPlant, radius);
            refuge.RefugeActive = true;

            GameObject trigGo = new GameObject("BioRefuge_Trigger");
            trigGo.transform.SetParent(plantGo.transform, false);
            trigGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            SphereCollider trig = trigGo.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = radius;

            return refuge;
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

            // Ensure a main camera exists if Glue_Player prefab did not bring one.
            if (UnityEngine.Object.FindFirstObjectByType<Camera>() == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(parent, false);
                camGo.transform.position = spawnPos + new Vector3(-0.35f, 0.22f, -0.25f);
                camGo.transform.LookAt(BpToUnityPosition(-10.5f, 0f, 0.3f));
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            return glue;
        }

        static MagneticCleanerBot BuildMagneticCleanerBot(
            Dictionary<string, object> bp, Transform parent, GameObject playerGlue, Transform cradleReset, Dictionary<string, Material> mats)
        {
            var ann = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            var patrols = ann != null ? GetList(ann, "cleaner_patrols") : null;

            var waypoints = new List<Vector3>();
            float speed = 0.25f;
            float pauseS = 1.5f;
            float senseR = 0.8f;

            if (patrols != null && patrols.Count > 0 && patrols[0] is Dictionary<string, object> p0)
            {
                speed = GetFloat(p0, "speed", 0.25f);
                pauseS = GetFloat(p0, "pause_s", 1.5f);
                senseR = GetFloat(p0, "sense_radius", 0.8f);
                var pts = GetList(p0, "points");
                foreach (var ptObj in pts)
                {
                    if (ptObj is List<object> arr && arr.Count >= 3)
                        waypoints.Add(BpToUnityPosition(ToFloat(arr[0]), ToFloat(arr[1]), ToFloat(arr[2])));
                }
            }
            if (waypoints.Count == 0)
            {
                waypoints.Add(BpToUnityPosition(-10.5f, -1.8f, 0f));
                waypoints.Add(BpToUnityPosition(-10.5f, 1.8f, 0f));
            }

            GameObject patrolRoot = new GameObject("MagneticCleanerBot_PatrolWaypoints");
            patrolRoot.transform.SetParent(parent, false);
            var wpTransforms = new List<Transform>();
            for (int i = 0; i < waypoints.Count; i++)
            {
                GameObject wpGo = new GameObject($"WP_PatrouilleSeuil_{i:00}");
                wpGo.transform.SetParent(patrolRoot.transform, false);
                wpGo.transform.position = waypoints[i];
                wpTransforms.Add(wpGo.transform);
            }

            GameObject botGo = new GameObject("RobotNettoyeurMagnetique");
            botGo.transform.SetParent(parent, false);
            botGo.transform.position = waypoints[0];
            if (waypoints.Count > 1)
            {
                Vector3 dir = waypoints[1] - waypoints[0];
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-4f) botGo.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            // Visual chassis: reuse Prop_CleanerBot.fbx if available, otherwise clean disc placeholder.
            GameObject visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(botGo.transform, false);
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Props/CleanerBot/Prop_CleanerBot.fbx");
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
                GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "ChassisDisc";
                disc.transform.SetParent(visualRoot.transform, false);
                disc.transform.localPosition = new Vector3(0f, 0.078f, 0f);
                disc.transform.localScale = new Vector3(0.46f, 0.078f, 0.46f);
                disc.GetComponent<Renderer>().sharedMaterial = mats["cleaner_body"];
            }

            // Status lamp on top.
            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "StatusLamp";
            lamp.transform.SetParent(visualRoot.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 0.165f, 0.10f);
            lamp.transform.localScale = Vector3.one * 0.055f;
            UnityEngine.Object.DestroyImmediate(lamp.GetComponent<Collider>());
            Renderer lampRenderer = lamp.GetComponent<Renderer>();
            lampRenderer.sharedMaterial = mats["cleaner_lamp"];

            // Telegraphed magnetic suction cone in front of intake.
            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = "MagneticSuctionCone";
            cone.transform.SetParent(visualRoot.transform, false);
            cone.transform.localPosition = new Vector3(0f, 0.06f, 0.42f);
            cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cone.transform.localScale = new Vector3(0.42f, 0.28f, 0.12f);
            UnityEngine.Object.DestroyImmediate(cone.GetComponent<Collider>());
            Renderer coneRenderer = cone.GetComponent<Renderer>();
            coneRenderer.sharedMaterial = mats["suction_cone"];
            coneRenderer.enabled = false;

            // Audio sources.
            AudioSource humAudio = AddSpatialAudio(botGo, "Assets/Audio/SFX/SFX_RobotNettoyeur_Bourdonnement_Loop.wav", loop: true, volume: 0.28f, playOnAwake: true);
            AudioSource suctionAudio = AddSpatialAudio(botGo, "Assets/Audio/SFX/SFX_RobotNettoyeur_Aspiration_Loop.wav", loop: true, volume: 0.45f, playOnAwake: false);

            var ai = botGo.AddComponent<MagneticCleanerBot>();
            ai.patrolWaypoints = wpTransforms;
            ai.glueTarget = playerGlue != null ? playerGlue.transform : null;
            ai.glueTargetState = playerGlue != null ? playerGlue.GetComponent<CleanerBotGlueTarget>() : null;
            ai.glueMorph = playerGlue != null ? playerGlue.GetComponent<GlueMorphController>() : null;
            ai.cradleResetPoint = cradleReset;
            ai.patrolSpeed = speed;
            ai.waypointPauseSeconds = pauseS;
            ai.senseRadius = senseR;
            ai.visualRoot = visualRoot.transform;
            ai.statusLampRenderer = lampRenderer;
            ai.suctionConeRenderer = coneRenderer;
            ai.humAudioSource = humAudio;
            ai.suctionAudioSource = suctionAudio;

            return ai;
        }

        static PipCompanion BuildPipCompanion(
            Dictionary<string, object> bp, Transform parent, Transform plantTarget, Transform railTarget, Transform labR12Target, Dictionary<string, Material> mats)
        {
            Vector3 pipPos = BpToUnityPosition(-11.78f, -2.0f, 2.25f);
            var ann = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            var cues = ann != null ? GetList(ann, "pip_cues") : null;
            if (cues != null && cues.Count > 0 && cues[0] is Dictionary<string, object> c0)
            {
                Vector3 p = GetVec3(c0, "pos");
                pipPos = BpToUnityPosition(p.x, p.y, p.z);
            }

            GameObject pipGo = new GameObject("Pip_Guardian_CP04");
            pipGo.transform.SetParent(parent, false);
            pipGo.transform.position = pipPos;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orb_30cm";
            orb.transform.SetParent(pipGo.transform, false);
            orb.transform.localScale = Vector3.one * 0.30f;
            orb.GetComponent<Renderer>().sharedMaterial = mats["pip_orb"];

            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lens.name = "OpticalLens";
            lens.transform.SetParent(orb.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.42f);
            lens.transform.localScale = new Vector3(0.42f, 0.42f, 0.25f);
            UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());
            Renderer lensRend = lens.GetComponent<Renderer>();
            lensRend.sharedMaterial = mats["pip_lens"];

            GameObject lightGo = new GameObject("Pip_PulseLight");
            lightGo.transform.SetParent(orb.transform, false);
            Light pulseLight = lightGo.AddComponent<Light>();
            pulseLight.type = LightType.Point;
            pulseLight.color = new Color(1.00f, 0.80f, 0.30f);
            pulseLight.intensity = 1.4f;
            pulseLight.range = 3.5f;

            LineRenderer beam = pipGo.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.035f;
            beam.endWidth = 0.14f;
            beam.material = mats["pip_lens"];
            beam.enabled = false;

            AudioSource pipAudio = pipGo.AddComponent<AudioSource>();
            pipAudio.spatialBlend = 1f;
            pipAudio.playOnAwake = false;
            pipAudio.volume = 0.55f;

            var pip = pipGo.AddComponent<PipCompanion>();
            pip.hasBioBubble = false;
            pip.orbVisual = orb.transform;
            pip.lensRenderer = lensRend;
            pip.pulseLight = pulseLight;
            pip.guidanceBeam = beam;
            pip.plantRefugeTarget = plantTarget;
            pip.handrailSafeTarget = railTarget;
            pip.labR12BeaconTarget = labR12Target;
            pip.voiceAudioSource = pipAudio;
            pip.friendlyClips = LoadClips(new[]
            {
                "Assets/Audio/Voices/PIP_Friendly_01.wav",
                "Assets/Audio/Voices/PIP_Friendly_02.wav"
            });
            pip.alertClips = LoadClips(new[]
            {
                "Assets/Audio/Voices/PIP_Alert_01.wav",
                "Assets/Audio/Voices/PIP_Alert_02.wav"
            });

            return pip;
        }

        static void BuildTableau01Director(
            Transform parent, Transform playerGlue, Transform cradleSpawn, PipCompanion pip,
            MagneticCleanerBot cleanerBot, BioRefugeSource bioRefuge, VenusSkyEnvironment venusEnv,
            Transform labR12Beacon, List<TableauBeatDefinition> beats)
        {
            GameObject dirGo = new GameObject("Tableau01_Director");
            dirGo.transform.SetParent(parent, false);

            var director = dirGo.AddComponent<Tableau01Director>();
            director.playerGlue = playerGlue;
            director.cradleSpawnPoint = cradleSpawn;
            director.pipCompanion = pip;
            director.magneticCleanerBot = cleanerBot;
            director.plantBioRefuge = bioRefuge;
            director.venusSkyEnvironment = venusEnv;
            director.activeCrewShift = VenusWatch.Travail;
            director.beats = beats;

            // Station ambience (2D loop).
            GameObject ambGo = new GameObject("Audio_Ambience_NefTerminus");
            ambGo.transform.SetParent(dirGo.transform, false);
            AudioSource amb = ambGo.AddComponent<AudioSource>();
            amb.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Nef_Terminus_Venus_Loop.wav");
            amb.loop = true;
            amb.spatialBlend = 0f;
            amb.volume = 0.30f;
            director.stationAmbienceSource = amb;

            // Soft R-12 resonance calling from high in the Halden lab.
            AudioSource res = AddSpatialAudio(labR12Beacon.gameObject, "Assets/Audio/SFX/SFX_R12_Resonance_Douce.wav", loop: true, volume: 0.32f, playOnAwake: true);
            res.maxDistance = 18f;
            director.labR12ResonanceSource = res;

            // Off-stage human gibberish source beyond the Halden lab threshold (+X).
            GameObject gibGo = new GameObject("Audio_HumanGibberish_LabHalden");
            gibGo.transform.SetParent(dirGo.transform, false);
            gibGo.transform.position = BpToUnityPosition(-6.5f, 0.2f, 1.55f);
            AudioSource gib = gibGo.AddComponent<AudioSource>();
            gib.spatialBlend = 1f;
            gib.playOnAwake = false;
            gib.volume = 0.30f;
            gib.minDistance = 1.5f;
            gib.maxDistance = 12f;
            director.humanGibberishSource = gib;
            director.humanGibberishClips = LoadClips(new[]
            {
                "Assets/Audio/Voices/VO_WorkConversation_Idris.wav",
                "Assets/Audio/Voices/VO_WorkConversation_Mara.wav",
                "Assets/Audio/Voices/VO_WorkConversation_Soojin.wav",
                "Assets/Audio/Voices/VO_CardsLaugh_Idris.wav",
                "Assets/Audio/Voices/VO_CardsLaugh_Mara.wav",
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
                    Debug.LogError("[Tableau01Verify] Scene does not exist yet: " + ScenePath);
                    return false;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var errors = new List<string>();
            GameObject kitRoot = GameObject.Find("Tableau01_ModularKit");
            int instanceCount = 0;
            int missingMeshCount = 0;

            if (kitRoot == null)
            {
                errors.Add("Missing Tableau01_ModularKit root.");
            }
            else
            {
                foreach (Transform layerGroup in kitRoot.transform)
                {
                    foreach (Transform piece in layerGroup)
                    {
                        instanceCount++;
                        var mf = piece.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0)
                            missingMeshCount++;
                    }
                }
            }

            if (instanceCount != 68) errors.Add($"Expected 68 modular instances, found {instanceCount}.");
            if (missingMeshCount > 0) errors.Add($"Found {missingMeshCount} instances with missing meshes.");

            // Verify exact 3.8 cm clearance under T1_rail_wall_S and T1_rail_wall_N.
            foreach (string railId in new[] { "T1_rail_wall_S", "T1_rail_wall_N" })
            {
                GameObject rail = GameObject.Find(railId);
                if (rail == null)
                {
                    errors.Add($"Missing IVA handrail instance: {railId}.");
                    continue;
                }
                var zone = rail.GetComponent<LowClearanceCoverZone>();
                if (zone == null || Mathf.Abs(zone.clearanceMeters - 0.038f) > 0.001f)
                    errors.Add($"{railId}: LowClearanceCoverZone missing or clearance != 0.038 m.");

                var boxes = rail.GetComponents<BoxCollider>();
                if (boxes.Length < 3)
                {
                    errors.Add($"{railId}: expected 3 BoxColliders (2 feet + 1 bar) to preserve 3.8 cm clearance, found {boxes.Length}.");
                }
                else
                {
                    // Check bar collider starts at y = 0.038 m (bottom >= 0.0375 m) and covers center x = 0.
                    bool foundClearBar = false;
                    foreach (var b in boxes)
                    {
                        float minY = b.center.y - b.size.y * 0.5f;
                        if (Mathf.Abs(b.center.x) < 0.05f && minY >= 0.0375f) foundClearBar = true;
                    }
                    if (!foundClearBar) errors.Add($"{railId}: top bar collider does not preserve 3.8 cm clearance above floor.");
                }
            }

            // Verify BioRefuge on T1_bioplant.
            GameObject plant = GameObject.Find("T1_bioplant");
            var refuge = plant != null ? plant.GetComponent<BioRefugeSource>() : null;
            if (refuge == null || !refuge.RefugeActive)
                errors.Add("T1_bioplant is missing an active BioRefugeSource.");

            // Verify MagneticCleanerBot.
            var bot = UnityEngine.Object.FindFirstObjectByType<MagneticCleanerBot>();
            if (bot == null || bot.patrolWaypoints == null || bot.patrolWaypoints.Count < 2)
                errors.Add("MagneticCleanerBot missing or has fewer than 2 patrol waypoints.");

            // Verify Pip (CP-04) has NO bio bubble.
            var pip = UnityEngine.Object.FindFirstObjectByType<PipCompanion>();
            if (pip == null || pip.hasBioBubble)
                errors.Add("PipCompanion missing or violates canon (hasBioBubble must be false).");

            // Verify Tableau01Director has all 7 beats.
            var director = UnityEngine.Object.FindFirstObjectByType<Tableau01Director>();
            if (director == null || director.beats == null || director.beats.Count != 7)
                errors.Add("Tableau01Director missing or does not have all 7 blueprint beats.");

            if (errors.Count == 0)
            {
                Debug.Log("[Tableau01Verify] PASS — 68 instances, 0 missing meshes, 3.8 cm IVA handrail clearance verified, BioRefuge + MagneticCleanerBot + Pip (CP-04) + 7-beat Director ready.");
                return true;
            }

            foreach (string err in errors) Debug.LogError("[Tableau01Verify] FAIL: " + err);
            return false;
        }

        // ---------- Helpers ----------

        static AudioSource AddSpatialAudio(GameObject go, string clipPath, bool loop, float volume, bool playOnAwake)
        {
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            src.loop = loop;
            src.spatialBlend = 1f;
            src.volume = volume;
            src.playOnAwake = playOnAwake;
            src.minDistance = 0.6f;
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
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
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
            var list = GetList(dict, key);
            if (list.Count < 3) return Vector3.zero;
            return new Vector3(ToFloat(list[0]), ToFloat(list[1]), ToFloat(list[2]));
        }

        static float ToFloat(object o)
        {
            if (o is double d) return (float)d;
            if (o is long l) return l;
            if (o is int i) return i;
            if (o is float f) return f;
            return float.TryParse(o?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float r) ? r : 0f;
        }

        // ---------- Minimal Self-Contained JSON Parser ----------

        static class MiniJson
        {
            public static object Parse(string json)
            {
                if (string.IsNullOrEmpty(json)) return null;
                int idx = 0;
                return ParseValue(json, ref idx);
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
                i++; // '{'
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
                i++; // '['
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
                i++; // '"'
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') break;
                    if (c == '\\' && i < s.Length)
                    {
                        char esc = s[i++];
                        switch (esc)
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
                while (i < s.Length && "0123456789+-.eE".IndexOf(s[i]) >= 0) i++;
                string token = s.Substring(start, i - start);
                return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0.0;
            }
        }
    }
}
