using Colorfall.Visual;
using UnityEngine;

namespace Colorfall.Gameplay
{
    /// <summary>
    /// All particle effects, built in code with the procedural particle shader (no textures).
    /// One ParticleSystem per effect type; effects are emitted with per-call colour/position (pooled by design).
    /// </summary>
    public sealed class FxPool : MonoBehaviour
    {
        ParticleSystem sparkle, splash, petals, ring, bubbles, dust;

        public static FxPool Create(Transform parent)
        {
            var go = new GameObject("FX");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<FxPool>();
            fx.sparkle = fx.Make("Sparkle", Mats.ParticleAdd, 0.45f, 0.06f, 0.14f, 1.6f, 0f, 200);
            fx.splash = fx.Make("Splash", Mats.ParticleAlpha, 0.7f, 0.04f, 0.08f, 1.2f, 2.2f, 400);
            fx.petals = fx.Make("Petals", Mats.ParticleAlpha, 2.2f, 0.06f, 0.12f, 2.2f, 0.35f, 300);
            fx.ring = fx.Make("Ring", Mats.ParticleRing, 0.6f, 0.4f, 0.4f, 0f, 0f, 30);
            fx.bubbles = fx.Make("Bubbles", Mats.ParticleAdd, 0.9f, 0.02f, 0.04f, 0.25f, -0.4f, 200);
            fx.dust = fx.Make("Dust", Mats.ParticleAdd, 6f, 0.02f, 0.05f, 0.08f, -0.01f, 120);

            var sz = fx.ring.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.2f, 1, 3.2f));
            var rotP = fx.petals.rotationOverLifetime;
            rotP.enabled = true;
            rotP.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var noise = fx.petals.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.6f;
            var dn = fx.dust.noise;
            dn.enabled = true;
            dn.strength = 0.08f;
            dn.frequency = 0.3f;
            return fx;
        }

        ParticleSystem Make(string name, Material mat, float life, float size0, float size1, float speed, float gravity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.gravityModifier = gravity;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = -10;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Color c, int n, Vector3 vel, float spread, float sizeMul = 1f)
        {
            var main = ps.main;
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.04f,
                    velocity = vel + Random.insideUnitSphere * spread,
                    startColor = c,
                    startSize = Random.Range(main.startSize.constantMin, main.startSize.constantMax) * sizeMul,
                    startLifetime = Random.Range(main.startLifetime.constantMin, main.startLifetime.constantMax),
                };
                ps.Emit(ep, 1);
            }
        }

        public void Sparkle(Vector3 pos, Color c, int n = 18) => Emit(sparkle, pos, c, n, Vector3.up * 0.4f, 1.2f);

        public void Splash(Vector3 pos, Vector3 dir, Color c, int n = 3) => Emit(splash, pos, c, n, dir * 1.1f + Vector3.up * 0.6f, 0.5f);

        public void Bubbles(Vector3 pos, Color c, int n = 2) => Emit(bubbles, pos, Color.Lerp(c, Color.white, 0.5f), n, Vector3.up * 0.15f, 0.08f);

        public void Ring(Vector3 pos, Color c) => Emit(ring, pos, c, 1, Vector3.zero, 0f);

        public void Petals(Vector3 pos, Color c, int n = 40) => Emit(petals, pos, c, n, Vector3.up * 1.6f, 1.6f);

        public void Dust(Bounds area, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(Random.Range(area.min.x, area.max.x), Random.Range(0.2f, 1.6f), Random.Range(area.min.z, area.max.z));
                Emit(dust, p, new Color(1f, 0.95f, 0.8f, 0.5f), 1, Vector3.up * 0.03f, 0.03f);
            }
        }
    }
}
