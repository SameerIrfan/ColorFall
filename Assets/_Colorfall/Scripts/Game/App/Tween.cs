using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colorfall
{
    public enum Ease { Linear, OutCubic, InCubic, InOutSine, OutBack, OutElastic, OutQuad, InOutCubic }

    /// <summary>Tiny allocation-light tween engine (replaces DOTween so no third-party download is needed).</summary>
    public sealed class Tween
    {
        public float Duration, Delay, Time;
        public Action<float> Update;
        public Action Done;
        public Ease Ease;
        public bool Unscaled;
        public object Owner;
        public bool Killed;

        public static float Evaluate(Ease e, float t)
        {
            t = Mathf.Clamp01(t);
            switch (e)
            {
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InCubic: return t * t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
                case Ease.OutBack:
                {
                    const float c1 = 1.70158f, c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                }
                case Ease.OutElastic:
                {
                    if (t <= 0f || t >= 1f) return t;
                    const float c4 = 2f * Mathf.PI / 3f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
                }
            }
            return t;
        }

        public void Kill() { Killed = true; }

        // ------------------------------------------------------------ API

        public static Tween Run(float duration, Action<float> update, Ease ease = Ease.OutCubic, Action done = null, float delay = 0f, bool unscaled = true, object owner = null)
        {
            var t = new Tween { Duration = Mathf.Max(0.0001f, duration), Update = update, Ease = ease, Done = done, Delay = delay, Unscaled = unscaled, Owner = owner };
            TweenRunner.Instance.Add(t);
            return t;
        }

        public static Tween Delayed(float delay, Action done, bool unscaled = true, object owner = null) =>
            Run(0.0001f, null, Ease.Linear, done, delay, unscaled, owner);

        public static void KillOwner(object owner) => TweenRunner.Instance.KillOwner(owner);

        public static Tween Scale(Transform tr, Vector3 to, float duration, Ease ease = Ease.OutBack, float delay = 0f)
        {
            var from = tr.localScale;
            return Run(duration, k => { if (tr) tr.localScale = Vector3.LerpUnclamped(from, to, k); }, ease, null, delay, true, tr);
        }

        public static Tween Move(Transform tr, Vector3 to, float duration, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            var from = tr.localPosition;
            return Run(duration, k => { if (tr) tr.localPosition = Vector3.LerpUnclamped(from, to, k); }, ease, null, delay, true, tr);
        }

        public static Tween Rotate(Transform tr, Quaternion to, float duration, Ease ease = Ease.OutBack, float delay = 0f)
        {
            var from = tr.localRotation;
            return Run(duration, k => { if (tr) tr.localRotation = Quaternion.SlerpUnclamped(from, to, k); }, ease, null, delay, true, tr);
        }

        public static Tween Fade(CanvasGroup g, float to, float duration, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            var from = g.alpha;
            return Run(duration, k => { if (g) g.alpha = Mathf.LerpUnclamped(from, to, k); }, ease, done, delay, true, g);
        }

        public static Tween Punch(Transform tr, float amount = 0.15f, float duration = 0.35f)
        {
            var baseScale = tr.localScale;
            return Run(duration, k =>
            {
                if (!tr) return;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * amount * (1f - k * 0.5f);
                tr.localScale = baseScale * s;
            }, Ease.Linear, () => { if (tr) tr.localScale = baseScale; }, 0f, true, tr);
        }

        public static Tween Shake(Transform tr, float amount = 0.06f, float duration = 0.4f)
        {
            var basePos = tr.localPosition;
            return Run(duration, k =>
            {
                if (!tr) return;
                float a = amount * (1f - k);
                tr.localPosition = basePos + new Vector3(Mathf.Sin(k * 60f) * a, 0, Mathf.Cos(k * 47f) * a * 0.5f);
            }, Ease.Linear, () => { if (tr) tr.localPosition = basePos; }, 0f, true, tr);
        }
    }

    sealed class TweenRunner : MonoBehaviour
    {
        static TweenRunner instance;
        readonly List<Tween> active = new List<Tween>();
        readonly List<Tween> pending = new List<Tween>();

        public static TweenRunner Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Tweens]");
                    go.hideFlags = HideFlags.HideInHierarchy;
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<TweenRunner>();
                }
                return instance;
            }
        }

        public void Add(Tween t) => pending.Add(t);

        public void KillOwner(object owner)
        {
            if (owner == null) return;
            foreach (var t in active) if (ReferenceEquals(t.Owner, owner)) t.Killed = true;
            foreach (var t in pending) if (ReferenceEquals(t.Owner, owner)) t.Killed = true;
        }

        void Update()
        {
            if (pending.Count > 0) { active.AddRange(pending); pending.Clear(); }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var t = active[i];
                if (t.Killed) { active.RemoveAt(i); continue; }
                float dt = t.Unscaled ? UnityEngine.Time.unscaledDeltaTime : UnityEngine.Time.deltaTime;
                if (t.Delay > 0f) { t.Delay -= dt; if (t.Delay > 0f) continue; dt = -t.Delay; t.Delay = 0f; }
                t.Time += dt;
                float k = Mathf.Clamp01(t.Time / t.Duration);
                try { t.Update?.Invoke(Tween.Evaluate(t.Ease, k)); }
                catch (Exception e) { Debug.LogException(e); t.Killed = true; }
                if (k >= 1f)
                {
                    active.RemoveAt(i);
                    if (!t.Killed)
                    {
                        try { t.Done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                    }
                }
            }
        }
    }
}
