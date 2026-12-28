using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.CleanerBot;
using StationInvaders.BioRefuge;
using StationInvaders.EditorTools;
using StationInvaders.Locomotion;
using StationInvaders.Morphing;
using StationInvaders.Tableau01;
using StationInvaders.Tableau02;

namespace StationInvaders.EditorTests
{
    public class StationMainEditModeTests
    {
        [Test]
        public void StationInvadersMain_StillExists()
        {
            Assert.IsTrue(File.Exists(Path.GetFullPath(StationMainBuilder.ScenePath)),
                "StationInvaders_Main.unity must exist at " + StationMainBuilder.ScenePath);
        }

        [Test]
        public void GlueLab_IsOnlyEnabledPlayerScene()
        {
            const string path = "Assets/Scenes/GlueLab.unity";
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(1, scenes.Length);
            Assert.IsTrue(scenes[0].enabled);
            Assert.AreEqual(path, scenes[0].path);
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(path), scenes[0].guid.ToString());
            CollectionAssert.AreEqual(new[] { path }, GlueLabBuild.PlayerScenes());
        }

        [Test]
        public void StationInvadersMain_HasEnclosedPressurizedHullAndThreeContinuousSectors()
        {
            EditorSceneManager.OpenScene(StationMainBuilder.ScenePath, OpenSceneMode.Single);

            GameObject hull = GameObject.Find("StationMain_PressurizedHull");
            Assert.IsNotNull(hull, "Pressurized hull root must exist.");

            Transform ceiling = hull.transform.Find("Hull_Ceiling/Ceiling_MainSlab");
            Assert.IsNotNull(ceiling, "Ceiling slab must exist.");
            Assert.GreaterOrEqual(ceiling.position.y, 3.5f, "Ceiling must sit at y >= 3.5m.");

            Assert.IsNotNull(hull.transform.Find("Hull_NorthWall/NorthViewport_S0_Bay0"), "North viewport bays must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_NorthWall/NorthViewport_S2_Bay2"), "All 9 North viewport bays must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_SouthWall/SouthWall_OuterHull"), "South pressurized hull wall must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_WestBulkhead"), "West pressurized end bulkhead must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_EastBulkhead_R12/R12_AscentHatch"), "East R-12 bulkhead & hatch must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_Archway_AB"), "Inter-sector archway A->B must exist.");
            Assert.IsNotNull(hull.transform.Find("Hull_Archway_BC"), "Inter-sector archway B->C must exist.");

            Assert.IsNotNull(GameObject.Find("SectorA_SasDeCollecte"), "Sector A must exist.");
            Assert.IsNotNull(GameObject.Find("SectorB_CoinVieCafe"), "Sector B must exist.");
            Assert.IsNotNull(GameObject.Find("SectorC_CouloirHalden"), "Sector C must exist.");

            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            Assert.Greater(filters.Length, 200, "Station must contain all 3 sectors + hull meshes.");
            foreach (var mf in filters)
            {
                Assert.IsNotNull(mf.sharedMesh, $"MeshFilter on '{mf.name}' has null sharedMesh.");
                Assert.Greater(mf.sharedMesh.vertexCount, 0, $"MeshFilter on '{mf.name}' has empty mesh.");
            }
        }

        [Test]
        public void StationInvadersMain_AllThreeCleanerBotsSeatedFlatOnFloor()
        {
            EditorSceneManager.OpenScene(StationMainBuilder.ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();

            var bots = Object.FindObjectsByType<MagneticCleanerBot>(FindObjectsSortMode.None);
            Assert.AreEqual(3, bots.Length, "Station must have 3 MagneticCleanerBot instances (one per sector).");

            foreach (var bot in bots)
            {
                float minY = float.PositiveInfinity;
                foreach (var r in bot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "SuctionCone") continue;
                    if (r.bounds.size.sqrMagnitude > 1e-8f && r.bounds.min.y < minY)
                        minY = r.bounds.min.y;
                }
                Assert.GreaterOrEqual(minY, -0.03f, $"Cleaner bot '{bot.name}' sunk below floor (minY={minY:F4}).");
                Assert.LessOrEqual(minY, 0.05f, $"Cleaner bot '{bot.name}' floating above floor (minY={minY:F4}).");
            }
        }

        [Test]
        public void StationInvadersMain_GameplayMechanicsAndVenusSkyboxActive()
        {
            EditorSceneManager.OpenScene(StationMainBuilder.ScenePath, OpenSceneMode.Single);

            // 3.8 cm IVA clearances preserved across all 3 sectors
            var zones = Object.FindObjectsByType<LowClearanceCoverZone>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(zones.Length, 6, "At least 6 IVA 3.8 cm cover zones (2 per sector) must exist.");
            foreach (var z in zones)
            {
                Assert.AreEqual(0.038f, z.clearanceMeters, 0.001f, $"Zone '{z.zoneId}' must preserve 3.8 cm clearance.");
            }

            // Bio-refuges & shelter
            var refuges = Object.FindObjectsByType<BioRefugeSource>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(refuges.Length, 3, "At least 3 BioRefugeSource refuges must be active.");
            foreach (var r in refuges)
            {
                Assert.IsTrue(r.RefugeActive, $"BioRefugeSource '{r.name}' must be active.");
            }

            var shelter = Object.FindFirstObjectByType<BioRefugeShelter>();
            Assert.IsNotNull(shelter, "BioRefugeShelter must be present on player glue.");
            Assert.IsNotNull(Object.FindFirstObjectByType<GlueViscoelasticBody>(), "GlueViscoelasticBody must be present.");
            Assert.IsNotNull(Object.FindFirstObjectByType<GlueLoneEchoGrabber>(), "GlueLoneEchoGrabber must be present.");

            // Sector B coffee & lure
            Assert.IsNotNull(Object.FindFirstObjectByType<CoffeeBoostController>(), "CoffeeBoostController must be active.");
            Assert.IsNotNull(Object.FindFirstObjectByType<CoffeePuddleLure>(), "CoffeePuddleLure must be active.");
            Assert.IsNotNull(Object.FindFirstObjectByType<StainlessCupReflectionGag>(), "StainlessCupReflectionGag must be active.");

            // Pip CP-04 (never has a bio-bubble)
            var pips = Object.FindObjectsByType<PipCompanion>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(pips.Length, 3, "Pip CP-04 should be present across the 3 sectors.");
            foreach (var pip in pips)
            {
                Assert.IsFalse(pip.hasBioBubble, $"Pip '{pip.name}' must never have a bio-bubble.");
            }

            // Venus skybox
            Assert.IsNotNull(RenderSettings.skybox, "RenderSettings.skybox must be assigned.");
            Assert.IsTrue(RenderSettings.skybox.name.Contains("MAT_VenusSky_Quart1"),
                "RenderSettings.skybox must be MAT_VenusSky_Quart1, got: " + RenderSettings.skybox.name);
        }
    }
}
