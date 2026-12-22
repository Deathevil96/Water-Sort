using System.IO;
using System.Security.Cryptography;
using PaintSort.Game;
using UnityEngine.TestTools;

namespace PaintSort.Tests
{
    /// <summary>
    /// Runs in the Editor before a PlayMode run starts (and again after it ends). It points the game at a throw-away save file BEFORE Play mode begins,
    /// because the game boots itself the moment Play mode starts: left alone it would load, re-write and flush the player's real save (for example when the Editor
    /// loses focus during a background test run) before any test could swap the path. It also records a fingerprint of the real save so a test can prove it was not touched.
    /// </summary>
    public sealed class PlayModeSaveIsolation : IPrebuildSetup, IPostBuildCleanup
    {
        public static readonly string TempSave = Path.Combine(Path.GetTempPath(), "paintsort_playmode_session_save.json");
        public const string RealFingerprintKey = "pp_test_real_save_fingerprint";

        public void Setup()
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(SaveService.EditorTestPathKey, TempSave);
            UnityEditor.SessionState.SetString(RealFingerprintKey, Fingerprint(SaveService.RealSavePath));
#endif
        }

        public void Cleanup()
        {
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(SaveService.EditorTestPathKey);
            UnityEditor.SessionState.EraseString(RealFingerprintKey);
#endif
            DeleteTemp(TempSave);
            DeleteTemp(Path.Combine(Path.GetTempPath(), "paintsort_playmode_test_save.json"));
            DeleteTemp(Path.Combine(Path.GetTempPath(), "paintsort_playmode_analytics_save.json"));
        }

        /// <summary>"missing" when the file does not exist, otherwise an MD5 of its bytes (a fingerprint for change detection only).</summary>
        public static string Fingerprint(string path)
        {
            if (!File.Exists(path)) return "missing";
            using (var md5 = MD5.Create()) return System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(path)));
        }

        static void DeleteTemp(string path)
        {
            foreach (var p in new[] { path, path + ".tmp", path + ".corrupt" })
                try { if (File.Exists(p)) File.Delete(p); } catch { }
        }
    }
}
