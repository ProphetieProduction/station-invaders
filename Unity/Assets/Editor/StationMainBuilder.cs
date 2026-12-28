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
using StationInvaders.CleanerBot;
using StationInvaders.VenusSkybox;
using StationInvaders.BioRefuge;
using StationInvaders.Integration;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;
using StationInvaders.Tableau01;
using StationInvaders.Tableau02;

namespace StationInvaders.EditorTools
{
    /// <summary>
    /// Builds the unified, continuous, fully enclosed orbital space station map for Station Invaders:
    ///   Assets/Scenes/StationInvaders_Main.unity
    ///
    /// Layout (21.0 m long x 5.0 m deep x 3.8 m interior height, X in [-3.5, +17.5], Z in [-2.5, +2.5]):
    ///   - Sector A (Sas de collecte)        : X [-3.5, +3.5]  (Tableau 1 blueprint + offset (+10.5, 0, 0))
    ///   - Pressurized Bulkhead Archway A->B : X = +3.5
    ///   - Sector B (Coin vie & cafe)        : X [+3.5, +10.5] (Tableau 2 blueprint + offset (+13.5, 0, +4.0))
    ///   - Pressurized Bulkhead Archway B->C : X = +10.5
    ///   - Sector C (Couloir Halden & R-12)  : X [+10.5, +17.5](Tableau 3 blueprint + offset (+14.0, 0, +4.0))
    ///
    /// Wrapped in a complete pressurized hull: continuous deck, solid south bulkhead, north panoramic
    /// Venus observation viewports (9 framed bays), ribbed structural ceiling with ducts & light strips,
    /// west airlock bulkhead, east R-12 ascent hatch, and open pressurized inter-sector archways.
    /// </summary>
    public static class StationMainBuilder
    {
        public const string ScenePath = "Assets/Scenes/StationInvaders_Main.unity";

        const string HullArtRoot = "Assets/Art/LevelDesign/StationMain";
        const string HullMatDir = HullArtRoot + "/Materials";

        const string T1ArtRoot = "Assets/Art/LevelDesign/Tableau01";
        const string T2ArtRoot = "Assets/Art/LevelDesign/Tableau02";
        const string T3ArtRoot = "Assets/Art/LevelDesign/Tableau03";

        // Unified station hull extents (Unity world meters)
        public const float StationMinX = -3.5f;
        public const float StationMaxX = 17.5f;
        public const float StationMinZ = -2.5f;
        public const float StationMaxZ = 2.5f;
        public const float CeilingHeight = 3.8f;
        public const float ArchAB_X = 3.5f;
        public const float ArchBC_X = 10.5f;

        // Blueprint -> StationMain Unity offsets
        public static readonly Vector3 OffsetSectorA = new Vector3(10.5f, 0f, 0.0f);
        public static readonly Vector3 OffsetSectorB = new Vector3(13.5f, 0f, 4.0f);
        public static readonly Vector3 OffsetSectorC = new Vector3(14.0f, 0f, 4.0f);

        // ---------- Menu & Batch Entry Points ----------

        [MenuItem("Station Invaders/Build Main Station Scene")]
        public static void BuildStationMain()
        {
            BuildInternal(batchMode: false);
        }

