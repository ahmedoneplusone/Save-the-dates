using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// Player builds. "Android APK" makes a file you can install straight onto a phone; "Android AAB" makes the
    /// bundle Google Play asks for. Both are signed with the upload key in Tools/_signing when it exists
    /// (that folder is kept out of git — back it up: every future update must be signed with the same key).
    /// Command line: Unity -batchmode -quit -projectPath . -executeMethod Alhaq.EditorTools.BuildTools.CommandLine [-aab]
    /// </summary>
    public static class BuildTools
    {
        const string OutDir = "Builds/Android/";
        const string SigningDir = "Tools/_signing/";
        const string SigningFile = SigningDir + "signing.json";

        [Serializable]
        class Signing
        {
            public string keystore = "aw-upload.keystore";      // the AW key (13 November 2026); the first key, alhaq-upload.keystore, is kept with signing-alhaq.json
            public string alias = "upload";
            public string password;
        }

        [MenuItem("Alhaq/Build/Android APK (install on a phone)", priority = 20)]
        public static void AndroidApk() => Android(false);

        [MenuItem("Alhaq/Build/Android AAB (Google Play)", priority = 21)]
        public static void AndroidAab() => Android(true);

        [MenuItem("Alhaq/Build/iOS Xcode project (finish on a Mac)", priority = 22)]
        public static void IosMenu() => IOS();

        [MenuItem("Alhaq/Build/Android Gradle project (build in the cloud)", priority = 23)]
        public static void AndroidExportMenu() => AndroidExport();

        [MenuItem("Alhaq/Build/Create Upload Key", priority = 40)]
        public static void CreateUploadKeyMenu() => Debug.Log("[Alhaq] " + CreateUploadKey());

        static string[] Scenes()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            return scenes.Length > 0 ? scenes : new[] { "Assets/_Game/Scenes/Main.unity" };
        }

        /// <summary>
        /// Exports the Xcode project to Builds/iOS/Xcode (Unity can do this on Windows; compiling, signing and
        /// uploading it needs Xcode on a Mac or a cloud Mac). Returns the folder, or null when the build failed.
        /// </summary>
        public static string IOS()
        {
            PrototypeSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                // the iOS-only editor code (IosPostBuild) is compiled in only after the switch: exporting in the same call
                // left UserNotifications out of the Xcode project, and build 18 did not link
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                Debug.LogError("[Alhaq] switched to iOS: wait for Unity to finish compiling, then export again.");
                return null;
            }
            EditorUserBuildSettings.development = false;
            const string dir = "Builds/iOS/Xcode";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = dir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[Alhaq] iOS Xcode project {s.result}: {Path.GetFullPath(dir)} ({s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors)");
            return s.result == BuildResult.Succeeded ? dir : null;
        }

        /// <summary>
        /// Exports the Android Gradle project to Builds/Android/Gradle for the cloud build (.github/workflows/android-apk.yml).
        /// Unity still writes the C++ that IL2CPP makes from the game's code; compiling it and Gradle's packaging (the
        /// heavy, memory-hungry part) run on a GitHub-hosted Windows machine. The export never uses the upload key, so
        /// no password lands in the exported files. Returns the folder, or null when the export failed.
        /// </summary>
        public static string AndroidExport()
        {
            PrototypeSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.Android.useCustomKeystore = false;
            const string dir = "Builds/Android/Gradle";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            bool wasExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes(),
                    locationPathName = dir,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"[Alhaq] Android Gradle project {s.result}: {Path.GetFullPath(dir)} ({s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors)");
                return s.result == BuildResult.Succeeded ? dir : null;
            }
            finally
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = wasExport;
            }
        }

        /// <summary>Batch-mode entry point for the cloud (.github/workflows/ios-cloud.yml): exports the Xcode project.</summary>
        public static void IosCommandLine() => EditorApplication.Exit(IOS() == null ? 1 : 0);

        /// <summary>Batch-mode entry point; exits with 0 when the build succeeded.</summary>
        public static void CommandLine()
        {
            bool aab = Environment.GetCommandLineArgs().Contains("-aab");
            string file = Android(aab);
            EditorApplication.Exit(file == null ? 1 : 0);
        }

        /// <summary>Builds the Android player and returns the output path, or null when the build failed.</summary>
        public static string Android(bool appBundle)
        {
            PrototypeSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.development = false;
            PlayerSettings.Android.splitApplicationBinary = false;

            string[] scenes = Scenes();
            Directory.CreateDirectory(OutDir);
            string file = OutDir + "SaveTheDates-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode
                        + (appBundle ? ".aab" : ".apk");

            bool signed = UseUploadKey();
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = file,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                long bytes = File.Exists(file) ? new FileInfo(file).Length : 0;
                Debug.Log($"[Alhaq] Android {(appBundle ? "AAB" : "APK")} {s.result}: {Path.GetFullPath(file)} "
                        + $"({bytes / (1024f * 1024f):0.0} MB, {s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors, "
                        + $"{(signed ? "signed with the upload key" : "debug key")})");
                return s.result == BuildResult.Succeeded ? file : null;
            }
            finally
            {
                // passwords are never written to ProjectSettings; clear the path too so the settings stay clean
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keyaliasName = "";
            }
        }

        static bool UseUploadKey()
        {
            if (!File.Exists(SigningFile)) return false;
            var s = JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile));
            string ks = Path.GetFullPath(Path.Combine(SigningDir, s.keystore));
            if (!File.Exists(ks) || string.IsNullOrEmpty(s.password)) return false;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = s.password;
            PlayerSettings.Android.keyaliasName = s.alias;
            PlayerSettings.Android.keyaliasPass = s.password;
            return true;
        }

        /// <summary>
        /// Makes the Google Play upload key (RSA 2048, valid ~27 years) with the JDK that ships with Unity's
        /// Android support, and writes its password next to it. Does nothing if a key already exists.
        /// </summary>
        public static string CreateUploadKey()
        {
            var s = File.Exists(SigningFile) ? JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile)) : new Signing();
            string ks = Path.GetFullPath(Path.Combine(SigningDir, s.keystore));
            if (File.Exists(ks)) return "upload key already exists: " + ks;
            string keytool = FindKeytool();
            if (keytool == null) return "keytool not found — install Android Build Support (it brings OpenJDK)";
            Directory.CreateDirectory(SigningDir);
            s.password = NewPassword(24);
            var psi = new ProcessStartInfo(keytool,
                $"-genkeypair -v -keystore \"{ks}\" -storetype PKCS12 -alias {s.alias} -keyalg RSA -keysize 2048 " +
                $"-validity 10000 -storepass {s.password} -dname \"CN=AW, O=AW, C=SA\"")     // the developer's signing name (the first key, kept as a backup, said Alhaq)
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            };
            using (var p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0 || !File.Exists(ks)) return "keytool failed: " + err;
            }
            File.WriteAllText(SigningFile, JsonUtility.ToJson(s, true));
            return "upload key created: " + ks + " (password in " + Path.GetFullPath(SigningFile) + ")";
        }

        static string FindKeytool()
        {
            string exe = Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool";
            string editorDir = Path.GetDirectoryName(EditorApplication.applicationPath);
            foreach (var root in new[]
            {
                Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "Data/PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "../PlaybackEngines/AndroidPlayer/OpenJDK"),
            })
            {
                string path = Path.Combine(root, "bin", exe);
                if (File.Exists(path)) return Path.GetFullPath(path);
            }
            return null;
        }

        static string NewPassword(int length)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            var bytes = new byte[length];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
        }
    }
}
