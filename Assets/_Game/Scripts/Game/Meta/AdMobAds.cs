using System;
using Alhaq.Core;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// Google AdMob's full-screen ad, kept clean. Every request carries the two limits set in <see cref="Init"/>: the G
    /// rating (all ages) and child treatment, which also turns off ads chosen from what a person does elsewhere and keeps
    /// the phone's advertising id out of the request, so the game never asks to track. The topics (dating, sex, social
    /// casino, drugs) are blocked in AdMob's website, not here: README, «Purchase and ads».
    ///
    /// Google calls back on its own threads; everything that touches the game goes through ExecuteInUpdate.
    /// </summary>
    public sealed class AdMobAds : IAdProvider
    {
        InterstitialAd _ad;
        DateTime _loadedAt;
        bool _started, _loading, _showing;
        int _failures;
        float _retryAt;

        static bool Android => Application.platform == RuntimePlatform.Android;

        public void Init()
        {
            // before Initialize, so that no request ever goes out without them
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.G,
                AgeRestrictedTreatment = AgeRestrictedTreatment.Child,
                PublisherFirstPartyIdEnabled = false,           // no id of the player for the ads, not even one of our own
            });
            MobileAds.SetiOSAppPauseOnBackground(true);         // the game and its music stop under an ad, as they do on Android
            MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => _started = true));
        }

        public bool Ready => _ad != null && !_showing && _ad.CanShowAd() && AdTiming.Fresh(_loadedAt, DateTime.UtcNow);

        /// <summary>Keeps one ad waiting: loads the first, the next after each one shown, and again after a failure or an hour.</summary>
        public void Tick()
        {
            if (!_started || _loading || _showing) return;
            if (_ad != null)
            {
                if (AdTiming.Fresh(_loadedAt, DateTime.UtcNow)) return;
                _ad.Destroy();
                _ad = null;
            }
            if (Time.realtimeSinceStartup >= _retryAt) Load();
        }

        void Load()
        {
            _loading = true;
            InterstitialAd.Load(AdIds.Interstitial(Android), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    _retryAt = Time.realtimeSinceStartup + AdTiming.RetryAfter(++_failures);
                    Debug.Log("[Alhaq] no ad this time: " + (error != null ? error.GetMessage() : "nothing came"));
                    return;
                }
                _failures = 0;
                _ad = ad;
                _loadedAt = DateTime.UtcNow;
            }));
        }

        public void Show(Action closed)
        {
            var ad = _ad;
            _ad = null;
            _showing = true;
            void Over(bool seen) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (!_showing) return;                          // closed and failed can both come
                if (!seen) AdMail.NotSeen();
                _showing = false;
                ad.Destroy();
                closed?.Invoke();
            });
            ad.OnAdFullScreenContentClosed += () => Over(true);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.Log("[Alhaq] the ad did not open: " + error.GetMessage());
                Over(false);
            };
            AdMail.Seen(Code(ad));
            try { ad.Show(); }
            catch { _showing = false; AdMail.NotSeen(); throw; }        // Ads.OnMap goes on without it, and the next ad still loads
        }

        /// <summary>Google's code for this ad, for a player's report about it. An ad without one still shows.</summary>
        static string Code(InterstitialAd ad)
        {
            try { return ad.GetResponseInfo()?.GetResponseId() ?? ""; }
            catch (Exception e) { Debug.LogWarning("[Alhaq] no code for this ad: " + e.Message); return ""; }
        }
    }
}