        public static void BuildStationMainBatch()
        {
            bool ok = BuildInternal(batchMode: true);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Station Invaders/Verify Main Station Scene")]
        public static void VerifyStationMain()
        {
            VerifyInternal(openSceneIfNeeded: true, batchMode: false);
        }

        public static void VerifyStationMainBatch()
        {
            bool ok = VerifyInternal(openSceneIfNeeded: true, batchMode: true);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // ---------- Coordinate Conversion ----------

        public static Vector3 BpToUnityPosition(float x, float y, float z)
        {
            return new Vector3(x, z, y);
        }

        public static Vector3 BpToSectorUnity(Vector3 bpPos, Vector3 sectorOffset)
        {
            return BpToUnityPosition(bpPos.x, bpPos.y, bpPos.z) + sectorOffset;
        }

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
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Art");
            EnsureFolder("Assets/Art/LevelDesign");
            EnsureFolder(HullArtRoot);
            EnsureFolder(HullMatDir);
            EnsureFolder(T1ArtRoot);
            EnsureFolder(T1ArtRoot + "/Meshes");
            EnsureFolder(T1ArtRoot + "/Prefabs");
            EnsureFolder(T2ArtRoot);
            EnsureFolder(T2ArtRoot + "/Meshes");
            EnsureFolder(T2ArtRoot + "/Prefabs");
            EnsureFolder(T3ArtRoot);
            EnsureFolder(T3ArtRoot + "/Meshes");
            EnsureFolder(T3ArtRoot + "/Materials");
            EnsureFolder(T3ArtRoot + "/Prefabs");

            Dictionary<string, Material> mats = CreateStationMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Venus Skybox & Enclosed Interior Lighting
            VenusSkyEnvironment venusEnv = BuildStationLighting();

            // 2. Complete Enclosed Pressurized Space Station Hull (21m x 5m x 3.8m)
            GameObject hullRoot = BuildEnclosedStationHull(mats);

            // 3. Import & Assemble All 3 Continuous Sectors
            var secAInstances = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            var secBInstances = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            var secCInstances = new Dictionary<string, GameObject>(StringComparer.Ordinal);

            GameObject secARoot = BuildSectorFromBlueprint(
                "SectorA_SasDeCollecte",
                "../../LevelDesign/tableau-01/level.blueprint.json",
                "../../LevelDesign/tableau-01/greybox/pieces",
                T1ArtRoot,
                OffsetSectorA,
                mats,
                secAInstances,
                out Dictionary<string, object> bp1);

            GameObject secBRoot = BuildSectorFromBlueprint(
                "SectorB_CoinVieCafe",
                "../../LevelDesign/tableau-02/level.blueprint.json",
                "../../LevelDesign/tableau-02/greybox/pieces",
                T2ArtRoot,
                OffsetSectorB,
                mats,
                secBInstances,
                out Dictionary<string, object> bp2);

            GameObject secCRoot = BuildSectorFromBlueprint(
                "SectorC_CouloirHalden",
                "../../LevelDesign/tableau-03/level.blueprint.json",
                "../../LevelDesign/tableau-03/greybox/pieces",
                T3ArtRoot,
                OffsetSectorC,
                mats,
                secCInstances,
                out Dictionary<string, object> bp3);

            if (secARoot == null || secBRoot == null || secCRoot == null)
            {
                Debug.LogError("[StationMainBuilder] Failed to build one or more sectors.");
                return false;
            }

            // 4. Gameplay Root & Player Glue (6cm translucent golden-amber glue)
            GameObject gameplayRoot = new GameObject("StationMain_Gameplay");

            // Spawn point at Sector A H21 sample cradle threshold (clear sightline down the station)
            Vector3 glueSpawnPos = BpToSectorUnity(new Vector3(-11.6f, 0f, 1.23f), OffsetSectorA);
            GameObject cradleResetGo = new GameObject("SectorA_CradleResetPoint");
            cradleResetGo.transform.SetParent(gameplayRoot.transform, false);
            cradleResetGo.transform.position = glueSpawnPos;

            GameObject playerGlue = SpawnPlayerGlue(gameplayRoot.transform, glueSpawnPos, mats);

            // 5. Sector A Gameplay: 3.8 cm IVA Handrails, Jar Bio-Refuge, Flat CleanerBot, Pip CP-04
            AttachHandrailCoverZone(secAInstances, "T1_rail_wall_S", "SectorA_Rail_Wall_S");
            AttachHandrailCoverZone(secAInstances, "T1_rail_wall_N", "SectorA_Rail_Wall_N");
            WireBioRefuge(secAInstances, "T1_bioplant", BioRefugeKind.BioPlant, 1.0f);

            MagneticCleanerBot botA = BuildMagneticCleanerBot(
                "MagneticCleanerBot_Sas", bp1, OffsetSectorA, secARoot.transform, playerGlue, cradleResetGo.transform, mats);

            Transform t1PlantTf = secAInstances.TryGetValue("T1_bioplant", out GameObject p1) ? p1.transform : null;
            Transform t1RailTf = secAInstances.TryGetValue("T1_rail_wall_S", out GameObject r1) ? r1.transform : null;
            Transform r12TargetTf = hullRoot.transform.Find("Hull_EastBulkhead_R12/R12_AscentHatch");

            BuildPipCompanion("Pip_CP04_Sas", bp1, OffsetSectorA, secARoot.transform,
                t1PlantTf, t1RailTf, r12TargetTf, mats);

            // 6. Sector B Gameplay: 3.8 cm IVA Handrails, H22 Coffee Boost, Puddle Lure, RF2 Cup, H23 Greenhouse, Flat CleanerBot, Pip CP-04
            AttachHandrailCoverZone(secBInstances, "T2_rail_floor_W", "SectorB_Rail_Floor_W");
            AttachHandrailCoverZone(secBInstances, "T2_rail_floor_E", "SectorB_Rail_Floor_E");
            WireBioRefuge(secBInstances, "T2_mini_greenhouse", BioRefugeKind.Greenhouse, 2.5f);

            GameObject secBResetGo = new GameObject("SectorB_EntryResetPoint");
            secBResetGo.transform.SetParent(secBRoot.transform, false);
            secBResetGo.transform.position = BpToSectorUnity(new Vector3(-8.8f, -5.55f, 0.05f), OffsetSectorB);

            MagneticCleanerBot botB = BuildMagneticCleanerBot(
                "MagneticCleanerBot_CoinVie", bp2, OffsetSectorB, secBRoot.transform, playerGlue, secBResetGo.transform, mats);

            CoffeeBoostController coffeeBoost = WireCoffeeBoost(secBInstances, playerGlue);
            WireCoffeePuddleLure(secBInstances, playerGlue, coffeeBoost, botB);
            WireStainlessCupGag(secBInstances, playerGlue);

            Transform t2GreenTf = secBInstances.TryGetValue("T2_mini_greenhouse", out GameObject g2) ? g2.transform : null;
            Transform t2RailTf = secBInstances.TryGetValue("T2_rail_floor_W", out GameObject r2) ? r2.transform : null;
            BuildPipCompanion("Pip_CP04_CoinVie", bp2, OffsetSectorB, secBRoot.transform,
                t2GreenTf, t2RailTf, r12TargetTf, mats);

            // 7. Sector C Gameplay: 3.8 cm IVA Handrails, RF3 Halden Lab Case, Vertical Greenhouse (2.5m), Entry Plant, Flat CleanerBot, Pip CP-04
            AttachHandrailCoverZone(secCInstances, "T3_rail_floor_W", "SectorC_Rail_Floor_W");
            AttachHandrailCoverZone(secCInstances, "T3_rail_floor_E", "SectorC_Rail_Floor_E");
            WireBioRefuge(secCInstances, "T3_bioplant_entry", BioRefugeKind.BioPlant, 1.0f);
            WireBioRefuge(secCInstances, "T3_vertical_greenhouse", BioRefugeKind.Greenhouse, 2.5f);
            WireHaldenRF3Surface(secCInstances);

            GameObject secCResetGo = new GameObject("SectorC_EntryResetPoint");
            secCResetGo.transform.SetParent(secCRoot.transform, false);
            secCResetGo.transform.position = BpToSectorUnity(new Vector3(-3.0f, -2.68f, 0.05f), OffsetSectorC);

            MagneticCleanerBot botC = BuildMagneticCleanerBot(
                "MagneticCleanerBot_Halden", bp3, OffsetSectorC, secCRoot.transform, playerGlue, secCResetGo.transform, mats);

            Transform t3GreenTf = secCInstances.TryGetValue("T3_vertical_greenhouse", out GameObject g3) ? g3.transform : null;
            Transform t3RailTf = secCInstances.TryGetValue("T3_rail_floor_W", out GameObject r3) ? r3.transform : null;
            BuildPipCompanion("Pip_CP04_Halden", bp3, OffsetSectorC, secCRoot.transform,
                t3GreenTf, t3RailTf, r12TargetTf, mats);

            // 8. Save the historical scene without changing the player build.
            AssetDatabase.SaveAssets();
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("[StationMainBuilder] Failed to save scene: " + ScenePath);
                return false;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int totalPieces = secAInstances.Count + secBInstances.Count + secCInstances.Count;
            Debug.Log($"[StationMainBuilder] Built {ScenePath}: 3 continuous sectors ({secAInstances.Count} + {secBInstances.Count} + {secCInstances.Count} = {totalPieces} modular pieces), enclosed 21m x 5m x 3.8m pressurized hull, 3 flat cleaner bots, 4 bio-refuges, Venus Quart 1 skybox.");

            return VerifyInternal(openSceneIfNeeded: false, batchMode: batchMode);
        }

        // ---------- Enclosed Pressurized Station Hull ----------

        static GameObject BuildEnclosedStationHull(Dictionary<string, Material> mats)
        {
            GameObject hull = new GameObject("StationMain_PressurizedHull");
            float lenX = StationMaxX - StationMinX; // 21.0 m
            float midX = (StationMinX + StationMaxX) * 0.5f; // +7.0 m
            float depthZ = StationMaxZ - StationMinZ; // 5.0 m

            // --- A. Continuous Pressurized Floor Deck + Threshold Transitions ---
            GameObject deckRoot = new GameObject("Hull_FloorDeck");
            deckRoot.transform.SetParent(hull.transform, false);

            // Continuous structural sub-deck under entire 21m x 5m footprint (top at y = -0.025m, zero grate z-fighting)
            MakeBox("Deck_SubPlate_Continuous", deckRoot.transform,
                new Vector3(midX, -0.065f, 0f),
                new Vector3(lenX + 0.2f, 0.08f, depthZ + 0.2f),
                mats["hull_deck"], withCollider: true);

            // Flush threshold deck plates bridging the sector floor seams so there are zero cracks
            MakeBox("Deck_Seam_WestEnd", deckRoot.transform,
                new Vector3(-3.25f, -0.02f, 0f), new Vector3(0.52f, 0.04f, depthZ), mats["hull_trim"], withCollider: true);
            MakeBox("Deck_Seam_ArchAB", deckRoot.transform,
                new Vector3(3.5f, -0.02f, 0f), new Vector3(1.06f, 0.04f, depthZ), mats["hull_trim"], withCollider: true);
            MakeBox("Deck_Seam_ArchBC", deckRoot.transform,
                new Vector3(10.25f, -0.02f, 0f), new Vector3(0.56f, 0.04f, depthZ), mats["hull_trim"], withCollider: true);

            // Recessed center guide strip (subtle dark metal runner along walkway spine)
            MakeBox("Deck_SpineTrim_S", deckRoot.transform,
                new Vector3(midX, 0.003f, -1.42f), new Vector3(lenX - 0.6f, 0.006f, 0.06f), mats["hull_accent_amber"], withCollider: false);
            MakeBox("Deck_SpineTrim_N", deckRoot.transform,
                new Vector3(midX, 0.003f, 1.42f), new Vector3(lenX - 0.6f, 0.006f, 0.06f), mats["hull_accent_teal"], withCollider: false);

            // --- B. South Pressurized Hull Wall (Z = -2.50, full 21m x 3.85m, zero gaps) ---
            GameObject southRoot = new GameObject("Hull_SouthWall");
            southRoot.transform.SetParent(hull.transform, false);

            MakeBox("SouthWall_OuterHull", southRoot.transform,
                new Vector3(midX, CeilingHeight * 0.5f, StationMinZ - 0.09f),
                new Vector3(lenX + 0.36f, CeilingHeight + 0.16f, 0.18f),
                mats["hull_wall_cream"], withCollider: true);

            // Baseboard & crown metallic trim along full 21m south wall
            MakeBox("SouthWall_Baseboard", southRoot.transform,
                new Vector3(midX, 0.10f, StationMinZ + 0.03f),
                new Vector3(lenX, 0.20f, 0.06f),
                mats["hull_titanium"], withCollider: false);
            MakeBox("SouthWall_TopSoffit", southRoot.transform,
                new Vector3(midX, 3.45f, -2.22f),
                new Vector3(lenX, 0.72f, 0.56f),
                mats["hull_rib"], withCollider: false);

            // Sector A insulated south acoustic panels (since T1 blueprint had no south wall)
            for (int i = 0; i < 6; i++)
            {
                float px = -2.6f + i * 1.05f;
                MakeBox($"SouthWall_SecA_LowerPanel_{i}", southRoot.transform,
                    new Vector3(px, 0.75f, StationMinZ + 0.04f),
                    new Vector3(0.92f, 0.95f, 0.06f),
                    mats["wood"], withCollider: false);
                MakeBox($"SouthWall_SecA_UpperPanel_{i}", southRoot.transform,
                    new Vector3(px, 2.05f, StationMinZ + 0.04f),
                    new Vector3(0.92f, 1.35f, 0.06f),
                    mats["hull_wall_cream"], withCollider: false);
            }

            // Horizontal south conduit pipes running along Sector A
            MakeBox("SouthWall_Conduit_Low", southRoot.transform,
                new Vector3(0.0f, 1.30f, StationMinZ + 0.08f),
                new Vector3(6.6f, 0.055f, 0.055f),
                mats["hull_pipe_copper"], withCollider: false);
            MakeBox("SouthWall_Conduit_High", southRoot.transform,
                new Vector3(0.0f, 2.86f, StationMinZ + 0.08f),
                new Vector3(6.6f, 0.07f, 0.07f),
                mats["hull_duct"], withCollider: false);

            // --- C. North Pressurized Hull Wall with 9 Framed Panoramic Venus Viewports (Z = +2.50) ---
            GameObject northRoot = new GameObject("Hull_NorthWall");
            northRoot.transform.SetParent(hull.transform, false);

            float sillY = 0.85f;
            float headerY = 2.95f;
            float winH = headerY - sillY; // 2.10 m
            float winMidY = (sillY + headerY) * 0.5f; // 1.90 m

            // Continuous lower bulkhead dado wall (y = 0 .. 0.85)
            MakeBox("NorthWall_LowerDado", northRoot.transform,
                new Vector3(midX, sillY * 0.5f, StationMaxZ + 0.09f),
                new Vector3(lenX + 0.36f, sillY, 0.18f),
                mats["hull_wall_cream"], withCollider: true);

            // Continuous lower sill ledge & protective kickplate
            MakeBox("NorthWall_Baseboard", northRoot.transform,
                new Vector3(midX, 0.10f, StationMaxZ - 0.03f),
                new Vector3(lenX, 0.20f, 0.06f),
                mats["hull_titanium"], withCollider: false);
            MakeBox("NorthWall_SillLedge", northRoot.transform,
                new Vector3(midX, sillY - 0.03f, StationMaxZ - 0.02f),
                new Vector3(lenX, 0.08f, 0.26f),
                mats["hull_rib"], withCollider: true);

            // Continuous upper frieze header (y = 2.95 .. 3.85)
            float friezeH = CeilingHeight - headerY + 0.08f;
            MakeBox("NorthWall_UpperFrieze", northRoot.transform,
                new Vector3(midX, headerY + friezeH * 0.5f, StationMaxZ + 0.09f),
                new Vector3(lenX + 0.36f, friezeH, 0.18f),
                mats["hull_titanium"], withCollider: true);

            // Continuous upper viewport header beam
            MakeBox("NorthWall_HeaderBeam", northRoot.transform,
                new Vector3(midX, headerY + 0.03f, StationMaxZ - 0.02f),
                new Vector3(lenX, 0.10f, 0.26f),
                mats["hull_rib"], withCollider: false);

            // 3 wide panoramic viewport bays per sector (9 viewports total)
            float[] sectorStarts = { -3.5f, 3.5f, 10.5f };
            float[] localBayCenters = { 1.45f, 3.50f, 5.55f };
            float bayWidth = 1.62f;

            for (int s = 0; s < 3; s++)
            {
                float s0 = sectorStarts[s];
                // Build solid structural mullions between bays and at sector ends
                float[] pillarBounds =
                {
                    s0, s0 + localBayCenters[0] - bayWidth * 0.5f,
                    s0 + localBayCenters[0] + bayWidth * 0.5f, s0 + localBayCenters[1] - bayWidth * 0.5f,
                    s0 + localBayCenters[1] + bayWidth * 0.5f, s0 + localBayCenters[2] - bayWidth * 0.5f,
                    s0 + localBayCenters[2] + bayWidth * 0.5f, s0 + 7.0f
                };

                for (int p = 0; p < 4; p++)
                {
                    float x0 = pillarBounds[p * 2];
                    float x1 = pillarBounds[p * 2 + 1];
                    float pw = Mathf.Max(0.18f, x1 - x0);
                    float px = (x0 + x1) * 0.5f;
                    MakeBox($"NorthWall_Mullion_S{s}_P{p}", northRoot.transform,
                        new Vector3(px, winMidY, StationMaxZ + 0.06f),
                        new Vector3(pw, winH, 0.24f),
                        mats["hull_rib"], withCollider: true);
                }

                // Build each framed panoramic viewport bay with subtle tinted glass
                for (int b = 0; b < 3; b++)
                {
                    float bx = s0 + localBayCenters[b];
                    GameObject bayGo = new GameObject($"NorthViewport_S{s}_Bay{b}");
                    bayGo.transform.SetParent(northRoot.transform, false);

                    // Beveled titanium inner frame trim (left, right, top, bottom)
                    MakeBox("Frame_L", bayGo.transform,
                        new Vector3(bx - bayWidth * 0.5f + 0.03f, winMidY, StationMaxZ + 0.01f),
                        new Vector3(0.06f, winH, 0.28f), mats["hull_titanium"], withCollider: false);
                    MakeBox("Frame_R", bayGo.transform,
                        new Vector3(bx + bayWidth * 0.5f - 0.03f, winMidY, StationMaxZ + 0.01f),
                        new Vector3(0.06f, winH, 0.28f), mats["hull_titanium"], withCollider: false);
                    MakeBox("Frame_MidBar", bayGo.transform,
                        new Vector3(bx, winMidY + 0.38f, StationMaxZ + 0.06f),
                        new Vector3(bayWidth - 0.08f, 0.045f, 0.08f), mats["hull_titanium"], withCollider: false);

                    // Transparent Venus viewport glass pane (ShadowCastingMode.Off so Venus sunlight enters cleanly)
                    GameObject glass = MakeBox("ViewportGlass", bayGo.transform,
                        new Vector3(bx, winMidY, StationMaxZ + 0.11f),
                        new Vector3(bayWidth - 0.08f, winH - 0.04f, 0.018f),
                        mats["viewport_glass"], withCollider: true);
                    Renderer gr = glass.GetComponent<Renderer>();
                    if (gr != null)
                    {
                        gr.shadowCastingMode = ShadowCastingMode.Off;
                        gr.receiveShadows = false;
                    }

                    // Mark center viewport per sector as RF5 reflective glass
                    if (b == 1)
                    {
                        var rf = glass.AddComponent<ReflectiveSurface>();
                        rf.id = ReflectiveSurfaceId.RF5;
                        rf.noticeDistance = 0.55f;
                        rf.doubleSided = true;
                        rf.reflective = true;
                    }
                }
            }

            // --- D. Pressurized Ribbed Ceiling (y = 3.80 m) + Overhead Ducts & Emissive Light Strips ---
            GameObject ceilRoot = new GameObject("Hull_Ceiling");
            ceilRoot.transform.SetParent(hull.transform, false);

            // Solid pressurized ceiling slab (bottom face at y = 3.80 m)
            MakeBox("Ceiling_MainSlab", ceilRoot.transform,
                new Vector3(midX, CeilingHeight + 0.09f, 0f),
                new Vector3(lenX + 0.36f, 0.18f, depthZ + 0.36f),
                mats["hull_ceiling"], withCollider: true);

            // Longitudinal overhead ventilation ducts & central cable tray
            MakeBox("Ceiling_VentDuct_S", ceilRoot.transform,
                new Vector3(midX, CeilingHeight - 0.20f, -1.72f),
                new Vector3(lenX - 0.3f, 0.24f, 0.34f),
                mats["hull_duct"], withCollider: false);
            MakeBox("Ceiling_VentDuct_N", ceilRoot.transform,
                new Vector3(midX, CeilingHeight - 0.20f, 1.72f),
                new Vector3(lenX - 0.3f, 0.24f, 0.34f),
                mats["hull_duct"], withCollider: false);
            MakeBox("Ceiling_CenterSpine", ceilRoot.transform,
                new Vector3(midX, CeilingHeight - 0.08f, 0f),
                new Vector3(lenX - 0.2f, 0.12f, 0.42f),
                mats["hull_titanium"], withCollider: false);

            // Ribbed structural ring frames every 2.33 m along the 21 m station
            int ribCount = 10;
            for (int i = 0; i < ribCount; i++)
            {
                float rx = StationMinX + i * (lenX / (ribCount - 1));
                GameObject rib = new GameObject($"Ceiling_StructuralRib_{i:D2}");
                rib.transform.SetParent(ceilRoot.transform, false);

                // Overhead ceiling crossbeam
                MakeBox("TopBeam", rib.transform,
                    new Vector3(rx, CeilingHeight - 0.14f, 0f),
                    new Vector3(0.20f, 0.24f, depthZ),
                    mats["hull_rib"], withCollider: false);

                // Diagonal corner haunches (chamfered space-station profile)
                GameObject haunchS = MakeBox("Haunch_S", rib.transform,
                    new Vector3(rx, CeilingHeight - 0.42f, StationMinZ + 0.34f),
                    new Vector3(0.22f, 0.72f, 0.24f),
                    mats["hull_rib"], withCollider: false);
                haunchS.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);

                GameObject haunchN = MakeBox("Haunch_N", rib.transform,
                    new Vector3(rx, CeilingHeight - 0.42f, StationMaxZ - 0.34f),
                    new Vector3(0.22f, 0.72f, 0.24f),
                    mats["hull_rib"], withCollider: false);
                haunchN.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);

                // Recessed warm-white/amber light fixture between ribs
                if (i < ribCount - 1)
                {
                    float nextX = StationMinX + (i + 1) * (lenX / (ribCount - 1));
                    float lx = (rx + nextX) * 0.5f;
                    GameObject strip = MakeBox($"Ceiling_LightStrip_{i:D2}", ceilRoot.transform,
                        new Vector3(lx, CeilingHeight - 0.15f, 0f),
                        new Vector3(1.55f, 0.035f, 0.18f),
                        mats["ceiling_light"], withCollider: false);
                    Renderer sr = strip.GetComponent<Renderer>();
                    if (sr != null) sr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // --- E. Pressurized Inter-Sector Bulkhead Archways (X = +3.5 and X = +10.5) ---
            BuildBulkheadArchway(hull.transform, "Hull_Archway_AB", ArchAB_X, mats, accentTeal: false);
            BuildBulkheadArchway(hull.transform, "Hull_Archway_BC", ArchBC_X, mats, accentTeal: true);

            // --- F. West End Pressurized Bulkhead (X = -3.50) ---
            GameObject westRoot = new GameObject("Hull_WestBulkhead");
            westRoot.transform.SetParent(hull.transform, false);

            MakeBox("WestWall_SolidBulkhead", westRoot.transform,
                new Vector3(StationMinX - 0.09f, CeilingHeight * 0.5f, 0f),
                new Vector3(0.18f, CeilingHeight + 0.16f, depthZ + 0.36f),
                mats["hull_titanium"], withCollider: true);
            MakeBox("WestWall_TrimFrame", westRoot.transform,
                new Vector3(StationMinX + 0.04f, 1.6f, 0f),
                new Vector3(0.08f, 2.8f, 3.2f),
                mats["hull_rib"], withCollider: false);

            // --- G. East End Pressurized Bulkhead & R-12 Ascent Hatch (X = +17.50) ---
            GameObject eastRoot = new GameObject("Hull_EastBulkhead_R12");
            eastRoot.transform.SetParent(hull.transform, false);

            MakeBox("EastWall_SolidBulkhead", eastRoot.transform,
                new Vector3(StationMaxX + 0.09f, CeilingHeight * 0.5f, 0f),
                new Vector3(0.18f, CeilingHeight + 0.16f, depthZ + 0.36f),
                mats["hull_titanium"], withCollider: true);

            // Pressurized R-12 Ascent Hatch assembly at X = +17.40
            GameObject hatch = new GameObject("R12_AscentHatch");
            hatch.transform.SetParent(eastRoot.transform, false);
            hatch.transform.position = new Vector3(17.40f, 1.35f, 0.0f);

            // 4-piece recessed bulkhead doorframe + proud blast door leaves (zero coplanar Z-fighting)
            MakeBox("R12_DoorFrame_Back", hatch.transform,
                new Vector3(-0.02f, 0f, 0f), new Vector3(0.05f, 2.45f, 1.95f), mats["hull_titanium"], withCollider: true);
            MakeBox("R12_DoorFrame_JambS", hatch.transform,
                new Vector3(-0.09f, 0f, -0.89f), new Vector3(0.16f, 2.45f, 0.18f), mats["hull_rib"], withCollider: false);
            MakeBox("R12_DoorFrame_JambN", hatch.transform,
                new Vector3(-0.09f, 0f, 0.89f), new Vector3(0.16f, 2.45f, 0.18f), mats["hull_rib"], withCollider: false);
            MakeBox("R12_DoorFrame_Header", hatch.transform,
                new Vector3(-0.09f, 1.12f, 0f), new Vector3(0.16f, 0.24f, 1.95f), mats["hull_rib"], withCollider: false);
            MakeBox("R12_BlastDoor_Left", hatch.transform,
                new Vector3(-0.085f, -0.08f, -0.39f), new Vector3(0.06f, 2.02f, 0.74f), mats["r12_door"], withCollider: false);
            MakeBox("R12_BlastDoor_Right", hatch.transform,
                new Vector3(-0.085f, -0.08f, 0.39f), new Vector3(0.06f, 2.02f, 0.74f), mats["r12_door"], withCollider: false);
            MakeBox("R12_CenterSeal", hatch.transform,
                new Vector3(-0.125f, -0.08f, 0f), new Vector3(0.04f, 2.02f, 0.08f), mats["hull_titanium"], withCollider: false);

            // Glowing R-12 header status bar & side beacons
            GameObject r12Beacon = MakeBox("R12_HeaderBeacon", hatch.transform,
                new Vector3(-0.13f, 1.12f, 0f), new Vector3(0.05f, 0.12f, 1.15f), mats["r12_beacon"], withCollider: false);
            if (r12Beacon.GetComponent<Renderer>() != null)
                r12Beacon.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            MakeBox("R12_LadderRail_S", hatch.transform,
                new Vector3(-0.15f, 0.35f, -1.18f), new Vector3(0.05f, 2.95f, 0.05f), mats["handrail"], withCollider: false);
            MakeBox("R12_LadderRail_N", hatch.transform,
                new Vector3(-0.15f, 0.35f, 1.18f), new Vector3(0.05f, 2.95f, 0.05f), mats["handrail"], withCollider: false);

            // --- H. Ceiling Suspension Hangers for Sector C Elevated Conduit Bridge (y = 1.75 -> 3.80) ---
            GameObject bridgeHangers = new GameObject("Hull_ConduitBridgeHangers");
            bridgeHangers.transform.SetParent(hull.transform, false);
            float[] hangerXs = { 14.15f, 15.85f };
            float[] hangerZs = { 0.05f, 0.45f };
            for (int hx = 0; hx < hangerXs.Length; hx++)
            {
                for (int hz = 0; hz < hangerZs.Length; hz++)
                {
                    MakeBox($"BridgeHanger_Rod_{hx}_{hz}", bridgeHangers.transform,
                        new Vector3(hangerXs[hx], 2.80f, hangerZs[hz]),
                        new Vector3(0.045f, 2.02f, 0.045f),
                        mats["hull_duct"], withCollider: false);
                }
                MakeBox($"BridgeHanger_Crossbar_{hx}", bridgeHangers.transform,
                    new Vector3(hangerXs[hx], 3.70f, 0.25f),
                    new Vector3(0.09f, 0.12f, 0.56f),
                    mats["hull_titanium"], withCollider: false);
            }

            return hull;
        }

        static void BuildBulkheadArchway(Transform parent, string name, float xPos, Dictionary<string, Material> mats, bool accentTeal)
        {
            GameObject arch = new GameObject(name);
            arch.transform.SetParent(parent, false);

            float thick = 0.36f;
            float openHalfZ = 1.40f; // 2.80 m wide open passage
            float openTopY = 2.68f;  // 2.68 m tall open passage

            // South pier (Z in [-2.50, -1.40])
            float pierW = StationMaxZ - openHalfZ; // 1.10 m
            MakeBox("Arch_Pier_S", arch.transform,
                new Vector3(xPos, CeilingHeight * 0.5f, -openHalfZ - pierW * 0.5f),
                new Vector3(thick, CeilingHeight, pierW),
                mats["hull_rib"], withCollider: true);

            // North pier (Z in [+1.40, +2.50])
            MakeBox("Arch_Pier_N", arch.transform,
                new Vector3(xPos, CeilingHeight * 0.5f, openHalfZ + pierW * 0.5f),
                new Vector3(thick, CeilingHeight, pierW),
                mats["hull_rib"], withCollider: true);

            // Top lintel bulkhead above archway (y in [2.68, 3.80])
            float lintelH = CeilingHeight - openTopY;
            MakeBox("Arch_Lintel", arch.transform,
                new Vector3(xPos, openTopY + lintelH * 0.5f, 0f),
                new Vector3(thick, lintelH, openHalfZ * 2f + 0.04f),
                mats["hull_titanium"], withCollider: true);

            // Flush chamfered top-corner gussets tucked cleanly inside the archway corners
            GameObject chamS = MakeBox("Arch_Chamfer_S", arch.transform,
                new Vector3(xPos, openTopY - 0.12f, -openHalfZ + 0.12f),
                new Vector3(thick - 0.02f, 0.34f, 0.14f),
                mats["hull_titanium"], withCollider: false);
            chamS.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);

            GameObject chamN = MakeBox("Arch_Chamfer_N", arch.transform,
                new Vector3(xPos, openTopY - 0.12f, openHalfZ - 0.12f),
                new Vector3(thick - 0.02f, 0.34f, 0.14f),
                mats["hull_titanium"], withCollider: false);
            chamN.transform.localRotation = Quaternion.Euler(-45f, 0f, 0f);

            // Inner metallic doorjamb rim & subtle sector accent light strips
            Material stripMat = accentTeal ? mats["r12_beacon"] : mats["lamp"];
            MakeBox("Arch_JambRim_S", arch.transform,
                new Vector3(xPos, openTopY * 0.5f, -openHalfZ + 0.02f),
                new Vector3(thick + 0.05f, openTopY, 0.06f), mats["hull_titanium"], withCollider: false);
            MakeBox("Arch_JambRim_N", arch.transform,
                new Vector3(xPos, openTopY * 0.5f, openHalfZ - 0.02f),
                new Vector3(thick + 0.05f, openTopY, 0.06f), mats["hull_titanium"], withCollider: false);

            GameObject stripS = MakeBox("Arch_Beacon_S", arch.transform,
                new Vector3(xPos, 1.55f, -openHalfZ + 0.055f),
                new Vector3(0.06f, 0.65f, 0.03f), stripMat, withCollider: false);
            GameObject stripN = MakeBox("Arch_Beacon_N", arch.transform,
                new Vector3(xPos, 1.55f, openHalfZ - 0.055f),
                new Vector3(0.06f, 0.65f, 0.03f), stripMat, withCollider: false);
            if (stripS.GetComponent<Renderer>() != null) stripS.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (stripN.GetComponent<Renderer>() != null) stripN.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool withCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (!withCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return go;
        }

        // ---------- Blueprint Sector Import & Placement ----------

        static GameObject BuildSectorFromBlueprint(
            string sectorName,
            string blueprintRelPath,
            string greyboxPiecesRelPath,
            string artRoot,
            Vector3 sectorOffset,
            Dictionary<string, Material> mats,
            Dictionary<string, GameObject> instanceMap,
            out Dictionary<string, object> bp)
        {
            bp = null;
            string bpPath = Path.GetFullPath(Path.Combine(Application.dataPath, blueprintRelPath));
            string objDir = Path.GetFullPath(Path.Combine(Application.dataPath, greyboxPiecesRelPath));

            if (!File.Exists(bpPath))
            {
                Debug.LogError("[StationMainBuilder] Missing blueprint: " + bpPath);
                return null;
            }

            bp = MiniJson.Parse(File.ReadAllText(bpPath, Encoding.UTF8)) as Dictionary<string, object>;
            if (bp == null)
            {
                Debug.LogError("[StationMainBuilder] Failed to parse blueprint JSON: " + bpPath);
                return null;
            }

            string meshDir = artRoot + "/Meshes";
            EnsureFolder(artRoot);
            EnsureFolder(meshDir);

            List<object> pieces = GetList(bp, "pieces");
            var meshCache = new Dictionary<string, Mesh>(StringComparer.Ordinal);

            GameObject sectorRoot = new GameObject(sectorName);
            GameObject structRoot = new GameObject("Structural");
            GameObject archiRoot = new GameObject("Architectural");
            GameObject dressRoot = new GameObject("Dressing");
            structRoot.transform.SetParent(sectorRoot.transform, false);
            archiRoot.transform.SetParent(sectorRoot.transform, false);
            dressRoot.transform.SetParent(sectorRoot.transform, false);

            foreach (var obj in pieces)
            {
                var p = obj as Dictionary<string, object>;
                if (p == null) continue;

                string id = GetStr(p, "id");
                string prefabName = GetStr(p, "prefab");
                string layer = GetStr(p, "layer", "dressing");
                Vector3 bpPos = GetVec3(p, "pos");
                Vector3 bpRot = GetVec3(p, "rot");

                if (!meshCache.TryGetValue(prefabName, out Mesh mesh) || mesh == null)
                {
                    mesh = LoadOrSyncMesh(objDir, meshDir, prefabName);
                    meshCache[prefabName] = mesh;
                }

                Transform parentLayer = layer == "structural" ? structRoot.transform
                    : (layer == "architectural" ? archiRoot.transform : dressRoot.transform);

                GameObject go = new GameObject(id);
                go.transform.SetParent(parentLayer, false);
                go.transform.position = BpToUnityPosition(bpPos.x, bpPos.y, bpPos.z) + sectorOffset;
                go.transform.rotation = BpToUnityRotation(bpRot.x, bpRot.y, bpRot.z);

                if (mesh != null)
                {
                    MeshFilter mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    MeshRenderer mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = PickMaterialForPrefab(prefabName, layer, mats);

                    if (!prefabName.Contains("Handrail_IVA") && !prefabName.Contains("Coffee_Puddle"))
                    {
                        BoxCollider bc = go.AddComponent<BoxCollider>();
                        bc.center = mesh.bounds.center;
                        bc.size = mesh.bounds.size;
                    }
                }
                else
                {
                    Debug.LogWarning($"[StationMainBuilder] Missing mesh for {prefabName} (instance {id}) in {sectorName}");
                }

                instanceMap[id] = go;
            }

            return sectorRoot;
        }

        static Mesh LoadOrSyncMesh(string objDir, string meshDir, string prefabName)
        {
            string meshAssetPath = $"{meshDir}/{prefabName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
            if (existing != null && existing.vertexCount > 0)
                return existing;

            string objPath = Path.Combine(objDir, prefabName + ".obj");
            if (!File.Exists(objPath))
            {
                // Fallback: search sibling tableau greybox folders for shared pieces
                string[] fallbacks =
                {
                    "../../LevelDesign/tableau-03/greybox/pieces",
                    "../../LevelDesign/tableau-02/greybox/pieces",
                    "../../LevelDesign/tableau-01/greybox/pieces"
                };
                foreach (string fb in fallbacks)
                {
                    string cand = Path.GetFullPath(Path.Combine(Application.dataPath, fb, prefabName + ".obj"));
                    if (File.Exists(cand))
                    {
                        objPath = cand;
                        break;
                    }
                }
            }

            if (!File.Exists(objPath)) return null;
            return SyncObjToUnityMeshAsset(objPath, meshAssetPath, prefabName);
        }

        static Mesh SyncObjToUnityMeshAsset(string objPath, string meshAssetPath, string prefabName)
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

        // ---------- Materials ("familier, mais inconfortable" +10% saturation) ----------

        static Dictionary<string, Material> CreateStationMaterials()
        {
            var map = new Dictionary<string, Material>(StringComparer.Ordinal);
            // Pressurized hull palette
            map["hull_titanium"] = MakeUrpMat("M_SM_Hull_Titanium", "#3A4450", 0.48f, 0.58f);
            map["hull_rib"] = MakeUrpMat("M_SM_Hull_RibSteel", "#4A5663", 0.46f, 0.52f);
            map["hull_deck"] = MakeUrpMat("M_SM_Hull_DeckSlate", "#56616D", 0.36f, 0.40f);
            map["hull_trim"] = MakeUrpMat("M_SM_Hull_DeckTrim", "#687482", 0.42f, 0.45f);
            map["hull_wall_cream"] = MakeUrpMat("M_SM_Hull_WallCream", "#DDD2BE", 0.28f, 0.08f);
            map["hull_ceiling"] = MakeUrpMat("M_SM_Hull_CeilingSlate", "#4F5A66", 0.30f, 0.24f);
            map["hull_duct"] = MakeUrpMat("M_SM_Hull_VentDuct", "#8793A0", 0.56f, 0.62f);
            map["hull_pipe_copper"] = MakeUrpMat("M_SM_Hull_PipeCopper", "#C97B3D", 0.54f, 0.58f);
            map["hull_accent_amber"] = MakeUrpMat("M_SM_Hull_AccentAmber", "#D99432", 0.45f, 0.20f);
            map["hull_accent_teal"] = MakeUrpMat("M_SM_Hull_AccentTeal", "#3B9E90", 0.45f, 0.20f);
            map["ceiling_light"] = MakeUrpMat("M_SM_Ceiling_LightStrip", "#FFF4DE", 0.85f, 0.05f, "#FFE0A8", 2.2f);
            map["r12_door"] = MakeUrpMat("M_SM_R12_BlastDoor", "#C87D28", 0.45f, 0.38f);
            map["r12_beacon"] = MakeUrpMat("M_SM_R12_BeaconTeal", "#4AE0C8", 0.80f, 0.10f, "#4AE0C8", 2.1f);
            map["viewport_glass"] = MakeUrpTransparentMat("M_SM_Viewport_Glass", new Color(0.96f, 0.88f, 0.72f, 0.08f));

            // Modular kit palette
            map["structural"] = MakeUrpMat("M_SM_Structural_Slate", "#768390", 0.34f, 0.36f);
            map["grate"] = MakeUrpMat("M_SM_Structural_Grate", "#55606C", 0.46f, 0.56f);
            map["architectural"] = MakeUrpMat("M_SM_Archi_WarmCream", "#DFD3BC", 0.26f, 0.10f);
            map["wood"] = MakeUrpMat("M_SM_Archi_OiledWood", "#B5733F", 0.38f, 0.05f);
            map["handrail"] = MakeUrpMat("M_SM_Archi_HandrailAmber", "#EBA834", 0.54f, 0.30f);
            map["galley"] = MakeUrpMat("M_SM_Archi_GalleySteel", "#C6C0B2", 0.60f, 0.44f);
            map["table"] = MakeUrpMat("M_SM_Archi_CrewTable", "#CC9D66", 0.42f, 0.12f);
            map["greenhouse"] = MakeUrpMat("M_SM_Archi_Greenhouse", "#42C872", 0.55f, 0.12f, "#268A48", 0.85f);
            map["dressing"] = MakeUrpMat("M_SM_Dress_HaldenTeal", "#3A9E8E", 0.42f, 0.16f);
            map["bioplant"] = MakeUrpMat("M_SM_Dress_BioPlant", "#38B864", 0.48f, 0.05f, "#1E703C", 0.55f);
            map["dispenser"] = MakeUrpMat("M_SM_Dress_CoffeeDispenser", "#6A5446", 0.62f, 0.46f, "#B0601C", 0.40f);
            map["stainless_cup"] = MakeUrpMat("M_SM_Dress_StainlessCupRF2", "#E0E6ED", 0.94f, 0.95f);
            map["coffee_puddle"] = MakeUrpMat("M_SM_Dress_CoffeePuddle", "#4B2610", 0.90f, 0.08f, "#3A1C0A", 0.25f);
            map["elec_node"] = MakeUrpMat("M_SM_Dress_BromoElecNode", "#3D8EC9", 0.72f, 0.45f, "#4AC4FF", 1.9f);
            map["warning_beacon"] = MakeUrpMat("M_SM_Dress_WarningBeacon", "#FF9A28", 0.75f, 0.15f, "#FF8C1A", 2.4f);
            map["halden_rf3"] = MakeUrpMat("M_SM_Archi_HaldenRF3Glass", "#C2DCE6", 0.94f, 0.85f);
            map["conduit_bridge"] = MakeUrpMat("M_SM_Archi_ConduitBridge", "#707E8C", 0.52f, 0.58f);
            map["rack_bromo"] = MakeUrpMat("M_SM_Archi_RackBromo", "#46586A", 0.44f, 0.48f);
            map["lamp"] = MakeUrpMat("M_SM_Dress_LampGold", "#F5BE49", 0.65f, 0.10f, "#FFB838", 2.3f);
            map["pip_orb"] = MakeUrpMat("M_SM_Pip_Orb", "#ECE8DE", 0.62f, 0.25f);
            map["pip_lens"] = MakeUrpMat("M_SM_Pip_LensGold", "#FFCA45", 0.85f, 0.10f, "#FFBF30", 2.2f);
            map["cleaner_body"] = MakeUrpMat("M_SM_Cleaner_Body", "#45505C", 0.45f, 0.40f);
            map["cleaner_lamp"] = MakeUrpMat("M_SM_Cleaner_Lamp", "#48C7B8", 0.80f, 0.10f, "#48C7B8", 1.8f);
            map["suction_cone"] = MakeUrpTransparentMat("M_SM_Cleaner_SuctionCone", new Color(1f, 0.62f, 0.18f, 0.22f));
            map["glue_fallback"] = MakeUrpTransparentMat("M_SM_Glue_VenusCloud", new Color(0.95f, 0.82f, 0.45f, 0.78f));
            return map;
        }

        static Material PickMaterialForPrefab(string prefabName, string layer, Dictionary<string, Material> mats)
        {
            if (prefabName.Contains("Grate")) return mats["grate"];
            if (prefabName.Contains("Wall_Panel_Wood")) return mats["wood"];
            if (prefabName.Contains("Handrail_IVA")) return mats["handrail"];
            if (prefabName.Contains("Galley_Counter")) return mats["galley"];
            if (prefabName.Contains("Crew_Table") || prefabName.Contains("Crew_Bench")) return mats["table"];
            if (prefabName.Contains("Greenhouse")) return mats["greenhouse"];
            if (prefabName.Contains("BioPlant")) return mats["bioplant"];
            if (prefabName.Contains("Coffee_Dispenser")) return mats["dispenser"];
            if (prefabName.Contains("Coffee_Cup_RF2")) return mats["stainless_cup"];
            if (prefabName.Contains("Coffee_Puddle")) return mats["coffee_puddle"];
            if (prefabName.Contains("Elec_Node") || prefabName.Contains("Lock_Relay")) return mats["elec_node"];
            if (prefabName.Contains("Warning_Beacon")) return mats["warning_beacon"];
            if (prefabName.Contains("Halden_LabCase_RF3")) return mats["halden_rf3"];
            if (prefabName.Contains("Conduit_Bridge") || prefabName.Contains("Cable_Tray")) return mats["conduit_bridge"];
            if (prefabName.Contains("Rack_Bromo") || prefabName.Contains("Elec_Panel")) return mats["rack_bromo"];
            if (prefabName.Contains("Indicator_Lamp")) return mats["lamp"];
            if (layer == "structural") return mats["structural"];
            if (layer == "architectural") return mats["architectural"];
            return mats["dressing"];
        }

        static Material MakeUrpMat(string matName, string hex, float smoothness, float metallic, string emissionHex = null, float emissionMul = 1f)
        {
            string path = $"{HullMatDir}/{matName}.mat";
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
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MakeUrpTransparentMat(string matName, Color col)
        {
            string path = $"{HullMatDir}/{matName}.mat";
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
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Venus Skybox & Enclosed Interior Lighting ----------

        static VenusSkyEnvironment BuildStationLighting()
        {
            GameObject lightRoot = new GameObject("StationMain_VenusLighting");
            Material venusSky = BuildOrLoadVenusSkyMaterial(
                "Assets/Art/Materials/MAT_VenusSky_Quart1.mat",
                new Color(1.00f, 0.88f, 0.68f, 1f),
                1.18f);

            VenusSkyEnvironment venusEnv = lightRoot.AddComponent<VenusSkyEnvironment>();
            venusEnv.watch = VenusWatch.Travail;
            venusEnv.skyboxMaterial = venusSky;

            // Golden-amber Venus sunlight angled through the North panoramic viewports (+Z -> -Z)
            GameObject sunGo = new GameObject("Light_VenusBay_GoldenAmber");
            sunGo.transform.SetParent(lightRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(24f, 196f, 0f);
            Light dirLight = sunGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.00f, 0.81f, 0.48f);
            dirLight.intensity = 1.65f;
            dirLight.shadows = LightShadows.Soft;
            venusEnv.bayLight = dirLight;

            // Overhead corridor station lights along the 21 m enclosed spine
            float[] corridorLightXs = { -1.2f, 1.8f, 5.2f, 8.6f, 12.2f, 15.6f };
            for (int i = 0; i < corridorLightXs.Length; i++)
            {
                CreatePointLight($"Light_StationOverhead_{i:D2}", lightRoot.transform,
                    new Vector3(corridorLightXs[i], 3.35f, 0.15f),
                    new Color(1.00f, 0.91f, 0.78f), 1.45f, 8.0f);
            }

            // Sector A localized accents: airlock warm pool + jar bio-refuge green glow
            CreatePointLight("Light_SectorA_BioPlant_Refuge", lightRoot.transform,
                BpToSectorUnity(new Vector3(-9.0f, -1.3f, 0.75f), OffsetSectorA),
                new Color(0.42f, 0.96f, 0.58f), 1.35f, 3.8f);

            // Sector B localized accents: H22 coffee amber + H23 mini-greenhouse refuge glow
            CreatePointLight("Light_SectorB_CoffeeH22_Amber", lightRoot.transform,
                BpToSectorUnity(new Vector3(-8.6f, -5.4f, 1.45f), OffsetSectorB),
                new Color(1.00f, 0.68f, 0.30f), 1.40f, 3.8f);
            CreatePointLight("Light_SectorB_MiniGreenhouse_Refuge", lightRoot.transform,
                BpToSectorUnity(new Vector3(-5.0f, -5.25f, 1.55f), OffsetSectorB),
                new Color(0.44f, 0.96f, 0.60f), 1.65f, 4.6f);

            // Sector C localized accents: Bromo electrical node cyan-amber + vertical greenhouse + R-12 hatch
            CreatePointLight("Light_SectorC_BromoElecNode", lightRoot.transform,
                BpToSectorUnity(new Vector3(-1.25f, -5.45f, 1.35f), OffsetSectorC),
                new Color(0.45f, 0.84f, 1.00f), 1.55f, 4.5f);
            CreatePointLight("Light_SectorC_VerticalGreenhouse_Refuge", lightRoot.transform,
                BpToSectorUnity(new Vector3(2.55f, -5.15f, 1.65f), OffsetSectorC),
                new Color(0.44f, 0.98f, 0.62f), 1.75f, 4.8f);
            CreatePointLight("Light_SectorC_R12_HatchBeacon", lightRoot.transform,
                new Vector3(16.85f, 2.25f, 0.0f),
                new Color(0.42f, 0.92f, 0.85f), 1.45f, 4.2f);

            RenderSettings.skybox = venusSky;
            RenderSettings.sun = dirLight;
            venusEnv.ApplySkybox();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.58f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.44f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.26f, 0.24f);
            RenderSettings.ambientIntensity = 1.08f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.58f, 0.44f, 0.28f);
            RenderSettings.fogDensity = 0.006f;

            return venusEnv;
        }

        static Material BuildOrLoadVenusSkyMaterial(string assetPath, Color tint, float exposure)
        {
            string dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            EnsureFolder(dir);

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
                if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", exposure);
            }

            EditorUtility.SetDirty(mat);
            return mat;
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

        // ---------- Gameplay Actors & Mechanics ----------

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
                glue.AddComponent<GlueMorphController>();
            }

