using NUnit.Framework;
using PaintSort.Core;

namespace PaintSort.Tests
{
    public class AnalyticsRulesTests
    {
        static LevelDefinition Level(int id, Difficulty d, bool hidden = false, bool covered = false)
        {
            var l = new LevelDefinition { LevelId = id, Difficulty = d };
            var c = new ContainerDef { Covered = covered };
            c.Colors.Add(0); c.Hidden.Add(hidden);
            l.Containers.Add(c);
            return l;
        }

        [Test] public void TutorialCompleteOnlyOnFirstCompletionOfLastTutorialLevel()
        {
            Assert.IsTrue(AnalyticsRules.IsTutorialCompleteNow(AnalyticsRules.LastTutorialLevel, true));
            Assert.IsFalse(AnalyticsRules.IsTutorialCompleteNow(AnalyticsRules.LastTutorialLevel, false), "replays must not fire it again");
            Assert.IsFalse(AnalyticsRules.IsTutorialCompleteNow(3, true));
            Assert.IsFalse(AnalyticsRules.IsTutorialCompleteNow(5, true));
        }

        [Test] public void Level5MilestoneOnlyOnFirstCompletionOfLevel5()
        {
            Assert.IsTrue(AnalyticsRules.IsLevel5CompleteNow(5, true));
            Assert.IsFalse(AnalyticsRules.IsLevel5CompleteNow(5, false));
            Assert.IsFalse(AnalyticsRules.IsLevel5CompleteNow(6, true));
            Assert.IsFalse(AnalyticsRules.IsLevel5CompleteNow(4, true));
        }

        [Test] public void LevelTypeNamesMatchTheLevel()
        {
            Assert.AreEqual("tutorial", AnalyticsRules.LevelType(Level(2, Difficulty.Normal)));
            Assert.AreEqual("normal", AnalyticsRules.LevelType(Level(7, Difficulty.Normal)));
            Assert.AreEqual("hard", AnalyticsRules.LevelType(Level(15, Difficulty.Hard)));
            Assert.AreEqual("superhard", AnalyticsRules.LevelType(Level(20, Difficulty.SuperHard)));
            Assert.AreEqual("hidden", AnalyticsRules.LevelType(Level(25, Difficulty.Hard, hidden: true)));
            Assert.AreEqual("covered", AnalyticsRules.LevelType(Level(35, Difficulty.Normal, hidden: true, covered: true)));
            Assert.AreEqual("unknown", AnalyticsRules.LevelType(null));
        }

        [Test] public void EventNamesAreTheOnesTheCampaignExpects()
        {
            Assert.AreEqual("level_start", AnalyticsNames.LevelStart);
            Assert.AreEqual("level_complete", AnalyticsNames.LevelComplete);
            Assert.AreEqual("level_5_complete", AnalyticsNames.Level5Complete);
            Assert.AreEqual("tutorial_complete", AnalyticsNames.TutorialComplete);
            Assert.AreEqual("rewarded_ad_completed", AnalyticsNames.RewardedAdCompleted);
        }
    }
}
