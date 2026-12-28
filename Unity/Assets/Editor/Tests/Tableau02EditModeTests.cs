using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using StationInvaders.EditorTools;
using StationInvaders.Integration;
using StationInvaders.Tableau02;

namespace StationInvaders.Tests
{
    [TestFixture]
    public class Tableau02EditModeTests
    {
        // ---------- CoffeeBoostModel ----------

        [Test]
        public void CoffeeBoostModel_AppliesSpeedAndVolumeOnTrigger()
        {
            var model = new CoffeeBoostModel();
            Assert.IsFalse(model.IsActive);
            Assert.AreEqual(1.0f, model.SpeedMultiplier, 1e-4f);
            Assert.AreEqual(1.0f, model.VolumeMultiplier, 1e-4f);

            model.TriggerBoost();
            Assert.IsTrue(model.IsActive);
            Assert.AreEqual(1.5f, model.SpeedMultiplier, 1e-4f);
            Assert.AreEqual(1.20f, model.VolumeMultiplier, 1e-4f);
            Assert.AreEqual(Mathf.Pow(1.20f, 1f / 3f), model.LinearScaleMultiplier, 1e-4f);
            Assert.AreEqual(15.0f, model.RemainingSeconds, 1e-4f);
            Assert.AreEqual(1, model.TriggerCount);
        }

        [Test]
        public void CoffeeBoostModel_HoldsPlateauThenDecaysCleanlyBackToNormal()
        {
            var model = new CoffeeBoostModel(1.5f, 0.20f, 15.0f, 2.0f);
            model.TriggerBoost();

            // Mid-plateau (after 10 s, 5 s remaining > 2 s decay window)
            bool expired = model.Step(10.0f);
            Assert.IsFalse(expired);
            Assert.IsTrue(model.IsActive);
            Assert.AreEqual(1.5f, model.SpeedMultiplier, 1e-4f);
            Assert.AreEqual(1.20f, model.VolumeMultiplier, 1e-4f);

            // Halfway through decay window (14 s elapsed, 1 s remaining)
            expired = model.Step(4.0f);
            Assert.IsFalse(expired);
            Assert.AreEqual(0.5f, model.Intensity01, 1e-3f);
            Assert.AreEqual(1.25f, model.SpeedMultiplier, 1e-3f);
            Assert.AreEqual(1.10f, model.VolumeMultiplier, 1e-3f);

            // Finish remaining 1 s -> clean expiration back to rest
            expired = model.Step(1.0f);
            Assert.IsTrue(expired);
            Assert.IsFalse(model.IsActive);
            Assert.AreEqual(1.0f, model.SpeedMultiplier, 1e-4f);
            Assert.AreEqual(1.0f, model.VolumeMultiplier, 1e-4f);
            Assert.AreEqual(0.0f, model.TintPulse01, 1e-4f);
        }

        // ---------- CoffeePuddleLureModel ----------

        [Test]
        public void CoffeePuddleLureModel_RequiresCaffeineUnlessForcedAndCleansIn8To10Seconds()
        {
            var model = new CoffeePuddleLureModel(durationSeconds: 9.0f, requiresCaffeine: true);
            Assert.AreEqual(CoffeePuddleLureState.Ready, model.State);

            // Cannot activate without caffeine
            Assert.IsFalse(model.TryActivate(glueIsCaffeinated: false));
            Assert.AreEqual(CoffeePuddleLureState.Ready, model.State);

            // Activates cleanly once caffeinated
            Assert.IsTrue(model.TryActivate(glueIsCaffeinated: true));
            Assert.AreEqual(CoffeePuddleLureState.ActiveLure, model.State);
            Assert.GreaterOrEqual(model.LureDurationSeconds, 8.0f);
            Assert.LessOrEqual(model.LureDurationSeconds, 10.0f);

            // Robot arrives and cleans over 9 seconds
            model.BeginCleaning();
            Assert.AreEqual(CoffeePuddleLureState.BeingCleaned, model.State);
            Assert.IsFalse(model.StepCleaning(4.5f));
            Assert.AreEqual(CoffeePuddleLureState.BeingCleaned, model.State);
            Assert.IsTrue(model.StepCleaning(4.5f));
            Assert.AreEqual(CoffeePuddleLureState.Cleaned, model.State);

            // Reset returns cleanly to Ready
            model.ResetToReady();
            Assert.AreEqual(CoffeePuddleLureState.Ready, model.State);
        }

