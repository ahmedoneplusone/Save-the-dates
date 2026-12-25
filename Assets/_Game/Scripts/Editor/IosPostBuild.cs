using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEditor.Callbacks;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// Finishing touches on the exported Xcode project: Info.plist answers the App Store questions up front,
    /// and a small script restores the executable bits that a Windows export loses. The plist is edited as plain
    /// XML so this runs even on the first iOS build after switching platforms (no iOS-only API needed).
    /// </summary>
    public static class IosPostBuild
    {
        [PostProcessBuild(100)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            var doc = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(plistPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null }))
                doc.Load(reader);
            var dict = doc.SelectSingleNode("/plist/dict");
            if (dict == null) return;
            // no custom encryption (only Apple's HTTPS, and the game makes no network calls), so App Store
            // Connect does not ask the export-compliance question on every upload
            Set(doc, dict, "ITSAppUsesNonExemptEncryption", doc.CreateElement("false"));
            // the name under the icon; PRODUCT_NAME and CFBundleName stay ASCII so the .app/.ipa file names are clean
            Set(doc, dict, "CFBundleDisplayName", Str(doc, AppName.Display));
            // the game is Arabic only: the App Store lists Arabic as its language
            Set(doc, dict, "CFBundleDevelopmentRegion", Str(doc, "ar"));
            var langs = doc.CreateElement("array");
            langs.AppendChild(Str(doc, "ar"));
            Set(doc, dict, "CFBundleLocalizations", langs);
            // keep Apple's DOCTYPE exactly (an empty internal subset would be written as "[]")
            var dt = doc.DocumentType;
            if (dt != null) doc.ReplaceChild(doc.CreateDocumentType(dt.Name, dt.PublicId, dt.SystemId, null), dt);
            var settings = new XmlWriterSettings { Indent = true, IndentChars = "\t", Encoding = new UTF8Encoding(false), NewLineChars = "\n" };
            using (var writer = XmlWriter.Create(plistPath, settings)) doc.Save(writer);

            // Exported from Windows, shell scripts and tools lose their executable bit; run this once on the Mac.
            AddICloud(path);
            LinkFrameworks(path);

            File.WriteAllText(Path.Combine(path, "prepare_on_mac.sh"),
                "#!/bin/sh\n" +
                "# Run once on the Mac after copying this folder over from Windows: sh prepare_on_mac.sh\n" +
                "cd \"$(dirname \"$0\")\"\n" +
                "find . -name '*.sh' -exec chmod +x {} \\;\n" +
                "for f in MapFileParser usymtool usymtoolarm64; do [ -f \"$f\" ] && chmod +x \"$f\"; done\n" +
                "echo 'Ready: open Unity-iPhone.xcodeproj in Xcode, pick your Team under Signing, then Product > Archive.'\n");
        }

        /// <summary>
        /// Apple frameworks the game's own code needs: UserNotifications for the reminders (Unity's Mobile Notifications
        /// package calls UNUserNotificationCenter; its own post-build did not link it, and build 14 failed to link).
        /// </summary>
        static void LinkFrameworks(string path)
        {
#if UNITY_IOS
            string project = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
            var pbx = new UnityEditor.iOS.Xcode.PBXProject();
            pbx.ReadFromFile(project);
            pbx.AddFrameworkToProject(pbx.GetUnityFrameworkTargetGuid(), "UserNotifications.framework", false);
            pbx.WriteToFile(project);
#endif
        }

        /// <summary>The iCloud key-value storage capability for the cloud save, when CloudSettings.ICloud is on.</summary>
        static void AddICloud(string path)
        {
#if UNITY_IOS
#pragma warning disable CS0162   // a constant switch
            if (!CloudSettings.ICloud) return;
            string project = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
            var pbx = new UnityEditor.iOS.Xcode.PBXProject();
            pbx.ReadFromFile(project);
            var caps = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(project, "Unity-iPhone/alhaq.entitlements", null, pbx.GetUnityMainTargetGuid());
            caps.AddiCloud(true, false, false, false, null);
            caps.WriteToFile();
#pragma warning restore CS0162
#endif
        }

        static XmlElement Str(XmlDocument doc, string value)
        {
            var e = doc.CreateElement("string");
            e.InnerText = value;
            return e;
        }

        /// <summary>Sets a key in a plist dict (keys and values alternate), replacing any value already there.</summary>
        static void Set(XmlDocument doc, XmlNode dict, string key, XmlNode value)
        {
            foreach (XmlNode k in dict.ChildNodes)
            {
                if (k.Name != "key" || k.InnerText != key) continue;
                var old = k.NextSibling;
                while (old != null && old.NodeType != XmlNodeType.Element) old = old.NextSibling;
                if (old != null) dict.ReplaceChild(value, old);
                else dict.InsertAfter(value, k);
                return;
            }
            var keyElement = doc.CreateElement("key");
            keyElement.InnerText = key;
            dict.AppendChild(keyElement);
            dict.AppendChild(value);
        }
    }
}
