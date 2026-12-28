using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StationInvaders.BioRefuge;
using StationInvaders.CleanerBot;
using StationInvaders.Tableau01;

namespace StationInvaders.Tests.EditMode
{
    /// <summary>
    /// EditMode checks for Tableau 1 ("Sortir du sas de collecte"):
    /// - LowClearanceCoverZone hides the flattened 2 cm glue under the 3.8 cm IVA handrail,
    ///   but not the 6 cm glue at rest.
    /// - Pip (CP-04) never carries a biological bubble.
    /// - Tableau01_SasDeCollecte.unity keeps its invariants: 68 modular instances,
    ///   an active plant-in-a-jar BioRefuge, and valid MagneticCleanerBot patrol waypoints.
    /// </summary>
    public class Tableau01EditModeTests
    {
        const string ScenePath = "Assets/Scenes/Tableau01_SasDeCollecte.unity";
        const float IvaClearance = 0.038f;
        const float GlueRestHeight = 0.060f;
        const float GlueFlatHeight = 0.020f;

        GameObject zoneGo;

        [TearDown]
        public void TearDown()
        {
            if (zoneGo != null)
            {
                Object.DestroyImmediate(zoneGo);
                zoneGo = null;
            }
        }

        LowClearanceCoverZone CreateHandrailZone()
        {
            zoneGo = new GameObject("Test_LowClearanceCoverZone");
            zoneGo.transform.position = new Vector3(-11.75f, 0f, -1.5f);
            var zone = zoneGo.AddComponent<LowClearanceCoverZone>();
            zone.zoneId = "sous_poignee_iva_S";
            zone.clearanceMeters = IvaClearance;
            zone.maxProtectedGlueHeight = 0.028f;
            zone.localCenter = new Vector3(0f, 0.019f, 0f);
            zone.localSize = new Vector3(0.44f, 0.038f, 0.08f);
            return zone;
        }

        static Vector3 TunnelPoint(LowClearanceCoverZone zone)
        {
            return zone.transform.TransformPoint(zone.localCenter);
        }

        [Test]
        public void LowClearanceCoverZone_FlattenedGlueAt2cm_IsProtectedUnder38mmHandrail()
        {
            var zone = CreateHandrailZone();
            Assert.AreEqual(IvaClearance, zone.clearanceMeters, 1e-4f, "IVA handrail clearance must be 3.8 cm.");
            Assert.Less(GlueFlatHeight, zone.clearanceMeters, "Flattened glue (2 cm) must fit under the 3.8 cm clearance.");

            Vector3 inside = TunnelPoint(zone);
            Assert.IsTrue(zone.Protects(inside, GlueFlatHeight, isFlattened: false),
                "Glue flattened to 2 cm inside the tunnel must be protected from the magnetic cleaner robot.");
            Assert.IsTrue(zone.Protects(inside, GlueFlatHeight, isFlattened: true),
                "Glue explicitly marked flattened inside the tunnel must be protected.");
        }

        [Test]
        public void LowClearanceCoverZone_RestingGlueAt6cm_IsNotProtected()
        {
            var zone = CreateHandrailZone();
            Assert.Greater(GlueRestHeight, zone.clearanceMeters, "Resting glue (6 cm) is taller than the 3.8 cm clearance.");

            Vector3 inside = TunnelPoint(zone);
            Assert.IsFalse(zone.Protects(inside, GlueRestHeight, isFlattened: false),
                "Glue at its 6 cm rest height cannot tuck under the 3.8 cm IVA handrail, so it is not protected.");
        }

        [Test]
        public void LowClearanceCoverZone_OutsideTunnel_DoesNotProtectFlattenedGlue()
        {
            var zone = CreateHandrailZone();
            Vector3 outside = TunnelPoint(zone) + zone.transform.TransformDirection(new Vector3(0f, 0f, zone.localSize.z));
            Assert.IsFalse(zone.Protects(outside, GlueFlatHeight, isFlattened: true),
                "Flattened glue outside the tunnel volume must not be protected.");
        }

