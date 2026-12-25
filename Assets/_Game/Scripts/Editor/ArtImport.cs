using System.Collections.Generic;
using System.IO;
using Alhaq.Core;
using UnityEditor;
using UnityEngine;

namespace Alhaq.EditorTools
{
    /// <summary>
    /// Import settings for the concept art under Resources/Art: sprites at their concept size in board units
    /// (4 or 3 texture pixels per board unit, 0.01 world units per board unit), with the pivot recorded in
    /// manifest.json, no mipmaps, clamped, and up to 4096 px for the full-screen layers.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        public const string Root = "Assets/_Game/Resources/Art/";
        const float WorldPerBoardUnit = 0.01f;

        struct Entry { public float pxPerUnit, pivotX, pivotY, w, h; }
        static Dictionary<string, Entry> _manifest;

        static Dictionary<string, Entry> Manifest()
        {
            if (_manifest != null) return _manifest;
            _manifest = new Dictionary<string, Entry>();
            string path = Root + "manifest.json";
            if (!File.Exists(path)) return _manifest;
            var list = Json.Arr(Json.Parse(File.ReadAllText(path)));
            if (list == null) return _manifest;
            foreach (var o in list)
            {
                var d = Json.Obj(o);
                if (d == null) continue;
                string file = d.Str("file");
                if (file == null) continue;
                var pivot = Json.Obj(d.Get("pivot"));
                _manifest[file] = new Entry
                {
                    pxPerUnit = (float)d.Num("pxPerUnit", 4),
                    w = (float)d.Num("width", 1),
                    h = (float)d.Num("height", 1),
                    pivotX = pivot != null ? (float)pivot.Num("x", 0) : (float)d.Num("width", 1) / 2f,
                    pivotY = pivot != null ? (float)pivot.Num("y", 0) : (float)d.Num("height", 1) / 2f,
                };
            }
            return _manifest;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/_Game/Art/Icon/"))
            {
                // app icons stay full quality: the build scales them to every launcher size itself
                var icon = (TextureImporter)assetImporter;
                icon.textureType = TextureImporterType.Default;
                icon.textureCompression = TextureImporterCompression.Uncompressed;
                icon.mipmapEnabled = false;
                icon.npotScale = TextureImporterNPOTScale.None;
                icon.alphaIsTransparency = true;
                icon.maxTextureSize = 1024;
                return;
            }
            if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;
            var ti = (TextureImporter)assetImporter;
            string rel = assetPath.Substring(Root.Length);
            Manifest().TryGetValue(rel, out var e);
            if (e.pxPerUnit <= 0) e.pxPerUnit = 4;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.spritePixelsPerUnit = e.pxPerUnit / WorldPerBoardUnit;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(s);
            // manifest pivots are pixels from the bottom-left, like Unity's; Unity wants them as 0..1
            ti.spritePivot = e.w > 0 && e.h > 0 ? new Vector2(e.pivotX / e.w, e.pivotY / e.h) : new Vector2(0.5f, 0.5f);
        }

        /// <summary>
        /// Audio under Resources/Audio: the music loops stream from disk (Vorbis), the short effects are decompressed
        /// on load so they start instantly, all effects forced to mono to halve memory. The kid's voice lines are
        /// Vorbis at high quality rather than ADPCM: ADPCM's 4-bit steps add an audible grain to a clean voice.
        /// </summary>
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Game/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            string file = Path.GetFileName(assetPath);
            bool music = file.StartsWith("music_"), voice = file.StartsWith("voice_");
            var s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music || voice ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = music ? 0.6f : voice ? 0.85f : 1f;
            s.preloadAudioData = !music;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
            ai.loadInBackground = music;
            // (the music files are levelled to -14.5 LUFS before they come in, so their .meta files have Normalize off;
            // AudioImporter does not expose that setting to scripts, so it is kept in the .meta, not set here)
        }

        [MenuItem("Alhaq/Reimport Art", priority = 20)]
        public static void ReimportArt()
        {
            _manifest = null;
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
