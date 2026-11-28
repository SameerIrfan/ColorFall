using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Colorfall.EditorTools
{
    /// <summary>Import settings for generated art and audio (workflow P4.2 / P7.2).</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        const string UiDir = "Assets/_Colorfall/Resources/UI/";
        const string AudioDir = "Assets/_Colorfall/Resources/Audio/";
        const string IconDir = "Assets/_Colorfall/Art/Icon/";
        static Dictionary<string, int> slices;

        [System.Serializable] class Entry { public string k; public int v; }

        static Dictionary<string, int> Slices()
        {
            if (slices != null) return slices;
            slices = new Dictionary<string, int>();
            var path = UiDir + "slices.json";
            if (!File.Exists(path)) return slices;
            // tiny parser for {"name": 70, ...}
            var txt = File.ReadAllText(path).Trim().TrimStart('{').TrimEnd('}');
            foreach (var part in txt.Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length != 2) continue;
                var k = kv[0].Trim().Trim('"');
                if (int.TryParse(kv[1].Trim(), out var v)) slices[k] = v;
            }
            return slices;
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(UiDir))
            {
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.sRGBTexture = true;
                string name = Path.GetFileNameWithoutExtension(assetPath);
                var s = Slices();
                ti.spriteBorder = s.TryGetValue(name, out var b) ? new Vector4(b, b, b, b) : Vector4.zero;
                ti.spritePixelsPerUnit = 100;
                var android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.format = TextureImporterFormat.ASTC_4x4;
                android.maxTextureSize = 2048;
                ti.SetPlatformTextureSettings(android);
            }
            else if (assetPath.StartsWith(IconDir))
            {
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioDir)) return;
            var ai = (AudioImporter)assetImporter;
            bool music = Path.GetFileName(assetPath).StartsWith("music_");
            var s = ai.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.55f : 0.7f;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
            ai.loadInBackground = music;
        }
    }
}
