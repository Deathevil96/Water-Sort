namespace PaintSort.Core
{
    /// <summary>
    /// Analytics event and parameter names (one place, no magic strings) and the pure rules deciding which milestone events fire.
    /// NOT logged by the game on purpose: first_open, session_start, ad_impression - Google Analytics for Firebase collects those automatically,
    /// and logging them again would double-count installs, sessions and ad revenue.
    /// </summary>
    public static class AnalyticsNames
    {
        // events
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string Level5Complete = "level_5_complete";
        public const string TutorialComplete = "tutorial_complete";
        public const string RewardedAdCompleted = "rewarded_ad_completed";

        // parameters
        public const string Level = "level";
        public const string LevelType = "level_type";
        public const string SessionId = "session_id";
        public const string Moves = "moves";
        public const string Resumed = "resumed";
        public const string FirstCompletion = "first_completion";
        public const string AdPlacement = "ad_placement";
        public const string AdFormat = "ad_format";
    }

    /// <summary>One event parameter: a string or a number.</summary>
    public readonly struct AnalyticsParam
    {
        public readonly string Key, Text; public readonly long Number; public readonly bool IsNumber;
        AnalyticsParam(string k, string t, long n, bool isNum) { Key = k; Text = t; Number = n; IsNumber = isNum; }
        public static AnalyticsParam Str(string key, string value) => new AnalyticsParam(key, value, 0, false);
        public static AnalyticsParam Num(string key, long value) => new AnalyticsParam(key, null, value, true);
    }

    public static class AnalyticsRules
    {
        /// <summary>The hand-made teaching levels are 1..LastTutorialLevel; finishing the last one for the first time is "tutorial complete".</summary>
        public const int LastTutorialLevel = 4;
        public const int EngagementMilestoneLevel = 5;

        /// <summary>Short level category for reports: tutorial, normal, hard, superhard, hidden or covered (mechanics win over difficulty).</summary>
        public static string LevelType(LevelDefinition def)
        {
            if (def == null) return "unknown";
            if (def.LevelId <= LastTutorialLevel) return "tutorial";
            if (def.CoveredCount > 0) return "covered";
            if (def.HiddenCount > 0) return "hidden";
            return def.Difficulty == Difficulty.SuperHard ? "superhard" : def.Difficulty == Difficulty.Hard ? "hard" : "normal";
        }

        /// <summary>True only the first time the player beats the last tutorial level.</summary>
        public static bool IsTutorialCompleteNow(int level, bool firstCompletion) => firstCompletion && level == LastTutorialLevel;

        /// <summary>True only the first time the player beats level 5.</summary>
        public static bool IsLevel5CompleteNow(int level, bool firstCompletion) => firstCompletion && level == EngagementMilestoneLevel;
    }
}
