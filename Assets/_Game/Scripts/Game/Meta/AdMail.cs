using System;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// «بلّغ عن إعلان» on a phone: remembers the codes of the last ads and hands the player a ready report (Core/AdReport).
    /// The page is Cards.ReportAd. What to do with a report that arrives: README, «A report about an ad».
    /// </summary>
    public static class AdMail
    {
        /// <summary>Where the reports go. Every player sees it, so it is the games' own address, never a private one.</summary>
        public const string Address = "";

        const string Key = "ads.seen";                       // this phone only: not in the save, not in the cloud

        /// <summary>An ad is about to open. Written down at once: a player may close the whole game because of it.</summary>
        public static void Seen(string code)
        {
            PlayerPrefs.SetString(Key, AdReport.Seen(PlayerPrefs.GetString(Key, ""), DateTime.UtcNow, code));
            PlayerPrefs.Save();
        }

        public static void NotSeen() => PlayerPrefs.SetString(Key, AdReport.NotSeen(PlayerPrefs.GetString(Key, "")));

        /// <summary>A player who bought the game sees no ads, but he may still report one from before.</summary>
        public static bool Offer(bool bought) => !bought || PlayerPrefs.GetString(Key, "").Length > 0;

        static string Subject => "Ad report: الحق التمر";

        static string Body => AdReport.Body("وش اللي ما ناسبك في الإعلان؟ اكتب لنا هنا، وإذا عندك صورة له أرفقها.",
            "خلّ السطور اللي تحت مثل ما هي، نلقى فيها الإعلان.",
            "الحق التمر " + Application.version, SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem, PlayerPrefs.GetString(Key, ""));

        public static void Write() => Application.OpenURL(AdReport.Link(Address, Subject, Body));

        public static void Copy() => GUIUtility.systemCopyBuffer = AdReport.Text(Address, Subject, Body);
    }
}
