using System.Collections;
using NUnit.Framework;
using PaintSort.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace PaintSort.Tests
{
    /// <summary>
    /// Regression tests for the save-overwrite bug: a PlayMode run used to re-write the player's real save file
    /// (the app boots on its own and flushes before a test can redirect it). These prove it no longer can.
    /// </summary>
    [PrebuildSetup(typeof(PlayModeSaveIsolation)), PostBuildCleanup(typeof(PlayModeSaveIsolation))]
    public class SaveIsolationTests
    {
        static App A => App.I;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new WaitUntil(() => App.I != null && App.I.Lives != null);
        }

        [Test]
        public void GameIsNotWritingToTheRealSaveFile()
        {
            Assert.AreNotEqual(SaveService.RealSavePath, A.Save.FilePath, "the running game is pointed at the player's real save during a test run");
        }

        [UnityTest]
        public IEnumerator PersistAndFlushLeaveTheRealSaveUntouched()
        {
#if UNITY_EDITOR
            var recorded = UnityEditor.SessionState.GetString(PlayModeSaveIsolation.RealFingerprintKey, "");
#else
            string recorded = "";
#endif
            Assert.IsNotEmpty(recorded, "the pre-run fingerprint of the real save was not recorded (the prebuild hook did not run)");

            A.Persist(); A.FlushSave();                      // the exact calls that used to overwrite the real file
            yield return null;
            A.Persist(); A.FlushSave();
            yield return new WaitForSecondsRealtime(1.2f);   // past the write-behind interval

            Assert.AreEqual(recorded, PlayModeSaveIsolation.Fingerprint(SaveService.RealSavePath), "the player's real save file changed during the test run");
        }
    }
}
