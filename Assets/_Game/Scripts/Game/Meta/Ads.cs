using System;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>Something that can show one full-screen ad between levels.</summary>
    public interface IAdProvider
    {
        bool Ready { get; }
        void Show(Action closed);
        /// <summary>Every frame: load the next ad when it is time.</summary>
        void Tick();
    }

    /// <summary>
    /// The one ad: after every finished level, once the map has loaded (never at the start of a level: Google Play forbids
    /// that). None for a player who bought the game (Profile.allLevels), none during play, none on a retry, which never
    /// passes the map. The ads are Google AdMob's (AdMobAds, with its ids in AdIds). With no ad waiting (no internet, or Google
    /// had none that is clean enough) nothing is shown and play simply continues.
    /// </summary>
    public static class Ads
    {
        public static IAdProvider Provider;

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Provider = null;

        /// <summary>Once, when the game starts. A player who bought the game never starts the ads at all; the Editor has none either.</summary>
        public static void Start(bool bought)
        {
            if (bought || Provider != null) return;
            if (Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer) return;
            try
            {
                var admob = new AdMobAds();
                admob.Init();
                Provider = admob;
            }
            catch (Exception e) { Debug.LogWarning("[Alhaq] ads off: " + e.Message); }
        }

        /// <summary>Every frame, while the game is not bought.</summary>
        public static void Tick(bool bought) { if (!bought) Provider?.Tick(); }

        /// <summary>True when a finished level would be followed by an ad: the next level then goes by way of the map.</summary>
        public static bool WouldShow(bool bought) => !bought && Provider != null && Provider.Ready;

        /// <summary>The map is up after a finished level: show the ad if there is one, then continue either way.</summary>
        public static void OnMap(bool bought, Action next)
        {
            if (!WouldShow(bought)) { next?.Invoke(); return; }
            bool done = false;
            void Go() { if (done) return; done = true; next?.Invoke(); }
            try { Provider.Show(Go); }
            catch (Exception e)
            {
                Debug.LogWarning("[Alhaq] ad failed: " + e.Message);
                Go();
            }
        }
    }
}