        [Test]
        public void CoffeePuddleLureModel_ClampsDurationToCanonWindow()
        {
            var low = new CoffeePuddleLureModel(durationSeconds: 2.0f);
            var high = new CoffeePuddleLureModel(durationSeconds: 25.0f);
            Assert.AreEqual(8.0f, low.LureDurationSeconds, 1e-4f);
            Assert.AreEqual(10.0f, high.LureDurationSeconds, 1e-4f);
        }

        // ---------- StainlessCupReflectionGag ----------

        [Test]
        public void StainlessCupReflectionGag_LookEvaluationRespectsDistanceAndCone()
        {
            Vector3 cupPos = new Vector3(-8.2f, 0.96f, -5.45f);
            Vector3 closePos = cupPos + new Vector3(0f, 0f, 0.25f);
            Vector3 farPos = cupPos + new Vector3(0f, 0f, 1.20f);

            Assert.IsTrue(StainlessCupReflectionGag.EvaluateLookAtCup(closePos, Vector3.back, cupPos, 0.42f, 0.45f));
            Assert.IsFalse(StainlessCupReflectionGag.EvaluateLookAtCup(closePos, Vector3.forward, cupPos, 0.42f, 0.45f));
            Assert.IsFalse(StainlessCupReflectionGag.EvaluateLookAtCup(farPos, Vector3.back, cupPos, 0.42f, 0.45f));
        }

        // ---------- Tableau 2 Coordinate & Blueprint Invariants ----------

        [Test]
        public void Tableau02Builder_CoordinateTransformsAreProperRotations()
        {
            Vector3 u = Tableau02Builder.BpToUnityPosition(-8.8f, -5.55f, 1.1f);
            Assert.AreEqual(-8.8f, u.x, 1e-5f);
            Assert.AreEqual(1.1f, u.y, 1e-5f);
            Assert.AreEqual(-5.55f, u.z, 1e-5f);

            Vector3[] testAngles =
            {
                new Vector3(0, 0, 0),
                new Vector3(-90, 0, 0),
                new Vector3(0, 0, 90),
                new Vector3(0, -90, -90)
            };

            foreach (Vector3 e in testAngles)
            {
                Quaternion q = Tableau02Builder.BpToUnityRotation(e.x, e.y, e.z);
                float len = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
                Assert.AreEqual(1.0f, len, 1e-4f, "Quaternion must be unit length for " + e);
            }
        }

        [Test]
        public void Tableau02_BlueprintAndFlowInvariantsHold()
        {
            string bpPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../LevelDesign/tableau-02/level.blueprint.json"));
            Assert.IsTrue(File.Exists(bpPath), "Tableau 2 blueprint must exist at " + bpPath);

            string json = File.ReadAllText(bpPath, Encoding.UTF8);
            Assert.IsTrue(json.Contains("T2_rail_floor_W"));
            Assert.IsTrue(json.Contains("T2_rail_floor_E"));
            Assert.IsTrue(json.Contains("T2_coffee_dispenser"));
            Assert.IsTrue(json.Contains("T2_puddle_decoy"));
            Assert.IsTrue(json.Contains("T2_coffee_cup_RF2"));
            Assert.IsTrue(json.Contains("T2_mini_greenhouse"));
            Assert.IsTrue(json.Contains("\"bio_bubble\": false") || json.Contains("\"bio_bubble\":false"));

            Assert.AreEqual(TableauFlowManager.Tableau02SceneName, TableauFlowManager.GetNextSceneName(1));
        }
    }
}
