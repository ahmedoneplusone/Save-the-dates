using System;
using System.Runtime.InteropServices;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>A player's cloud: where one copy of the save is kept under CloudSave.Key.</summary>
    public interface ICloudStore
    {
        /// <summary>Sign in or attach; ready(true) once loads and saves can go through, ready(false) if this phone has no cloud.</summary>
        void Start(string listener, Action<bool> ready);
        void Load(Action<string> done);
        void Save(string json);
    }

    /// <summary>
    /// Keeps the save in the player's cloud as well as on the phone (CloudSave says how the two are merged): iCloud on
    /// iPhone (ICloudKeyValueStore), Play Games saved games on Android (PlayGamesStore, in its own assembly, which only
    /// builds once the Google plugin is in and ALHAQ_PGS is defined). With neither, as in the Editor, it does nothing.
    ///
    /// When it starts, the cloud copy is merged in; every save is sent up a few seconds later (several saves in a row go up
    /// once), and at once when the game goes to the background. A copy changed on another phone while this one runs is
    /// merged when the player is off the play screen, so a level never changes under him.
    /// </summary>
    public sealed class CloudSync
    {
        /// <summary>Set by the Play Games assembly when it is built in.</summary>
        public static Func<ICloudStore> AndroidFactory;

        const float PushDelay = 4f;
        readonly Func<Profile> _profile;
        readonly Action _merged;
        readonly ICloudStore _store;
        bool _ready, _pending, _changed;
        float _pushAt = -1f;

        public bool Active => _store != null && _ready;

        /// <summary>
        /// The first cloud copy has been merged in, or there is none to wait for. Until then the phone's saves are not
        /// stamped as newer (App.Save), so on a new phone the cloud's wallet wins over a level played before sign-in.
        /// </summary>
        public bool Settled { get; private set; }

        /// <summary>merged: the cloud copy changed the profile (save it, refresh the screens).</summary>
        public CloudSync(Func<Profile> profile, Action merged, string listener)
        {
            _profile = profile;
            _merged = merged;
            _store = Pick();
            if (_store == null) { Settled = true; return; }
            try { _store.Start(listener, ok => { _ready = ok; if (ok) Pull(); else Settled = true; }); }
            catch (Exception e) { Settled = true; Debug.LogWarning("[Alhaq] cloud save off: " + e.Message); }
        }

        static ICloudStore Pick()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new ICloudKeyValueStore();
#elif UNITY_ANDROID && !UNITY_EDITOR
            return AndroidFactory?.Invoke();
#else
            return null;
#endif
        }

        /// <summary>The phone's save was written: send it up soon.</summary>
        public void Saved()
        {
            if (_store == null) return;
            _pending = true;
            if (_pushAt < 0f) _pushAt = Time.unscaledTime + PushDelay;
        }

        /// <summary>Another phone changed the cloud copy (iCloud tells us); merged at the next safe moment.</summary>
        public void ChangedElsewhere() => _changed = true;

        /// <summary>The game goes to the background: send up what is waiting.</summary>
        public void Flush()
        {
            if (_pending && Active) Push();
        }

        /// <summary>Every frame. safe: off the play screen, where the profile may change under the player.</summary>
        public void Tick(bool safe)
        {
            if (!Active) return;
            if (_pending && _pushAt >= 0f && Time.unscaledTime >= _pushAt) Push();
            if (_changed && safe) { _changed = false; Pull(); }
        }

        void Pull()
        {
            try
            {
                _store.Load(json =>
                {
                    Settled = true;
                    if (CloudSave.Merge(_profile(), json)) _merged?.Invoke();
                    Push();                                      // the merged copy goes back up, so both sides agree
                });
            }
            catch (Exception e) { Settled = true; Debug.LogWarning("[Alhaq] cloud load failed: " + e.Message); }
        }

        void Push()
        {
            _pending = false;
            _pushAt = -1f;
            try { _store.Save(_profile().ToJson()); }
            catch (Exception e) { Debug.LogWarning("[Alhaq] cloud save failed: " + e.Message); }
        }
    }

#if UNITY_IOS && !UNITY_EDITOR
    /// <summary>
    /// iCloud key-value storage (NSUbiquitousKeyValueStore, up to 1 MB; the save is a few KB), through AlhaqCloud.mm. It
    /// needs the iCloud key-value entitlement, which the Xcode project only gets with CloudSettings.ICloud on and an
    /// Apple Developer Program team signing it; without it the store keeps nothing and the game plays on as before.
    /// iOS tells AlhaqCloud.mm when another device changes the copy, and it calls App.OnCloudChanged.
    /// </summary>
    sealed class ICloudKeyValueStore : ICloudStore
    {
        [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.U1)] static extern bool AlhaqCloud_Start(string listener);   // a C++ bool is one byte
        [DllImport("__Internal")] static extern string AlhaqCloud_Load(string key);
        [DllImport("__Internal")] static extern void AlhaqCloud_Save(string key, string value);

        public void Start(string listener, Action<bool> ready) => ready(AlhaqCloud_Start(listener));
        public void Load(Action<string> done) => done(AlhaqCloud_Load(CloudSave.Key));
        public void Save(string json) => AlhaqCloud_Save(CloudSave.Key, json);
    }
#endif
}
