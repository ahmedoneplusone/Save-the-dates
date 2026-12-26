using System;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>Something that can show one full-screen ad between levels.</summary>
    public interface IAdProvider
    {
        bool Ready { get; }
        void Show(Action closed);
    }

    /// <summary>
    /// The one ad: after every finished level, once the map has loaded (never at the start of a level: Google Play forbids
    /// that). None for a player who bought the game (Profile.allLevels), none during play, none on a retry, which never
    /// passes the map. Without an ad network set up, nothing is shown and play simply continues.
    /// </summary>
    public static class Ads
    {
        public static IAdProvider Provider;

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

#if ALHAQ_LEVELPLAY
    /// <summary>
    /// LevelPlay interstitials (Unity's ad mediation). Enabled with the ALHAQ_LEVELPLAY scripting define once the
    /// Ads Mediation package is installed and the app keys from the LevelPlay dashboard are filled in below.
    /// </summary>
    public sealed class LevelPlayAds : IAdProvider
    {
        public const string AndroidAppKey = "";
        public const string IosAppKey = "";
        public const string AndroidInterstitial = "";
        public const string IosInterstitial = "";
        Unity.Services.LevelPlay.LevelPlayInterstitialAd _ad;
        Action _closed;

        public void Init()
        {
#if UNITY_ANDROID
            string key = AndroidAppKey, unit = AndroidInterstitial;
#else
            string key = IosAppKey, unit = IosInterstitial;
#endif
            if (string.IsNullOrEmpty(key)) return;
            Unity.Services.LevelPlay.LevelPlay.OnInitSuccess += _ =>
            {
                _ad = new Unity.Services.LevelPlay.LevelPlayInterstitialAd(unit);
                _ad.OnAdClosed += _ => { _closed?.Invoke(); _closed = null; _ad.LoadAd(); };
                _ad.OnAdDisplayFailed += (_, __) => { _closed?.Invoke(); _closed = null; _ad.LoadAd(); };
                _ad.LoadAd();
            };
            Unity.Services.LevelPlay.LevelPlay.Init(key);
        }

        public bool Ready => _ad != null && _ad.IsAdReady();

        public void Show(Action closed)
        {
            _closed = closed;
            _ad.ShowAd();
        }
    }
#endif
}
