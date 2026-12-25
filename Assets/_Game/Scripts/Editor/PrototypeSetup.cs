using System.Collections.Generic;
using System.IO;
using Alhaq.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Alhaq.EditorTools
{
    /// <summary>Menu items under "Alhaq" that build the game scene and apply the store settings.</summary>
    public static class PrototypeSetup
    {
        public const string ScenePath = "Assets/_Game/Scenes/Main.unity";

        [MenuItem("Alhaq/Build Main Scene", priority = 1)]
        public static void BuildMainScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMainSceneSilently();
        }

        /// <summary>The whole game lives in one scene: a camera that fits the 390 x 844 frame, and the App.</summary>
        public static void BuildMainSceneSilently()
        {
            Directory.CreateDirectory("Assets/_Game/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.22f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.965f, 0.88f, 0.74f);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<CameraFit>();
            camGo.AddComponent<AudioListener>();

            var app = new GameObject("App");
            app.AddComponent<App>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Alhaq] Main scene saved to " + ScenePath + " and set as the only scene in the build.");
        }

        const string IconDir = "Assets/_Game/Art/Icon/";

        /// <summary>
        /// The app icon: one 1024 picture for every platform (iOS builds its sizes from it), plus Android's
        /// adaptive layers (sky background + kid foreground kept inside the 66 dp safe circle) and a round icon.
        /// The Android kinds only exist once Android Build Support is installed, so they are matched by name.
        /// </summary>
        public static string ApplyIcons()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "app_icon.png");
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "app_icon_round.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "icon_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "icon_fg.png");
            if (icon == null) return "no icon at " + IconDir;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var report = "default icon set";
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                string name = kind.ToString();
                foreach (var pi in icons)
                {
                    if (name.Contains("Adaptive")) pi.SetTextures(bg, fg);
                    else if (name.Contains("Round")) pi.SetTextures(round);
                    else pi.SetTextures(icon);
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
                report += "; android " + name + " x" + icons.Length;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Alhaq] Icons: " + report);
            return report;
        }

        [MenuItem("Alhaq/Apply Project Settings", priority = 2)]
        public static void ApplyProjectSettings()
        {
            // file-safe ASCII name; phones show «الحق التمر» under the icon (AppName.cs, IosPostBuild.cs)
            PlayerSettings.productName = "Save the Dates";
            PlayerSettings.companyName = "Alhaq";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.alhaq.savethedates");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.alhaq.savethedates");
            PlayerSettings.bundleVersion = "1.7.2";                 // 1.7.2: حمودي on both feet, a fixes and quality-of-life pass. 1.7.1: the خذروف thrown by its string and spinning upright, her own boosts, حارتي and الكشتة removed, the scrollbar, the title shows the chosen kid. 1.7.0: رؤيا, reminders, privacy, wind, region bosses, endless, catching round, win dances, living map, goals. 1.6.2: tips, the +1 ring takes a touching ball, the loader kid on both feet. 1.6.1: the top bar clear of the Dynamic Island, head-wear tiles drawn like the character. 1.6: one weapon button (نبّاطة, bow, football) with the special shot beside it, the bow a weapon of its own with its own shop shelf, the harvest-day climbers (the كَرّ climb, nets wrapped round the bunches). 1.5: every hit takes 1 (numbers halved from level 4), special shots are a stock, ball trails, boosts named by weapon. 1.4: slingshots and bows with trails and bags, the weapons shop, the archer aim, new voice lines. 1.3: حمودي, English, a 15-level first chapter and the unlock page, voice-only music, the new icon (1.2: the Arabic name, achievements, weekly challenge, golden goat)
            PlayerSettings.Android.bundleVersionCode = 18;          // raise with every upload (18: 1.7.2; 17: 1.7.1, the same number as the iOS build; 14: 1.7.0; 13: tips, the +1, the loader legs; 12: the top bar under the Dynamic Island, the head-wear tiles; 11: the weapon button, bows as their own weapon, the palm climbers; 10: one per hit, the special shots stock, the phone-test fixes; 9: the weapons update; 8: a 15-level first chapter and the unlock page, voice-only music, the three-dates icon, the phone-test fixes)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // 64-bit only: Google Play requires it, 32-bit-only phones are rare, and it halves the IL2CPP build
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.buildNumber = "18";       // CFBundleVersion; raise it with every TestFlight upload (18: 1.7.2; 17: 1.7.1; 16: رؤيا's خذروف, in-order levels, shop fixes)
            // Google Play: new apps and updates must target Android 16 (API 36) from 31 Aug 2026.
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            // Unity 6 lets every plan turn the Unity splash off; the title screen is our splash.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
            ApplyIcons();
            Debug.Log("[Alhaq] Player settings: «" + AppName.Display + "» (files: \"Save the Dates\"), portrait only, IL2CPP ARM64, com.alhaq.savethedates.");
        }
    }
}
