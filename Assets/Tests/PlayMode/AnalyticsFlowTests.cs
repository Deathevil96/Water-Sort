using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PaintSort.Core;
using PaintSort.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace PaintSort.Tests
{
    /// <summary>Plays the real game with a recording IAnalytics and checks which events (and which parameters) the game would send to Firebase.</summary>
    [PrebuildSetup(typeof(PlayModeSaveIsolation)), PostBuildCleanup(typeof(PlayModeSaveIsolation))]
    public class AnalyticsFlowTests
    {
        sealed class Recorder : IAnalytics
        {
            public readonly List<(string name, Dictionary<string, object> p)> Events = new List<(string, Dictionary<string, object>)>();
            public void Event(string name, string detail = null) => Events.Add((name, new Dictionary<string, object> { { "detail", detail } }));
            public void Track(string name, params AnalyticsParam[] parameters)
            {
                var d = new Dictionary<string, object>();
                foreach (var p in parameters) d[p.Key] = p.IsNumber ? (object)p.Number : p.Text;
                Events.Add((name, d));
            }
            public int Count(string name) => Events.Count(e => e.name == name);
            public Dictionary<string, object> Last(string name) => Events.Last(e => e.name == name).p;
        }

        static readonly string TestSave = Path.Combine(Path.GetTempPath(), "paintsort_playmode_analytics_save.json");
        static readonly MethodInfo TapPot = typeof(App).GetMethod("TapPot", BindingFlags.Instance | BindingFlags.NonPublic);
        static App A => App.I;
        Recorder rec; float oldSpeed;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new WaitUntil(() => App.I != null && App.I.Lives != null);
            A.CloseAllPopups();
            A.UseIsolatedSaveForTests(TestSave);
            yield return null;
            A.CloseAllPopups();
            foreach (var n in System.Enum.GetNames(typeof(PowerUp))) if (!A.D.seen.Contains("powerup_" + n)) A.D.seen.Add("powerup_" + n);   // skip the timed power-up introductions
            rec = new Recorder();
            typeof(App).GetProperty("Analytics").GetSetMethod(true).Invoke(A, new object[] { rec });
            oldSpeed = A.AnimSpeed; A.AnimSpeed = 8f;           // faster animations, same game logic
            A.MockAds.InstantComplete = true; A.MockAds.NextResult = AdResult.Completed; A.AdPol.Reset();
        }

        [TearDown] public void TearDown() { if (A != null) A.AnimSpeed = oldSpeed <= 0 ? 1f : oldSpeed; }

        static IEnumerator WaitIdle() { float t = 0; while ((A.Board.Busy || A.QueuedMoves > 0) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; } }

        static IEnumerator PlayLevel(int id)
        {
            A.CloseAllPopups();
            A.StartLevel(id, true); yield return null;
            A.CloseAllPopups(); yield return null;           // level 5 opens a power-up introduction that would swallow taps
            foreach (var m in A.CurrentDef.Witness)
            {
                TapPot.Invoke(A, new object[] { m.From }); yield return null;
                TapPot.Invoke(A, new object[] { m.To }); yield return null;
                yield return WaitIdle();
            }
            float t = 0; while (!A.PopupOpen && t < 6f) { t += Time.unscaledDeltaTime; yield return null; }   // level-complete popup = win handled
            A.CloseAllPopups();
        }

        [UnityTest]
        public IEnumerator LevelStartAndCompleteCarryTypedParameters()
        {
            yield return PlayLevel(1);
            Assert.AreEqual(1, rec.Count(AnalyticsNames.LevelStart));
            Assert.AreEqual(1, rec.Count(AnalyticsNames.LevelComplete));
            var s = rec.Last(AnalyticsNames.LevelStart);
            Assert.AreEqual(1L, s[AnalyticsNames.Level]); Assert.IsInstanceOf<long>(s[AnalyticsNames.Level]);
            Assert.AreEqual("tutorial", s[AnalyticsNames.LevelType]);
            Assert.AreEqual(A.SessionId, s[AnalyticsNames.SessionId]);
            Assert.AreEqual(0L, s[AnalyticsNames.Resumed]);
            var c = rec.Last(AnalyticsNames.LevelComplete);
            Assert.AreEqual(1L, c[AnalyticsNames.Level]);
            Assert.AreEqual((long)A.CurrentDef.Witness.Count, c[AnalyticsNames.Moves]);
            Assert.AreEqual(1L, c[AnalyticsNames.FirstCompletion]);
            Assert.AreEqual(A.SessionId, c[AnalyticsNames.SessionId]);
            Assert.AreEqual(0, rec.Count(AnalyticsNames.TutorialComplete), "tutorial is not complete after level 1");
        }

        [UnityTest]
        public IEnumerator TutorialAndLevelFiveMilestonesFireExactlyOnce()
        {
            for (int id = 1; id <= 4; id++) yield return PlayLevel(id);
            Assert.AreEqual(1, rec.Count(AnalyticsNames.TutorialComplete));
            Assert.AreEqual(0, rec.Count(AnalyticsNames.Level5Complete));
            yield return PlayLevel(4);                                               // replay of level 4 must not fire it again
            Assert.AreEqual(1, rec.Count(AnalyticsNames.TutorialComplete), "replay must not duplicate tutorial_complete");
            yield return PlayLevel(5);
            Assert.AreEqual(1, rec.Count(AnalyticsNames.Level5Complete));
            Assert.AreEqual(5L, rec.Last(AnalyticsNames.Level5Complete)[AnalyticsNames.Level]);
            yield return PlayLevel(5);
            Assert.AreEqual(1, rec.Count(AnalyticsNames.Level5Complete), "replay must not duplicate level_5_complete");
            Assert.AreEqual(1, rec.Events.Select(e => e.p.ContainsKey(AnalyticsNames.SessionId) ? e.p[AnalyticsNames.SessionId] : null).Where(x => x != null).Distinct().Count(), "one session id for the whole launch");
        }

        [UnityTest]
        public IEnumerator RewardedCompletionIsLoggedOnlyWhenTheRewardWasEarned()
        {
            int rewards = 0;
            foreach (var bad in new[] { AdResult.NoFill, AdResult.Failed, AdResult.ClosedEarly })
            {
                A.AdPol.Reset(); A.MockAds.NextResult = bad;
                A.WatchRewarded("test_placement", () => rewards++);
                yield return null;
            }
            Assert.AreEqual(0, rewards, "no reward without a completed ad");
            Assert.AreEqual(0, rec.Count(AnalyticsNames.RewardedAdCompleted), "no completion event without a reward");

            A.AdPol.Reset(); A.MockAds.NextResult = AdResult.Completed;
            A.WatchRewarded("test_placement", () => rewards++);
            yield return null;
            Assert.AreEqual(1, rewards);
            Assert.AreEqual(1, rec.Count(AnalyticsNames.RewardedAdCompleted));
            var e = rec.Last(AnalyticsNames.RewardedAdCompleted);
            Assert.AreEqual("test_placement", e[AnalyticsNames.AdPlacement]);
            Assert.AreEqual("rewarded", e[AnalyticsNames.AdFormat]);
            Assert.AreEqual(A.SessionId, e[AnalyticsNames.SessionId]);
        }

        [UnityTest]
        public IEnumerator FirebaseAutomaticEventsAreNeverLoggedByTheGame()
        {
            yield return PlayLevel(1);
            foreach (var auto in new[] { "first_open", "session_start", "ad_impression" })
                Assert.AreEqual(0, rec.Count(auto), auto + " is collected automatically by Firebase; logging it would double-count");
        }
    }
}
