using System.IO;
using NUnit.Framework;
using PaintSort.Game;

namespace PaintSort.Tests
{
    /// <summary>The save file location rules: production uses the real path; a test or override only ever touches its own file.</summary>
    public class SaveServiceIsolationTests
    {
        static string Fingerprint(string path)
        {
            if (!File.Exists(path)) return "missing";
            using (var md5 = System.Security.Cryptography.MD5.Create()) return System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path)));
        }

        [Test]
        public void DefaultSaveIsTheRealPlayerFile()
        {
            var s = new SaveService();
            Assert.AreEqual(SaveService.RealSavePath, s.FilePath);
            Assert.AreEqual("paintsort_save.json", Path.GetFileName(s.FilePath));
            StringAssert.StartsWith(Path.GetFullPath(UnityEngine.Application.persistentDataPath), Path.GetFullPath(s.FilePath));
        }

        [Test]
        public void ServiceWithAnOverrideNeverTouchesTheRealSave()
        {
            var real = SaveService.RealSavePath;
            var before = Fingerprint(real);
            var tmp = Path.Combine(Path.GetTempPath(), "pp_editmode_isolation_" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var s = new SaveService(tmp);
                s.Data.gold = 12345; s.Save(); s.Load(); s.Delete();
                s.Data.gold = 777; s.Save();
                Assert.IsTrue(File.Exists(tmp), "the override file was not written");
                Assert.AreEqual(before, Fingerprint(real), "an override service changed the real save");
            }
            finally { foreach (var p in new[] { tmp, tmp + ".tmp", tmp + ".corrupt" }) if (File.Exists(p)) File.Delete(p); }
            Assert.IsFalse(File.Exists(tmp), "the temp file was not cleaned up");
        }

        [Test]
        public void EditorTestPathIsNullUnlessATestRunSetsIt()
        {
            var old = UnityEditor.SessionState.GetString(SaveService.EditorTestPathKey, "");
            try
            {
                UnityEditor.SessionState.EraseString(SaveService.EditorTestPathKey);
                Assert.IsNull(SaveService.EditorTestPath(), "with no test run the game must use the real save path");
                UnityEditor.SessionState.SetString(SaveService.EditorTestPathKey, "X:/throwaway.json");
                Assert.AreEqual("X:/throwaway.json", SaveService.EditorTestPath());
            }
            finally { if (old == "") UnityEditor.SessionState.EraseString(SaveService.EditorTestPathKey); else UnityEditor.SessionState.SetString(SaveService.EditorTestPathKey, old); }
        }
    }
}
