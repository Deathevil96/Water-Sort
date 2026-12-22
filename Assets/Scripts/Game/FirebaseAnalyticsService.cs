#if PP_FIREBASE && UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using PaintSort.Core;
using Firebase;
using Firebase.Analytics;

namespace PaintSort.Game
{
    /// <summary>
    /// Google Analytics for Firebase behind <see cref="IAnalytics"/>. Collection starts OFF (manifest flag added by AndroidFirebasePostProcess)
    /// and is switched on only after the ad consent flow allows it (<see cref="EnableCollection"/>). Events logged before the SDK is ready or before consent wait in a small queue (nothing is sent without consent).
    /// Compiled only when the PP_FIREBASE define is set (after FirebaseAnalytics.unitypackage is imported) and on Android devices.
    /// </summary>
    public sealed class FirebaseAnalyticsService : IAnalytics
    {
        bool ready, wantCollection;
        // events logged before the SDK finished starting wait here (the callback may run on another thread, hence the lock)
        readonly object gate = new object();
        readonly List<KeyValuePair<string, Parameter[]>> pending = new List<KeyValuePair<string, Parameter[]>>();
        const int MaxPending = 50;

        public FirebaseAnalyticsService()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(t =>
            {
                if (t.Result != DependencyStatus.Available) { Log.W("ANALYTICS", "Firebase not available: " + t.Result); return; }
                lock (gate) ready = true;
                TryFlush();
            });
        }

        /// <summary>Called once the player's consent choice allows data use.</summary>
        public void EnableCollection()
        {
            lock (gate) wantCollection = true;
            TryFlush();
        }

        /// <summary>Once the SDK is ready AND the consent flow allowed data use: switch collection on and send what was waiting.</summary>
        void TryFlush()
        {
            List<KeyValuePair<string, Parameter[]>> flush;
            lock (gate)
            {
                if (!ready || !wantCollection) return;
                flush = new List<KeyValuePair<string, Parameter[]>>(pending); pending.Clear();
            }
            try { FirebaseAnalytics.SetAnalyticsCollectionEnabled(true); } catch (Exception e) { Log.W("ANALYTICS", "Enable failed: " + e.Message); }
            foreach (var e in flush) Send(e.Key, e.Value);
        }

        public void Event(string name, string detail = null)
        {
            if (detail == null) Dispatch(name, null);
            else Dispatch(name, new[] { new Parameter("detail", detail.Length > 100 ? detail.Substring(0, 100) : detail) });
        }

        public void Track(string name, params AnalyticsParam[] parameters)
        {
            var list = new Parameter[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                list[i] = p.IsNumber ? new Parameter(p.Key, p.Number) : new Parameter(p.Key, p.Text ?? "");
            }
            Dispatch(name, list);
        }

        void Dispatch(string name, Parameter[] ps)
        {
            lock (gate)
            {
                if (!ready || !wantCollection) { if (pending.Count < MaxPending) pending.Add(new KeyValuePair<string, Parameter[]>(name, ps)); return; }
            }
            Send(name, ps);
        }

        static void Send(string name, Parameter[] ps)
        {
            try { if (ps == null) FirebaseAnalytics.LogEvent(name); else FirebaseAnalytics.LogEvent(name, ps); }
            catch (Exception e) { Log.W("ANALYTICS", "LogEvent failed: " + e.Message); }
        }
    }
}
#endif