        [Test]
        public void PipCompanion_HasNoBioBubble()
        {
            var go = new GameObject("Test_Pip");
            try
            {
                var pip = go.AddComponent<PipCompanion>();
                Assert.IsFalse(pip.hasBioBubble, "Pip (CP-04) is synthetic and must never project a biological bubble.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static void OpenTableau01()
        {
            string full = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", ScenePath));
            Assert.IsTrue(System.IO.File.Exists(full), "Scene missing: " + ScenePath + " (build it with Station Invaders/Build Tableau 1).");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid() && scene.isLoaded, "Could not open " + ScenePath);
        }

        [Test]
        public void Scene_Has68ModularInstancesWithMeshes()
        {
            OpenTableau01();
            GameObject kitRoot = GameObject.Find("Tableau01_ModularKit");
            Assert.IsNotNull(kitRoot, "Tableau01_ModularKit root is missing.");

            int count = 0;
            int missingMeshes = 0;
            foreach (Transform layer in kitRoot.transform)
            {
                foreach (Transform piece in layer)
                {
                    count++;
                    var mf = piece.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) missingMeshes++;
                }
            }

            Assert.AreEqual(68, count, "Tableau 1 must contain exactly 68 modular kit instances.");
            Assert.AreEqual(0, missingMeshes, "Every modular instance must have a mesh.");
        }

        [Test]
        public void Scene_BioRefugePlantIsActive()
        {
            OpenTableau01();
            GameObject plant = GameObject.Find("T1_bioplant");
            Assert.IsNotNull(plant, "T1_bioplant (plant-in-a-jar refuge) is missing.");
            Assert.IsTrue(plant.activeInHierarchy, "T1_bioplant must be active.");

            var refuge = plant.GetComponent<BioRefugeSource>();
            Assert.IsNotNull(refuge, "T1_bioplant must carry a BioRefugeSource.");
            Assert.IsTrue(refuge.enabled, "BioRefugeSource on T1_bioplant must be enabled.");
            Assert.IsTrue(refuge.RefugeActive, "The plant-in-a-jar BioRefuge must be active.");
        }

        [Test]
        public void Scene_MagneticCleanerBotWaypointsAreValid()
        {
            OpenTableau01();
            var bot = Object.FindFirstObjectByType<MagneticCleanerBot>();
            Assert.IsNotNull(bot, "MagneticCleanerBot (robot nettoyeur magnétique) is missing.");
            Assert.IsNotNull(bot.patrolWaypoints, "Patrol waypoint list is null.");
            Assert.GreaterOrEqual(bot.patrolWaypoints.Count, 2, "The threshold patrol needs at least 2 waypoints.");

            for (int i = 0; i < bot.patrolWaypoints.Count; i++)
            {
                Transform wp = bot.patrolWaypoints[i];
                Assert.IsNotNull(wp, "Patrol waypoint " + i + " is null.");
                Assert.IsTrue(wp.gameObject.activeInHierarchy, "Patrol waypoint " + wp.name + " must be active.");
                Vector3 p = wp.position;
                Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), "Waypoint " + wp.name + " has a NaN position.");
                Assert.AreEqual(0f, p.y, 0.05f, "Waypoint " + wp.name + " must sit on the floor (y ≈ 0).");
                if (i > 0)
                {
                    float d = Vector3.Distance(bot.patrolWaypoints[i - 1].position, p);
                    Assert.Greater(d, 0.1f, "Consecutive patrol waypoints must be distinct.");
                }
            }
        }

        [Test]
        public void Scene_HandrailCoverZonesAndPipFollowCanon()
        {
            OpenTableau01();
            foreach (string railId in new[] { "T1_rail_wall_S", "T1_rail_wall_N" })
            {
                GameObject rail = GameObject.Find(railId);
                Assert.IsNotNull(rail, railId + " is missing.");
                var zone = rail.GetComponent<LowClearanceCoverZone>();
                Assert.IsNotNull(zone, railId + " must carry a LowClearanceCoverZone.");
                Assert.AreEqual(IvaClearance, zone.clearanceMeters, 1e-3f, railId + " clearance must be 3.8 cm.");

                Vector3 inside = zone.transform.TransformPoint(zone.localCenter);
                Assert.IsTrue(zone.Protects(inside, GlueFlatHeight, false), railId + ": 2 cm glue inside must be protected.");
                Assert.IsFalse(zone.Protects(inside, GlueRestHeight, false), railId + ": 6 cm glue must not be protected.");
            }

            var pip = Object.FindFirstObjectByType<PipCompanion>();
            Assert.IsNotNull(pip, "Pip_Guardian_CP04 is missing.");
            Assert.IsFalse(pip.hasBioBubble, "Pip in the scene must have hasBioBubble == false.");
        }
    }
}
