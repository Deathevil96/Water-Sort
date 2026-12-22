#if PP_FIREBASE && UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using PaintSort.Core;
using UnityEngine;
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
        const string DevSendKey = "pp_dev_firebase_send";

        /// <summary>
        /// Development builds (Debug.isDebugBuild) keep Firebase collection OFF unless switched on in the debug menu, so test installs, test ads and
        /// recording sessions never add events or conversions to the production property. Release builds are never blocked by this.
        /// </summary>
        // Unity APIs (Debug.isDebugBuild, PlayerPrefs) may only be called on the main thread, but the consent and Firebase callbacks that reach
        // TryFlush arrive on other threads. So both values are read once in the constructor (main thread) and only the cached copies are used afterwards.
        readonly bool debugBuild;
        volatile bool devSendOn;
        bool DevBlocked => debugBuild && !devSendOn;
        public bool DevSend => !debugBuild || devSendOn;

        /// <summary>Main thread only (called from the debug menu).</summary>
        public void SetDevSend(bool on)
        {
            if (!debugBuild) return;
            devSendOn = on;
            PlayerPrefs.SetInt(DevSendKey, on ? 1 : 0); PlayerPrefs.Save();
            if (!on) { try { FirebaseAnalytics.SetAnalyticsCollectionEnabled(false); } catch (Exception e) { Log.W("ANALYTICS", "Disable failed: " + e.Message); } }
            TryFlush();
        }

        public FirebaseAnalyticsService()
        {
            debugBuild = Debug.isDebugBuild;                                  // constructed on the main thread (App.Awake)
            devSendOn = debugBuild && PlayerPrefs.GetInt(DevSendKey, 0) == 1;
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
                if (!ready || !wantCollection || DevBlocked) return;
                flush = new List<KeyValuePair<string, Parameter[]>>(pending); pending.Clear();
            }
            try { FirebaseAnalytics.SetAnalyticsCollectionEnabled(true); if (debugBuild) FirebaseAnalytics.SetUserProperty("build_type", "dev"); } catch (Exception e) { Log.W("ANALYTICS", "Enable failed: " + e.Message); }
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
                if (!ready || !wantCollection || DevBlocked) { if (pending.Count < MaxPending) pending.Add(new KeyValuePair<string, Parameter[]>(name, ps)); return; }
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
