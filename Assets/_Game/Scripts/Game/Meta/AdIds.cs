namespace Alhaq.Game.Meta
{
    /// <summary>
    /// The one place for the AdMob ids. Fill in the four lines below from admob.google.com once the account exists:
    /// the app id has a «~» in it (Apps > App settings), the ad unit id a «/» (Apps > Ad units, one Interstitial for each
    /// phone system). They are not secrets: every published app carries them.
    ///
    /// While a phone system's two lines are empty, that system runs on Google's own published test ids: real loading and
    /// showing, with ads marked «Test Ad», no account needed and no money. Never tap real ads to test: Google closes
    /// accounts for it.
    /// </summary>
    public static class AdIds
    {
        // ------------------------------------------------------------ fill in from AdMob
        const string AndroidApp = "";                // ca-app-pub-0000000000000000~0000000000
        const string AndroidInterstitial = "";       // ca-app-pub-0000000000000000/0000000000
        const string IosApp = "";                    // ca-app-pub-0000000000000000~0000000000
        const string IosInterstitial = "";           // ca-app-pub-0000000000000000/0000000000
        // ------------------------------------------------------------------------------

        // Google's test ids (developers.google.com/admob/unity/test-ads)
        const string TestAndroidApp = "ca-app-pub-3940256099942544~3347511713";
        const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        const string TestIosApp = "ca-app-pub-3940256099942544~1458002511";
        const string TestIosInterstitial = "ca-app-pub-3940256099942544/4411468910";

        /// <summary>Both real ids are filled in (one without the other would mix a real app with test ads, or the other way round).</summary>
        public static bool Real(bool android) => android
            ? AndroidApp.Length > 0 && AndroidInterstitial.Length > 0
            : IosApp.Length > 0 && IosInterstitial.Length > 0;

        /// <summary>The app id, written into the built app by Editor/AdSetup.</summary>
        public static string App(bool android) => android
            ? (Real(true) ? AndroidApp : TestAndroidApp)
            : (Real(false) ? IosApp : TestIosApp);

        /// <summary>The full-screen ad shown on the map.</summary>
        public static string Interstitial(bool android) => android
            ? (Real(true) ? AndroidInterstitial : TestAndroidInterstitial)
            : (Real(false) ? IosInterstitial : TestIosInterstitial);
    }
}
