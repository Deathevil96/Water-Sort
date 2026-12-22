using System;
using System.Collections.Generic;

namespace PaintSort.Core
{
    public enum AdScenarioId { SatisfyingPour = 1, MysteryPots = 2, AlmostSolved = 3, ColourChaos = 4, QuickWin = 5, HardPuzzle = 6, RandomPuzzle = 7 }

    public sealed class AdScenarioInfo
    {
        public AdScenarioId Id; public string Title, Pitch;
        /// <summary>Hand-made board in catalog syntax (colours bottom to top, '.' between units, ',' between pots, '-' empty). Null when a catalog level is used.</summary>
        public string Board;
        /// <summary>Real shipped level used as the puzzle (its stored solution is verified), or 0.</summary>
        public int CatalogLevel;
    }

    /// <summary>
    /// Fixed, reproducible puzzles for recording ad footage. Every one is a real puzzle the game's own rules and solver accept: hand-made boards are
    /// solved by <see cref="PuzzleSolver"/> and catalog levels carry their audited solution. Colours are fixed by a seed so a replay looks identical.
    /// Pure logic (no Unity), so it is unit-tested. Used only by the development-only Ad Recording Studio.
    /// </summary>
    public static class AdScenarios
    {
        public const int PaletteSeed = 20261;          // fixed colour mapping for catalog levels, so footage matches between takes
        const int HandMadeLevelIdBase = 9000;

        public static readonly IReadOnlyList<AdScenarioInfo> All = new[]
        {
            new AdScenarioInfo { Id = AdScenarioId.SatisfyingPour, Title = "Satisfying Colour Pour",
                Pitch = "Big three-unit pours that each finish a pot and set up the next one.",
                Board = "0.1.1.1,2.0.0.0,3.2.2.2,4.3.3.3,5.4.4.4,1.5.5.5,-" },
            new AdScenarioInfo { Id = AdScenarioId.MysteryPots, Title = "Mystery Pots",
                Pitch = "Cloth-covered pots and hidden colours that reveal as you pour (level 81).", CatalogLevel = 81 },
            new AdScenarioInfo { Id = AdScenarioId.AlmostSolved, Title = "Almost Solved",
                Pitch = "Three pots already done, two tangled. The empty pot is the whole trick.",
                Board = "0.0.0.1,1.1.1.0,2.2.2.2,3.3.3.3,4.4.4.4,-" },
            new AdScenarioInfo { Id = AdScenarioId.ColourChaos, Title = "Colour Chaos",
                Pitch = "Eight colours, ten pots, hidden layers: looks impossible, sorts out step by step (level 354).", CatalogLevel = 354 },
            new AdScenarioInfo { Id = AdScenarioId.QuickWin, Title = "Quick Win",
                Pitch = "Three colours, short and easy to read: a win in about seven pours.",
                Board = "0.0.1.2,1.1.2.0,2.2.0.1,-,-" },
            new AdScenarioInfo { Id = AdScenarioId.HardPuzzle, Title = "Hard Puzzle",
                Pitch = "A Super Hard board with eight hidden layers (level 290).", CatalogLevel = 290 },
            new AdScenarioInfo { Id = AdScenarioId.RandomPuzzle, Title = "Random Puzzle",
                Pitch = "A random real level from the catalog; the seed is shown so a take can be repeated." },
        };

        public static AdScenarioInfo Info(AdScenarioId id) { foreach (var s in All) if (s.Id == id) return s; throw new ArgumentException("unknown scenario " + id); }

        /// <summary>Levels the random scenario draws from: the first hidden-layer levels up to the mid game, short enough to record.</summary>
        public const int RandomFromLevel = 12, RandomToLevel = 300, RandomMaxSolution = 34;

        /// <summary>
        /// Builds the puzzle for a scenario. <paramref name="seed"/> only matters for the random scenario (0 = pick a seed from <paramref name="clockSeed"/>);
        /// the seed actually used is returned so the same take can be replayed.
        /// </summary>
        public static LevelDefinition Build(AdScenarioId id, LevelCatalog catalog, ref int seed, int clockSeed = 1)
        {
            var info = Info(id);
            if (info.Board != null) return BuildBoard(info);

            int levelId = info.CatalogLevel; int paletteSeed = PaletteSeed;
            if (id == AdScenarioId.RandomPuzzle)
            {
                if (seed == 0) seed = Math.Abs(clockSeed % 1000000) + 1;
                var rng = new DetRandom(seed);
                for (int tries = 0; tries < 200; tries++)
                {
                    int cand = rng.Range(RandomFromLevel, RandomToLevel + 1);
                    if (!catalog.Has(cand)) continue;
                    var d = catalog.Get(cand);
                    if (d.Witness.Count == 0 || d.Witness.Count > RandomMaxSolution) continue;
                    levelId = cand; break;
                }
                if (levelId == 0) levelId = 81;
                paletteSeed = seed;
            }
            var def = LevelVariant.Make(catalog.Get(levelId), new System.Random(paletteSeed));
            return def;
        }

        static LevelDefinition BuildBoard(AdScenarioInfo info)
        {
            var def = LevelCodec.Decode((HandMadeLevelIdBase + (int)info.Id) + ";0;" + (info.Id.GetHashCode() * 1000) + ";" + info.Board + ";");
            var sol = PuzzleSolver.Solve(new PuzzleState(def), 200000);
            if (sol.Status != SolverStatus.Solved) throw new InvalidOperationException("Ad scenario " + info.Id + " is not solvable");
            def.Witness = sol.Moves;
            return def;
        }
    }
}
