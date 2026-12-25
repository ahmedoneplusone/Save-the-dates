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
    /// The one ad, only between levels (Port Plan "Piffle's complaints, fixed"): none before level 6, at most one every
    /// 3 minutes, none right after a quick retry, never during play, never as a reward. Without an ad network set up,
    /// nothing is shown and play simply continues.
    /// </summary>
    public static class Ads
    {
        public const int FirstLevel = 6;
        public const float MinGapSeconds = 180f;
        public static IAdProvider Provider;
        static float _lastShown = -10000f;
        static bool _quickRetry;

        /// <summary>Call when the player retries straight from a result card: the next break stays ad-free.</summary>
        public static void NoteQuickRetry() => _quickRetry = true;

        public static bool WouldShow(int levelJustPlayed)
        {
            if (levelJustPlayed < FirstLevel) return false;
            if (_quickRetry) return false;
            if (Time.realtimeSinceStartup - _lastShown < MinGapSeconds) return false;
            return Provider != null && Provider.Ready;
        }

        /// <summary>Between levels: show the ad if the rules allow, then continue either way.</summary>
        public static void Between(int levelJustPlayed, Action next)
        {
            bool show = WouldShow(levelJustPlayed);
            _quickRetry = false;
            if (!show) { next?.Invoke(); return; }
            _lastShown = Time.realtimeSinceStartup;
            bool done = false;
            try
            {
                Provider.Show(() => { if (done) return; done = true; next?.Invoke(); });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Alhaq] ad failed: " + e.Message);
                if (!done) { done = true; next?.Invoke(); }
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
