using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Colorfall.Visual
{
    /// <summary>Shared materials (created once, reused everywhere so the SRP batcher can batch them).</summary>
    public static class Mats
    {
        static CFShaderSet set;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static CFShaderSet Shaders
        {
            get
            {
                if (set == null) set = Resources.Load<CFShaderSet>("CFShaderSet");
                return set;
            }
        }

        static Material Get(string key, System.Func<Material> make)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.name = "cf_" + key;
            cache[key] = m;
            return m;
        }

        public static Material Ceramic(Color c, float gloss = 48f, float spec = 0.45f, bool restorable = false, float rim = 0.25f, float emission = 0f)
        {
            string key = "ceramic_" + ColorUtility.ToHtmlStringRGB(c) + gloss + "_" + spec + restorable + rim + emission;
            return Get(key, () =>
            {
                var m = new Material(Shaders.ceramic);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Gloss", gloss);
                m.SetFloat("_Spec", spec);
                m.SetFloat("_Rim", rim);
                m.SetFloat("_Restorable", restorable ? 1 : 0);
                m.SetFloat("_Emission", emission);
                return m;
            });
        }

        public static Material Porcelain => Ceramic(Color.white, 60f, 0.5f);
        public static Material PorcelainRestorable => Ceramic(Color.white, 60f, 0.5f, true);
        public static Material Glaze(Color c) => Ceramic(c, 70f, 0.6f, true, 0.3f);

        public static Material Brass => Get("brass", () =>
        {
            var m = new Material(Shaders.ceramic);
            m.SetColor("_BaseColor", Palette.Brass);
            m.SetFloat("_Gloss", 36f);
            m.SetFloat("_Spec", 1.1f);
            m.SetFloat("_Metal", 1f);
            m.SetFloat("_Rim", 0.15f);
            m.SetFloat("_Wrap", 0.3f);
            return m;
        });

        public static Material Copper => Get("copper", () =>
        {
            var m = new Material(Shaders.ceramic);
            m.SetColor("_BaseColor", Palette.Copper);
            m.SetFloat("_Gloss", 30f);
            m.SetFloat("_Spec", 1f);
            m.SetFloat("_Metal", 1f);
            m.SetFloat("_Rim", 0.15f);
            m.SetFloat("_Restorable", 1f);
            return m;
        });

        public static Material Glass => Get("glass", () =>
        {
            var m = new Material(Shaders.glass);
            m.SetColor("_Tint", new Color(0.80f, 0.92f, 1f));
            m.SetFloat("_Alpha", 0.24f);
            m.SetFloat("_EdgeAlpha", 0.82f);
            m.SetFloat("_EdgePower", 1.8f);
            m.SetFloat("_Spec", 2.2f);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        });

        public static Material GlassThick => Get("glass_thick", () =>
        {
            var m = new Material(Glass);
            m.SetFloat("_Alpha", 0.18f);
            m.SetFloat("_EdgeAlpha", 0.7f);
            return m;
        });

        public static Material GhostGlass(Color tint) => Get("ghost_" + ColorUtility.ToHtmlStringRGBA(tint), () =>
        {
            var m = new Material(Shaders.glass);
            m.SetColor("_Tint", tint);
            m.SetFloat("_Alpha", 0.25f);
            m.SetFloat("_EdgeAlpha", 0.85f);
            m.SetFloat("_Glow", 0.6f);
            m.renderQueue = (int)RenderQueue.Transparent + 5;
            return m;
        });

        /// <summary>Liquid material. Colour and fill are set per renderer through MaterialPropertyBlocks.</summary>
        public static Material Liquid => Get("liquid", () => new Material(Shaders.liquid));

        public static Material Background => Get("background", () => new Material(Shaders.background));

        public static Material Unlit(Color c, bool additive = false, float pulse = 0f, bool zwrite = false)
        {
            string key = "unlit_" + ColorUtility.ToHtmlStringRGBA(c) + additive + pulse + zwrite;
            return Get(key, () =>
            {
                var m = new Material(Shaders.unlit);
                m.SetColor("_Color", c);
                m.SetFloat("_Pulse", pulse);
                m.SetFloat("_SrcBlend", additive ? (float)BlendMode.One : (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", zwrite ? 1 : 0);
                return m;
            });
        }

        public static Material ParticleAdd => Get("particle_add", () =>
        {
            var m = new Material(Shaders.particle);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            return m;
        });

        public static Material ParticleAlpha => Get("particle_alpha", () =>
        {
            var m = new Material(Shaders.particle);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Softness", 0.25f);
            return m;
        });

        public static Material ParticleRing => Get("particle_ring", () =>
        {
            var m = new Material(Shaders.particle);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_Ring", 1f);
            return m;
        });

        // ---- globals -------------------------------------------------------------

        static readonly int RestoreCenter = Shader.PropertyToID("_CF_RestoreCenter");
        static readonly int RestoreRadius = Shader.PropertyToID("_CF_RestoreRadius");
        static readonly int RestoreSoft = Shader.PropertyToID("_CF_RestoreSoft");
        static readonly int SkyColor = Shader.PropertyToID("_CF_SkyColor");
        static readonly int GroundColor = Shader.PropertyToID("_CF_GroundColor");
        static readonly int PaleTint = Shader.PropertyToID("_CF_PaleTint");

        public static void SetRestore(Vector3 center, float radius, float soft = 2.5f)
        {
            Shader.SetGlobalVector(RestoreCenter, center);
            Shader.SetGlobalFloat(RestoreRadius, radius);
            Shader.SetGlobalFloat(RestoreSoft, soft);
        }

        public static void SetAmbient(Color sky, Color ground, Color pale)
        {
            sky.a = 1; ground.a = 1; pale.a = 1;
            Shader.SetGlobalColor(SkyColor, sky);
            Shader.SetGlobalColor(GroundColor, ground);
            Shader.SetGlobalColor(PaleTint, pale);
        }
    }

    /// <summary>Per-renderer liquid parameters without breaking material sharing.</summary>
    public sealed class LiquidSurface
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int FillId = Shader.PropertyToID("_Fill");
        static readonly int InwardId = Shader.PropertyToID("_Inward");
        static readonly int VolumeId = Shader.PropertyToID("_Volume");
        static readonly int LevelId = Shader.PropertyToID("_Level");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble");
        static readonly int GlowId = Shader.PropertyToID("_Glow");

        public readonly Renderer Renderer;
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        public Color Color { get; private set; }
        public float Fill { get; private set; }
        public float Level { get; private set; }
        public readonly bool Volume;
        public readonly float LevelMin, LevelMax;

        public LiquidSurface(Renderer r, bool volume, float levelMin = 0f, float levelMax = 1f)
        {
            Renderer = r;
            Volume = volume;
            LevelMin = levelMin;
            LevelMax = levelMax;
            mpb.SetFloat(VolumeId, volume ? 1 : 0);
            mpb.SetFloat(GlowId, 0.35f);
            Set(Palette.Cyan, 0f, true);
        }

        public void Set(Color c, float fill, bool inward, float wobble = 0f)
        {
            Color = c;
            Fill = fill;
            mpb.SetColor(ColorId, c);
            mpb.SetFloat(InwardId, inward ? 1 : 0);
            if (Volume)
            {
                Level = Mathf.Lerp(LevelMin, LevelMax, Mathf.Clamp01(fill));
                mpb.SetFloat(LevelId, fill <= 0.001f ? LevelMin - 10f : Level);
                mpb.SetFloat(WobbleId, wobble);
                mpb.SetFloat(FillId, 1f);
            }
            else
            {
                mpb.SetFloat(FillId, fill);
            }
            Renderer.SetPropertyBlock(mpb);
            Renderer.enabled = fill > 0.001f;
        }

        public void SetGlow(float g)
        {
            mpb.SetFloat(GlowId, g);
            Renderer.SetPropertyBlock(mpb);
        }
    }
}
