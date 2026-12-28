using NUnit.Framework;
using UnityEngine;
using StationInvaders.Morphing;
using StationInvaders.BioRefuge;

namespace StationInvaders.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for the Station Invaders playable glue & VR core:
    /// - Zero-bounce viscoelastic landing (rebound < 2% of drop height)
    /// - Slow, monotonic memory-foam recovery over 0.6-1.5 s
    /// - Exact volume preservation during flatten-to-2cm and 3.8 cm IVA handrail clearance
    /// - Biological refuge Exposed <-> Sheltered transitions and threat calming
    /// </summary>
    public class GlueCoreEditModeTests
    {
        [Test]
        public void LandingImpact_HasPracticallyZeroBounce()
        {
            var p = GlueViscoelasticParams.Default;
            var s = GlueViscoelasticState.CreateAtRest();

            float dropHeight = 1.20f; // Tableau 1 H21 handrail height above floor (m)
            float gravity = 2.4f;
            float impactSpeed = Mathf.Sqrt(2f * gravity * dropHeight);

            GlueViscoelasticSolver.RegisterImpact(ref s, in p, impactSpeed, gravity);

            Assert.Less(s.heightRatio, 0.75f, "Landing should visibly compress the glue into a smushy splat.");
            Assert.Less(s.lastReboundHeight, dropHeight * 0.02f, "Rebound height must be < 2% of drop height.");
            Assert.AreEqual(1.0f, s.CurrentVolumeRatio, 1e-4f, "Impact splat must preserve volume.");
        }

        [Test]
        public void ViscoelasticRecovery_IsSlowAndMonotonic()
        {
            var p = GlueViscoelasticParams.Default;
            Assert.GreaterOrEqual(p.recoveryTimeConstant, 0.6f);
            Assert.LessOrEqual(p.recoveryTimeConstant, 1.5f);

            var s = GlueViscoelasticState.CreateAtRest();
            GlueViscoelasticSolver.RegisterImpact(ref s, in p, 2.2f, 2.4f);

            float prevH = s.heightRatio;
            float dt = 1f / 90f;
            int steps = Mathf.RoundToInt(1.8f / dt);

            for (int i = 0; i < steps; i++)
            {
                GlueViscoelasticSolver.Step(ref s, in p, dt, targetFlatten01: 0f);
                Assert.GreaterOrEqual(s.heightRatio, prevH - 1e-5f, "Recovery must be monotonic without bounce/oscillation.");
                Assert.LessOrEqual(s.heightRatio, 1.0001f, "Overdamped recovery must never overshoot rest height.");
                Assert.AreEqual(1.0f, s.CurrentVolumeRatio, 1e-3f, "Volume must remain preserved throughout recovery.");
                prevH = s.heightRatio;
            }

            Assert.Greater(s.heightRatio, 0.80f, "Glue should recover smoothly toward rest over ~1.8 s.");
        }

        [Test]
        public void FlattenTo2cm_PreservesVolumeAndPassesUnder38mmHandrail()
        {
            var p = GlueViscoelasticParams.Default;
            var s = GlueViscoelasticState.CreateAtRest();
            const float ivaHandrailClearance = 0.038f;

            // At 6 cm nominal rest height, the glue is blocked by the 3.8 cm IVA floor handrail.
            Assert.AreEqual(0.060f, GlueViscoelasticSolver.CurrentHeightMeters(in s, in p), 1e-4f);
            Assert.IsFalse(GlueViscoelasticSolver.CanPassUnderClearance(in s, in p, ivaHandrailClearance),
                "Unflattened 6 cm glue must be blocked by the 3.8 cm IVA handrail.");

            // Step into full flatten-to-2cm mode.
            float dt = 1f / 90f;
            for (int i = 0; i < 180; i++)
            {
                GlueViscoelasticSolver.Step(ref s, in p, dt, targetFlatten01: 1f);
            }

            float flatHeight = GlueViscoelasticSolver.CurrentHeightMeters(in s, in p);
            Assert.AreEqual(0.020f, flatHeight, 0.001f, "Flattened height must converge to 2 cm.");
            Assert.AreEqual(1.0f, s.CurrentVolumeRatio, 1e-3f, "Flatten-to-2cm must preserve volume by widening horizontally.");
            Assert.IsTrue(GlueViscoelasticSolver.CanPassUnderClearance(in s, in p, ivaHandrailClearance),
                "Flattened 2 cm glue must slip cleanly under the 3.8 cm IVA handrail.");
        }

        [Test]
        public void BioRefugeShelter_TransitionsHideGlueAndCalmThreat()
        {
            var shelter = BioRefugeShelterModel.CreateDefault();
            Assert.AreEqual(BioRefugeState.Exposed, shelter.State);
            Assert.IsFalse(shelter.IsHiddenFromCleaner);

            // Magnetic cleaner robot spots the glue in the open -> threat rises.
            shelter.RaiseThreat(0.9f);
            Assert.GreaterOrEqual(shelter.ThreatLevel, 0.89f);

            // Enter plant-in-a-jar biological refuge (signed distance <= 0).
            bool entered = shelter.Step(signedDistanceToRefuge: -0.25f, dt: 0.1f);
            Assert.IsTrue(entered);
            Assert.AreEqual(BioRefugeState.Sheltered, shelter.State);
            Assert.IsTrue(shelter.IsHiddenFromCleaner, "Sheltered glue must be hidden from the magnetic cleaner robot.");

            // Remain inside refuge -> threat calms down to 0 and warm calm glow builds up.
            for (int i = 0; i < 20; i++)
            {
                shelter.Step(signedDistanceToRefuge: -0.25f, dt: 0.1f);
            }
            Assert.AreEqual(0f, shelter.ThreatLevel, 1e-4f, "Threat must calm down completely inside the refuge.");
            Assert.Greater(shelter.RefugeCalm01, 0.95f);

            // Exit past hysteresis margin -> Exposed again.
            bool exited = shelter.Step(signedDistanceToRefuge: 0.25f, dt: 0.1f);
            Assert.IsTrue(exited);
            Assert.AreEqual(BioRefugeState.Exposed, shelter.State);
            Assert.IsFalse(shelter.IsHiddenFromCleaner);
        }
    }
}
