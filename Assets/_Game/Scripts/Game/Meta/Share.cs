using System;
using System.IO;
using UnityEngine;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// Hands a share image to the OS share sheet (update 1.7). On iPhone it calls AlhaqShare.mm (UIActivityViewController),
    /// on Android an ACTION_SEND intent; elsewhere (the Editor) it just saves the PNG and reports the path. The game does
    /// no uploading of its own.
    /// </summary>
    public static class Share
    {
        public static bool Supported =>
            Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android;

        /// <summary>Writes the PNG to a temp file and opens the share sheet. Returns the file path (for the Editor/tests).</summary>
        public static string Image(byte[] png, string text)
        {
            if (png == null || png.Length == 0) return null;
            string path = Path.Combine(Application.temporaryCachePath, "alhaq_share.png");
            try { File.WriteAllBytes(path, png); }
            catch (Exception e) { Debug.LogWarning("share: could not write image: " + e.Message); return null; }

#if UNITY_IOS && !UNITY_EDITOR
            AlhaqShare_Image(path, text);
#elif UNITY_ANDROID && !UNITY_EDITOR
            ShareAndroid(path, text);
#else
            Debug.Log("share (no OS sheet here): " + path);
#endif
            return path;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AlhaqShare_Image(string path, string text);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        static void ShareAndroid(string path, string text)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var fileClass = new AndroidJavaClass("java.io.File"))
                using (var file = new AndroidJavaObject("java.io.File", path))
                using (var provider = new AndroidJavaClass("androidx.core.content.FileProvider"))
                {
                    string authority = activity.Call<string>("getPackageName") + ".fileprovider";
                    AndroidJavaObject uri;
                    try { uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", activity, authority, file); }
                    catch { using (var u = new AndroidJavaClass("android.net.Uri")) uri = u.CallStatic<AndroidJavaObject>("fromFile", file); }

                    using (var intent = new AndroidJavaObject("android.content.Intent"))
                    {
                        intent.Call<AndroidJavaObject>("setAction", intent.GetStatic<string>("ACTION_SEND")).Dispose();
                        intent.Call<AndroidJavaObject>("setType", "image/png").Dispose();
                        using (var extraStream = new AndroidJavaClass("android.content.Intent"))
                            intent.Call<AndroidJavaObject>("putExtra", intent.GetStatic<string>("EXTRA_STREAM"), uri).Dispose();
                        intent.Call<AndroidJavaObject>("putExtra", intent.GetStatic<string>("EXTRA_TEXT"), text).Dispose();
                        intent.Call<AndroidJavaObject>("addFlags", 1).Dispose();   // FLAG_GRANT_READ_URI_PERMISSION
                        using (var chooser = new AndroidJavaClass("android.content.Intent"))
                        using (var pick = chooser.CallStatic<AndroidJavaObject>("createChooser", intent, text))
                            activity.Call("startActivity", pick);
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("share (android): " + e.Message); }
        }
#endif
    }
}
