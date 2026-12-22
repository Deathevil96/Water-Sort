using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace PaintSort.EditorTools
{
    /// <summary>
    /// The Firebase local Maven repo is referenced in the generated settings.gradle as a file:// URI built from the project folder. When the folder
    /// name contains a space ("Water Sort") Gradle fails with "Cannot convert URI 'file:///.../Water Sort/...' to a file". The Android Resolver rewrites
    /// the template, so the fix is applied to the generated settings.gradle here: spaces become %20. Does nothing when the path has no spaces.
    /// </summary>
    public sealed class AndroidGradlePathFix : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 9000;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string settings = Path.Combine(Path.GetDirectoryName(unityLibraryPath) ?? "", "settings.gradle");
            if (!File.Exists(settings)) return;
            var lines = File.ReadAllLines(settings);
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                if (!l.Contains("def unityProjectPath") || l.Contains("%20") || !l.Contains(" ") ) continue;
                int start = l.IndexOf("file:///", System.StringComparison.Ordinal);
                int end = l.IndexOf("/$", System.StringComparison.Ordinal);
                if (start < 0 || end < start) continue;
                string path = l.Substring(start, end - start).Replace(" ", "%20");
                lines[i] = l.Substring(0, start) + path + l.Substring(end);
                changed = true;
            }
            if (changed) { File.WriteAllLines(settings, lines); Debug.Log("[BUILD] settings.gradle: spaces in the project path encoded for Gradle"); }
        }
    }
}
