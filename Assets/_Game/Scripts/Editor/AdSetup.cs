using System.IO;
using System.Text;
using System.Xml;
using Alhaq.Game.Meta;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// What the ads need in the built app. Before every build the AdMob app ids go from <see cref="AdIds"/>, the one place
    /// they are written, into the ads plugin's own settings file, which it copies into Info.plist and AndroidManifest.xml.
    /// On Android the permissions for personal ads are taken out of the app: every ad request is a child-safe one, so
    /// the phone's advertising id is never used, and Google Play asks games for children not to request it.
    /// </summary>
    public sealed class AdSetup : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        static readonly string[] NotWanted =
        {
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
        };

        public int callbackOrder => -100;       // before the plugin reads its settings (-1 and 0)

        public void OnPreprocessBuild(BuildReport report)
        {
            Apply();
            bool android = report.summary.platform == BuildTarget.Android;
            if (!AdIds.Real(android)) Debug.LogWarning("[Alhaq] this build shows Google's TEST ads: AdIds.cs has no AdMob ids for " + (android ? "Android" : "iOS") + " yet.");
            if (Purchases.FreeUntilTheStoreOpens) Debug.LogWarning("[Alhaq] this build gives the full game for free when the store does not answer (Purchases.FreeUntilTheStoreOpens). Not for a public release.");
        }

        /// <summary>AdIds into the plugin's settings file (its class is internal, so by field name).</summary>
        public static void Apply()
        {
            var settings = AssetDatabase.LoadMainAssetAtPath(SettingsPath);
            if (settings == null) throw new BuildFailedException("[Alhaq] the ads plugin's settings are missing: " + SettingsPath);
            var so = new SerializedObject(settings);
            Set(so, "adMobAndroidAppId", AdIds.App(true));
            Set(so, "adMobIOSAppId", AdIds.App(false));
            if (so.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssets();
        }

        static void Set(SerializedObject so, string field, string value)
        {
            var p = so.FindProperty(field);
            if (p == null) throw new BuildFailedException("[Alhaq] the ads plugin has no setting called " + field + " any more: see AdSetup.");
            p.stringValue = value;
        }

        /// <summary>path is the unityLibrary module; the launcher's manifest next to it has the last word on permissions.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.GetFullPath(Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml"));
            if (!File.Exists(file)) throw new BuildFailedException("[Alhaq] no launcher manifest at " + file + ": the advertising id permission is still in.");
            var doc = new XmlDocument();
            doc.Load(file);
            RemovePermissions(doc);
            using (var writer = XmlWriter.Create(file, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) })) doc.Save(writer);
        }

        /// <summary>Tells Android's manifest merger to drop the permissions that the ad library brings.</summary>
        static void RemovePermissions(XmlDocument doc)
        {
            const string android = "http://schemas.android.com/apk/res/android", tools = "http://schemas.android.com/tools";
            var root = doc.DocumentElement;
            root.SetAttribute("xmlns:tools", tools);
            foreach (string name in NotWanted)
            {
                var e = doc.CreateElement("uses-permission");
                e.SetAttribute("name", android, name);
                e.SetAttribute("node", tools, "remove");
                root.AppendChild(e);
            }
        }
    }
}
