using System.IO;
using NUnit.Framework;

namespace PaintSort.Tests
{
    /// <summary>
    /// Guards against double-counting: first_open, session_start and ad_impression (AdMob revenue, once AdMob is linked to Firebase) are collected
    /// by Firebase itself. No game script may log them by name.
    /// </summary>
    public class NoDuplicateAutoEventsTests
    {
        [Test] public void GameScriptsNeverLogFirebaseAutomaticEvents()
        {
            foreach (var file in Directory.GetFiles("Assets/Scripts/Game", "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                foreach (var name in new[] { "first_open", "session_start", "ad_impression" })
                    Assert.IsFalse(text.Contains("\"" + name + "\""), file + " logs \"" + name + "\" by hand (Firebase does this automatically)");
            }
        }

        [Test] public void NoOnAdPaidHandlerSendsRevenueToFirebaseByHand()
        {
            // Revenue reaches Firebase through the AdMob <-> Firebase link. A manual OnAdPaid logger would count every impression twice.
            foreach (var file in Directory.GetFiles("Assets/Scripts/Game", "*.cs", SearchOption.AllDirectories))
                Assert.IsFalse(File.ReadAllText(file).Contains("OnAdPaid"), file + " subscribes to OnAdPaid: see docs/AD_LAUNCH_CHECKLIST.md before adding revenue logging");
        }
    }
}
