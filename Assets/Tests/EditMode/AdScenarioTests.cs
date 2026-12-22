using System.IO;
using NUnit.Framework;
using PaintSort.Core;

namespace PaintSort.Tests
{
    public class AdScenarioTests
    {
        static LevelCatalog catalog;
        [OneTimeSetUp] public void Load() { catalog = LevelCatalog.Parse(File.ReadAllText("Assets/Resources/Levels/levels.txt")); }

        static LevelDefinition Build(AdScenarioId id, int seed = 0) { int s = seed; return AdScenarios.Build(id, catalog, ref s, 12345); }

        [Test] public void EveryScenarioHasAPlayableSolvedWitness()
        {
            foreach (var info in AdScenarios.All)
            {
                var def = Build(info.Id);
                Assert.Greater(def.Witness.Count, 0, info.Title);
                Assert.IsTrue(LevelAudit.ReplayWitness(def, out var why), info.Title + " witness does not replay: " + why);
            }
        }

        [Test] public void ScenariosAreReproducible()
        {
            foreach (var info in AdScenarios.All)
                Assert.AreEqual(LevelCodec.Encode(Build(info.Id, 777)), LevelCodec.Encode(Build(info.Id, 777)), info.Title);
        }

        [Test] public void RandomScenarioKeepsItsSeedAndStaysValid()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                var def = Build(AdScenarioId.RandomPuzzle, seed);
                Assert.IsTrue(LevelAudit.ReplayWitness(def, out var why), "seed " + seed + ": " + why);
                Assert.LessOrEqual(def.Witness.Count, AdScenarios.RandomMaxSolution, "seed " + seed);
            }
            int s0 = 0; AdScenarios.Build(AdScenarioId.RandomPuzzle, catalog, ref s0, 4242);
            Assert.AreEqual(4243, s0, "seed 0 derives a replayable seed from the clock value");
        }

        [Test] public void AlmostSolvedIsOneShortSequenceAwayAndHasCompletedPots()
        {
            var def = Build(AdScenarioId.AlmostSolved);
            Assert.LessOrEqual(def.Witness.Count, 3);
            var st = new PuzzleState(def); int done = 0;
            foreach (var p in st.Pots) if (p.Complete) done++;
            Assert.GreaterOrEqual(done, 3);
        }

        [Test] public void QuickWinIsShortAndMysteryPotsHasCoversAndHiddenLayers()
        {
            Assert.LessOrEqual(Build(AdScenarioId.QuickWin).Witness.Count, 8);
            var m = Build(AdScenarioId.MysteryPots);
            Assert.Greater(m.CoveredCount, 0); Assert.Greater(m.HiddenCount, 0);
        }

        [Test] public void HardPuzzleIsSuperHardAndChaosHasEightColours()
        {
            Assert.AreEqual(Difficulty.SuperHard, Build(AdScenarioId.HardPuzzle).Difficulty);
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (var c in Build(AdScenarioId.ColourChaos).Containers) foreach (var k in c.Colors) seen.Add(k);
            Assert.GreaterOrEqual(seen.Count, 8);
        }
    }
}
