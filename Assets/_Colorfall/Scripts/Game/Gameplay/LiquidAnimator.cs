using System;
using System.Collections.Generic;
using Colorfall.Core;
using Colorfall.Shell;
using Colorfall.Visual;
using UnityEngine;

namespace Colorfall.Gameplay
{
    /// <summary>
    /// Plays a <see cref="FlowTimeline"/> on the board's liquid surfaces (GDD 2.5). Purely visual:
    /// the result was decided by the solver before playback starts.
    /// </summary>
    public sealed class LiquidAnimator : MonoBehaviour
    {
        BoardView board;
        FxPool fx;
        FlowTimeline timeline;
        SimResult result;
        float t;
        public float Speed = 1f;
        bool playing;
        Action done;
        readonly HashSet<int> started = new HashSet<int>();
        readonly HashSet<int> finished = new HashSet<int>();
        int satisfiedCount;
        float bubbleTimer;

        public bool Playing => playing;

        public void Init(BoardView b, FxPool f) { board = b; fx = f; }

        public void Play(SimResult res, FlowTimeline tl, Action onDone)
        {
            result = res;
            timeline = tl;
            t = 0f;
            started.Clear();
            finished.Clear();
            satisfiedCount = 0;
            done = onDone;
            playing = true;
            App.I?.Audio.Play("sim_start", 0.8f);
        }

        public void Stop()
        {
            playing = false;
            done = null;
        }

        /// <summary>Jump to the end state immediately (used when skipping).</summary>
        public void Finish()
        {
            if (!playing) return;
            t = timeline.Duration;
            Apply(true);
            Complete();
        }

        void Update()
        {
            if (!playing) return;
            t += Time.deltaTime * Speed;
            Apply(false);
            if (t >= timeline.Duration) Complete();
        }

        void Complete()
        {
            playing = false;
            var d = done;
            done = null;
            d?.Invoke();
        }

        void Apply(bool silent)
        {
            var ev = timeline.Events;
            bubbleTimer -= Time.deltaTime;
            bool doBubbles = bubbleTimer <= 0f;
            if (doBubbles) bubbleTimer = 0.12f;
            var audio = App.I?.Audio;
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i];
                if (e.T0 > t) break;
                bool first = started.Add(i);
                float dur = Mathf.Max(0.0001f, e.T1 - e.T0);
                float k = Mathf.Clamp01((t - e.T0) / dur);
                if (finished.Contains(i)) continue;
                if (k >= 1f) finished.Add(i);
                var view = board.ViewAt(e.Cell);
                if (view == null) continue;
                var color = Palette.Liquid(e.Color);
                var pos = board.CellPos(e.Cell);

                switch (e.Kind)
                {
                    case FlowEventKind.ArmFill:
                    {
                        var arm = view.ArmWorld(e.Dir);
                        arm?.Set(color, k, e.Inward);
                        if (first && !silent && e.Inward && view.Piece.Type != PieceType.Destination)
                            audio?.Play("flow_tick", 0.25f, 0.12f, 1f + Mathf.Min(0.6f, e.T0 * 0.08f), 0.06f);
                        break;
                    }
                    case FlowEventKind.Hub:
                    {
                        var hub = view.Hub;
                        switch (view.Piece.Type)
                        {
                            case PieceType.Source:
                                hub?.Set(color, Mathf.Lerp(0.82f, 0.42f, k), true, 0.01f);
                                if (first && !silent) audio?.Play("pour", 0.7f);
                                break;
                            case PieceType.Mixer:
                            {
                                hub?.Set(color, Mathf.Lerp(0.1f, 0.78f, k), true, 0.02f * (1f - k) + 0.005f);
                                if (doBubbles && !silent) fx.Bubbles(pos + Vector3.up * PieceBuilder.MixerY, color, 2);
                                if (first && !silent) { audio?.Play("mix", 0.8f); fx.Ring(pos + Vector3.up * 0.05f, color); }
                                break;
                            }
                            case PieceType.Reservoir:
                                hub?.Set(color, Mathf.Clamp01(e.Fill) * k * 0.92f, true, 0.01f);
                                if (first && !silent) audio?.Play("fill", 0.6f, 0.05f, 0.85f);
                                break;
                            case PieceType.Destination:
                                hub?.Set(color, Mathf.Min(1f, e.Fill) * k * 0.88f, true, 0.012f);
                                if (first && !silent) audio?.Play("fill", 0.7f);
                                if (doBubbles && !silent && k < 1f) fx.Bubbles(pos + Vector3.up * (PieceBuilder.DestGlobeY - 0.1f), color, 1);
                                break;
                            default:
                                hub?.Set(color, k, true, 0.01f);
                                break;
                        }
                        // junction bulbs fill with their arms
                        break;
                    }
                    case FlowEventKind.Release:
                        view.Hub?.Set(color, Mathf.Lerp(0.92f, 0.3f, k), true, 0.02f);
                        if (first && !silent) audio?.Play("valve", 0.8f);
                        break;
                    case FlowEventKind.Spill:
                    {
                        var edge = pos + new Vector3(e.Dir.Dx() * 0.5f, PieceBuilder.PipeY, e.Dir.Dy() * 0.5f);
                        if (!silent && doBubbles) fx.Splash(edge, new Vector3(e.Dir.Dx(), 0, e.Dir.Dy()), color, 3);
                        if (first && !silent) audio?.Play("spill", 0.7f);
                        break;
                    }
                    case FlowEventKind.Error:
                        if (first && !silent)
                        {
                            Tween.Shake(view.transform, 0.06f, 0.5f);
                            fx.Sparkle(pos + Vector3.up * 0.4f, new Color(1f, 0.35f, 0.3f), 14);
                            audio?.Play("error", 0.8f);
                        }
                        break;
                    case FlowEventKind.Satisfied:
                        if (first)
                        {
                            view.SetBloom(true, view.Piece.Color, !silent);
                            if (!silent)
                            {
                                fx.Sparkle(pos + Vector3.up * 0.9f, color, 26);
                                fx.Ring(pos + Vector3.up * 0.03f, color);
                                audio?.Play("chime", 0.8f, 0f, 1f + satisfiedCount * 0.125f);
                                App.I?.Haptics.Light();
                            }
                            satisfiedCount++;
                        }
                        break;
                }
                // bulbs of tees/crosses/splitters fill along with their inbound arm
                if (e.Kind == FlowEventKind.ArmFill && e.Inward && view.Hub != null)
                {
                    var tp = view.Piece.Type;
                    if (tp == PieceType.Tee || tp == PieceType.Cross || tp == PieceType.Splitter)
                        view.Hub.Set(color, Mathf.Max(view.Hub.Fill, Mathf.Clamp01((k - 0.6f) / 0.4f) * 0.95f), true, 0.01f);
                }
            }
        }
    }
}
