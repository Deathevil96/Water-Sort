using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PaintSort.EditorTools
{
    /// <summary>
    /// Editor helpers for the Ad Recording Studio: adds the three ad formats (9:16, 1:1, 16:9) to the Game view size list so a take can be framed
    /// exactly, and opens the Unity Recorder window. Editor only; nothing here goes into a build.
    /// </summary>
    public static class AdStudioEditor
    {
        static readonly (string label, int w, int h)[] Sizes =
        {
            ("Palette Pour Ad 9x16 portrait 1080x1920", 1080, 1920),
            ("Palette Pour Ad 1x1 square 1080x1080", 1080, 1080),
            ("Palette Pour Ad 16x9 landscape 1920x1080", 1920, 1080),
        };

        [MenuItem("Paint Sort/Ad Studio/Add ad sizes to Game view (9:16, 1:1, 16:9)")]
        public static void AddGameViewSizes()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                var groupType = asm.GetType("UnityEditor.GameViewSizeGroupType");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = single.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                var getGroup = sizesType.GetMethod("GetGroup");
                var fixedRes = Enum.Parse(sizeKind, "FixedResolution");
                int added = 0;
                foreach (var gname in new[] { "Standalone", "Android" })
                {
                    var group = getGroup.Invoke(instance, new[] { Enum.Parse(groupType, gname) });
                    var gt = group.GetType();
                    var getTexts = gt.GetMethod("GetDisplayTexts");
                    var texts = (string[])getTexts.Invoke(group, null);
                    foreach (var s in Sizes)
                    {
                        if (Array.Exists(texts, t => t != null && t.Contains(s.label))) continue;
                        var size = Activator.CreateInstance(sizeType, fixedRes, s.w, s.h, s.label);
                        gt.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                        added++;
                    }
                }
                Debug.Log("[AD STUDIO] Game view sizes added: " + added + " (pick them in the Game tab's aspect dropdown)");
            }
            catch (Exception e) { Debug.LogWarning("[AD STUDIO] Could not add Game view sizes automatically (" + e.Message + "). Add them by hand: Game tab > + : Fixed Resolution 1080x1920, 1080x1080, 1920x1080."); }
        }

        [MenuItem("Paint Sort/Ad Studio/Open Recorder window")]
        public static void OpenRecorder()
        {
            if (!EditorApplication.ExecuteMenuItem("Window/General/Recorder/Recorder Window"))
                Debug.LogWarning("[AD STUDIO] Recorder window not found. Is the Unity Recorder package (com.unity.recorder) installed?");
        }
    }
}