            // Ensure translucent golden-amber VS_Glue_Squishy.mat is used if available
            Material squishyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/Materials/VS_Glue_Squishy.mat");
            if (squishyMat != null)
            {
                Renderer r = glue.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = squishyMat;
            }
            else
            {
                Renderer r = glue.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial == null) r.sharedMaterial = mats["glue_fallback"];
            }

            if (glue.GetComponent<CleanerBotGlueTarget>() == null)
                glue.AddComponent<CleanerBotGlueTarget>();
            if (glue.GetComponent<GlueViscoelasticBody>() == null)
                glue.AddComponent<GlueViscoelasticBody>();
            if (glue.GetComponent<GlueLoneEchoGrabber>() == null)
                glue.AddComponent<GlueLoneEchoGrabber>();
            if (glue.GetComponent<BioRefugeShelter>() == null)
                glue.AddComponent<BioRefugeShelter>();

            if (UnityEngine.Object.FindFirstObjectByType<Camera>() == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(parent, false);
                camGo.transform.position = new Vector3(-1.35f, 1.55f, -0.35f);
                camGo.transform.LookAt(new Vector3(6.5f, 1.35f, 0.25f));
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            return glue;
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

        static CoffeeBoostController WireCoffeeBoost(Dictionary<string, GameObject> instanceMap, GameObject playerGlue)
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

        static StainlessCupReflectionGag WireStainlessCupGag(Dictionary<string, GameObject> instanceMap, GameObject playerGlue)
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

        static void WireHaldenRF3Surface(Dictionary<string, GameObject> instanceMap)
        {
            if (!instanceMap.TryGetValue("T3_halden_case_RF3", out GameObject caseGo) || caseGo == null)
                return;

            var refl = caseGo.GetComponent<ReflectiveSurface>() ?? caseGo.AddComponent<ReflectiveSurface>();
            refl.id = ReflectiveSurfaceId.RF3;
            refl.noticeDistance = 0.48f;
            refl.doubleSided = true;
            refl.reflective = true;
        }

        static MagneticCleanerBot BuildMagneticCleanerBot(
            string botName,
            Dictionary<string, object> bp,
            Vector3 sectorOffset,
            Transform parent,
            GameObject playerGlue,
            Transform entryReset,
            Dictionary<string, Material> mats)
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
                            wpPositions.Add(BpToUnityPosition(ToFloat(arr[0]), ToFloat(arr[1]), ToFloat(arr[2])) + sectorOffset);
                    }
                }
            }

            if (wpPositions.Count < 2)
            {
                wpPositions.Clear();
                wpPositions.Add(sectorOffset + new Vector3(0f, 0f, -1.0f));
                wpPositions.Add(sectorOffset + new Vector3(0f, 0f, 1.0f));
            }

            GameObject wpGroup = new GameObject(botName + "_PatrolWaypoints");
            wpGroup.transform.SetParent(parent, false);
            var wpTransforms = new List<Transform>();
            for (int i = 0; i < wpPositions.Count; i++)
            {
                GameObject wp = new GameObject($"Patrol_WP_{i + 1}");
                wp.transform.SetParent(wpGroup.transform, false);
                wp.transform.position = wpPositions[i];
                wpTransforms.Add(wp.transform);
            }

            GameObject botGo = new GameObject(botName);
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
                // Blender Z-up -> Unity Y-up flat seating on floor deck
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
            cone.name = "SuctionCone";
            cone.transform.SetParent(visualRoot.transform, false);
            cone.transform.localPosition = new Vector3(0f, 0.02f, 0.24f);
            cone.transform.localScale = new Vector3(0.32f, 0.015f, 0.32f);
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

            return bot;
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

        static PipCompanion BuildPipCompanion(
            string pipName,
            Dictionary<string, object> bp,
            Vector3 sectorOffset,
            Transform parent,
            Transform refugeTarget,
            Transform handrailTarget,
            Transform labR12Target,
            Dictionary<string, Material> mats)
        {
            Vector3 pipPos = sectorOffset + new Vector3(0f, 2.25f, -1.84f);
            var annotations = bp.TryGetValue("annotations", out object annObj) ? annObj as Dictionary<string, object> : null;
            if (annotations != null)
            {
                var cues = GetList(annotations, "pip_cues");
                if (cues.Count > 0 && cues[0] is Dictionary<string, object> cue)
                {
                    Vector3 p = GetVec3(cue, "pos");
                    if (p.sqrMagnitude > 1e-4f)
                        pipPos = BpToUnityPosition(p.x, p.y, p.z) + sectorOffset;
                }
            }

            GameObject pipGo = new GameObject(pipName);
            pipGo.transform.SetParent(parent, false);
            pipGo.transform.position = pipPos;

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Pip_Body";
            orb.transform.SetParent(pipGo.transform, false);
            orb.transform.localScale = Vector3.one * 0.24f;
            orb.GetComponent<Renderer>().sharedMaterial = mats["pip_orb"];
            UnityEngine.Object.DestroyImmediate(orb.GetComponent<Collider>());

            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lens.name = "Pip_Lens";
            lens.transform.SetParent(pipGo.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.11f);
            lens.transform.localScale = new Vector3(0.11f, 0.11f, 0.05f);
            Renderer lensRend = lens.GetComponent<Renderer>();
            lensRend.sharedMaterial = mats["pip_lens"];
            UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());

            var pip = pipGo.AddComponent<PipCompanion>();
            pip.hasBioBubble = false;
            pip.orbVisual = orb.transform;
            pip.lensRenderer = lensRend;
            pip.plantRefugeTarget = refugeTarget;
            pip.handrailSafeTarget = handrailTarget;
            pip.labR12BeaconTarget = labR12Target;

            return pip;
        }

        // ---------- Verification ----------

        static bool VerifyInternal(bool openSceneIfNeeded, bool batchMode)
        {
            if (openSceneIfNeeded && !File.Exists(Path.GetFullPath(ScenePath)))
            {
                Debug.LogError("[StationMainBuilder] Scene file does not exist: " + ScenePath);
                return false;
            }

            Scene scene = openSceneIfNeeded
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : SceneManager.GetActiveScene();

            var errors = new List<string>();

            // 1. Enclosed hull checks
            GameObject hull = GameObject.Find("StationMain_PressurizedHull");
            if (hull == null) errors.Add("Missing StationMain_PressurizedHull root.");
            else
            {
                if (hull.transform.Find("Hull_Ceiling/Ceiling_MainSlab") == null) errors.Add("Missing ceiling slab.");
                if (hull.transform.Find("Hull_NorthWall/NorthViewport_S0_Bay0") == null) errors.Add("Missing North viewport bays.");
                if (hull.transform.Find("Hull_SouthWall/SouthWall_OuterHull") == null) errors.Add("Missing South hull wall.");
                if (hull.transform.Find("Hull_WestBulkhead") == null) errors.Add("Missing West end bulkhead.");
                if (hull.transform.Find("Hull_EastBulkhead_R12/R12_AscentHatch") == null) errors.Add("Missing East R-12 bulkhead & hatch.");
                if (hull.transform.Find("Hull_Archway_AB") == null) errors.Add("Missing Archway A->B.");
                if (hull.transform.Find("Hull_Archway_BC") == null) errors.Add("Missing Archway B->C.");
            }

            // 2. All 3 continuous sectors present
            string[] sectors = { "SectorA_SasDeCollecte", "SectorB_CoinVieCafe", "SectorC_CouloirHalden" };
            foreach (string s in sectors)
            {
                if (GameObject.Find(s) == null) errors.Add("Missing sector root: " + s);
            }

            // 3. Zero missing meshes
            int missingMeshes = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) missingMeshes++;
            }
            if (missingMeshes > 0) errors.Add($"Found {missingMeshes} MeshFilter(s) with missing/empty mesh.");

            // 4. All 3 cleaner bots seated flat on floor
            var bots = UnityEngine.Object.FindObjectsByType<MagneticCleanerBot>(FindObjectsSortMode.None);
            if (bots.Length < 3) errors.Add($"Expected 3 MagneticCleanerBot instances, found {bots.Length}.");
            Physics.SyncTransforms();
            foreach (var bot in bots)
            {
                float minY = float.PositiveInfinity;
                foreach (var r in bot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "SuctionCone") continue;
                    if (r.bounds.size.sqrMagnitude > 1e-8f && r.bounds.min.y < minY) minY = r.bounds.min.y;
                }
                if (minY < -0.03f || minY > 0.05f)
                    errors.Add($"Cleaner bot '{bot.name}' not seated flat on floor (minY={minY:F4}).");
            }

            // 5. Handrail 3.8 cm clearances, bio-refuges, coffee, Pip, skybox
            var zones = UnityEngine.Object.FindObjectsByType<LowClearanceCoverZone>(FindObjectsSortMode.None);
            if (zones.Length < 6) errors.Add($"Expected >=6 LowClearanceCoverZone across 3 sectors, found {zones.Length}.");

            var refuges = UnityEngine.Object.FindObjectsByType<BioRefugeSource>(FindObjectsSortMode.None);
            if (refuges.Length < 3) errors.Add($"Expected >=3 BioRefugeSource, found {refuges.Length}.");

            if (UnityEngine.Object.FindFirstObjectByType<BioRefugeShelter>() == null) errors.Add("Missing BioRefugeShelter on player glue.");
            if (UnityEngine.Object.FindFirstObjectByType<CoffeeBoostController>() == null) errors.Add("Missing CoffeeBoostController.");
            if (UnityEngine.Object.FindFirstObjectByType<CoffeePuddleLure>() == null) errors.Add("Missing CoffeePuddleLure.");

            var pips = UnityEngine.Object.FindObjectsByType<PipCompanion>(FindObjectsSortMode.None);
            if (pips.Length < 1) errors.Add("Missing PipCompanion.");
            foreach (var pip in pips)
            {
                if (pip.hasBioBubble) errors.Add($"Pip '{pip.name}' must have hasBioBubble == false.");
            }

            if (RenderSettings.skybox == null || !RenderSettings.skybox.name.Contains("MAT_VenusSky_Quart1"))
                errors.Add("RenderSettings.skybox must be MAT_VenusSky_Quart1.");

            if (errors.Count > 0)
            {
                Debug.LogError("[StationMainBuilder] VERIFY FAILED (" + errors.Count + " issues):\n - " + string.Join("\n - ", errors));
                return false;
            }

            Debug.Log($"[StationMainBuilder] VERIFY PASS: {ScenePath} | 3 sectors | {bots.Length} flat cleaner bots | {zones.Length} IVA 3.8cm zones | {refuges.Length} bio-refuges | skybox={RenderSettings.skybox.name}.");
            return true;
        }

        // ---------- Utilities ----------

        static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static List<object> GetList(Dictionary<string, object> dict, string key)
        {
            return dict.TryGetValue(key, out object v) && v is List<object> l ? l : new List<object>();
        }

        static string GetStr(Dictionary<string, object> dict, string key, string fallback = "")
        {
            return dict.TryGetValue(key, out object v) && v != null ? v.ToString() : fallback;
        }

        static float GetFloat(Dictionary<string, object> dict, string key, float fallback = 0f)
        {
            return dict.TryGetValue(key, out object v) && v != null ? ToFloat(v) : fallback;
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
            if (o is float f) return f;
            if (o is int i) return i;
            if (o is long l) return l;
            return float.TryParse(o.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out float r) ? r : 0f;
        }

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
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                i++;
                while (i < s.Length)
                {
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == '}') { i++; break; }
                    string key = ParseString(s, ref i);
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ':') i++;
                    d[key] = ParseValue(s, ref i);
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ',') i++;
                }
                return d;
            }

            static List<object> ParseArray(string s, ref int i)
            {
                var l = new List<object>();
                i++;
                while (i < s.Length)
                {
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ']') { i++; break; }
                    l.Add(ParseValue(s, ref i));
                    SkipWs(s, ref i);
                    if (i < s.Length && s[i] == ',') i++;
                }
                return l;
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
                        if (e == '"' || e == '\\' || e == '/') sb.Append(e);
                        else if (e == 'n') sb.Append('\n');
                        else if (e == 'r') sb.Append('\r');
                        else if (e == 't') sb.Append('\t');
                        else if (e == 'u' && i + 4 <= s.Length)
                        {
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                            i += 4;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            static double ParseNumber(string s, ref int i)
            {
                int start = i;
                while (i < s.Length && "0123456789+-eE.".IndexOf(s[i]) >= 0) i++;
                string sub = s.Substring(start, i - start);
                return double.TryParse(sub, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0.0;
            }
        }
    }
}
