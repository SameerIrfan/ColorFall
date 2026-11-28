using System;
using System.Collections.Generic;

namespace Colorfall.Core
{
    public enum FlowEventKind : byte
    {
        /// <summary>Liquid travels along one arm of a piece (port edge ↔ hub).</summary>
        ArmFill,
        /// <summary>The hub of a piece fills/works (source pour, mixer swirl, reservoir fill, destination fill).</summary>
        Hub,
        /// <summary>Liquid spills from an open end.</summary>
        Spill,
        /// <summary>An error shows at a piece.</summary>
        Error,
        /// <summary>A destination reached its goal.</summary>
        Satisfied,
        /// <summary>A reservoir opens its valve.</summary>
        Release,
    }

    public struct FlowEvent
    {
        public FlowEventKind Kind;
        public Cell Cell;
        public Dir Dir;
        /// <summary>For ArmFill: true = from port edge toward hub; false = hub toward port edge.</summary>
        public bool Inward;
        public LiquidColor Color;
        public float T0, T1;
        /// <summary>Hub fill fraction (0..1+) for destinations/reservoirs.</summary>
        public float Fill;
        public FailReason Error;

        public override string ToString() => Kind + " " + Cell + " " + Dir + (Inward ? " in" : " out") + " " + Color + " " + T0.ToString("0.00") + "-" + T1.ToString("0.00");
    }

    public sealed class FlowTimeline
    {
        public readonly List<FlowEvent> Events = new List<FlowEvent>();
        public float Duration;
    }

    /// <summary>
    /// Converts a solved <see cref="SimResult"/> into timed animation events. Purely cosmetic:
    /// the outcome is already decided by the solver.
    /// </summary>
    public static class TimelineBuilder
    {
        public const float ArmTime = 0.22f;
        public const float SourcePour = 0.45f;
        public const float SplitterDelay = 0.08f;
        public const float MixTime = 0.9f;
        public const float ReservoirFill = 0.8f;
        public const float ReservoirValve = 0.25f;
        public const float DestinationFill = 0.85f;
        public const float SpillTime = 0.9f;

        public static FlowTimeline Build(SimResult res, float speed = 1f)
        {
            var tl = new FlowTimeline();
            float k = 1f / Math.Max(0.1f, speed);
            // Time at which liquid reaches the outer edge of each node's port (arrival into neighbour)
            var portArrive = new Dictionary<long, float>();
            float end = 0f;

            foreach (var n in res.Ordered)
            {
                var p = n.Piece;
                // Arrival: when all inbound arms have finished filling
                float hubStart = 0f;
                bool any = false;
                for (int d = 0; d < 4; d++)
                {
                    if (n.Ports[d].Kind != PortFlowKind.In) continue;
                    var from = n.Cell.Step((Dir)d);
                    long key = PortKey(from, ((Dir)d).Opposite());
                    float t0 = portArrive.TryGetValue(key, out var t) ? t : 0f;
                    if (n.Ports[d].Amount <= 0) continue;
                    float t1 = t0 + ArmTime * k;
                    tl.Events.Add(new FlowEvent { Kind = FlowEventKind.ArmFill, Cell = n.Cell, Dir = (Dir)d, Inward = true, Color = n.Ports[d].Color, T0 = t0, T1 = t1 });
                    hubStart = Math.Max(hubStart, t1);
                    any = true;
                }

                float outStart;
                switch (p.Type)
                {
                    case PieceType.Source:
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Hub, Cell = n.Cell, Color = p.Color, T0 = 0f, T1 = SourcePour * k, Fill = 1f });
                        outStart = SourcePour * k;
                        break;
                    case PieceType.Mixer:
                        if (!any) continue;
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Hub, Cell = n.Cell, Color = n.OutAmount > 0 ? n.OutColor : n.InColor, T0 = hubStart, T1 = hubStart + MixTime * k, Fill = 1f });
                        outStart = hubStart + MixTime * k;
                        break;
                    case PieceType.Reservoir:
                    {
                        if (!any) continue;
                        float cap = Math.Max(1, p.Capacity);
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Hub, Cell = n.Cell, Color = n.InColor, T0 = hubStart, T1 = hubStart + ReservoirFill * k, Fill = Math.Min(1.25f, n.InAmount / cap) });
                        float rel = hubStart + ReservoirFill * k;
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Release, Cell = n.Cell, Color = n.OutColor, T0 = rel, T1 = rel + ReservoirValve * k });
                        outStart = rel + ReservoirValve * k;
                        break;
                    }
                    case PieceType.Destination:
                    {
                        if (!any) continue;
                        float t1 = hubStart + DestinationFill * k;
                        float fill = p.Amount > 0 ? (float)n.Received / p.Amount : 0f;
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Hub, Cell = n.Cell, Color = n.InColor, T0 = hubStart, T1 = t1, Fill = fill });
                        if (n.Satisfied) tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Satisfied, Cell = n.Cell, Color = p.Color, T0 = t1, T1 = t1 + 0.3f });
                        outStart = t1;
                        break;
                    }
                    case PieceType.Splitter:
                        if (!any) continue;
                        outStart = hubStart + SplitterDelay * k;
                        break;
                    default:
                        if (!any) continue;
                        outStart = hubStart;
                        break;
                }

                if (n.Error != FailReason.None)
                {
                    tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Error, Cell = n.Cell, Error = n.Error, Color = n.InColor, T0 = outStart, T1 = outStart + 0.5f });
                    end = Math.Max(end, outStart + 0.5f);
                }
                if (n.Blocked)
                {
                    end = Math.Max(end, outStart);
                }

                for (int d = 0; d < 4; d++)
                {
                    var pf = n.Ports[d];
                    if (pf.Kind != PortFlowKind.Out && pf.Kind != PortFlowKind.Spill) continue;
                    if (pf.Amount <= 0) continue;
                    float t1 = outStart + ArmTime * k;
                    tl.Events.Add(new FlowEvent { Kind = FlowEventKind.ArmFill, Cell = n.Cell, Dir = (Dir)d, Inward = false, Color = pf.Color, T0 = outStart, T1 = t1 });
                    portArrive[PortKey(n.Cell, (Dir)d)] = t1;
                    end = Math.Max(end, t1);
                    if (pf.Kind == PortFlowKind.Spill)
                    {
                        tl.Events.Add(new FlowEvent { Kind = FlowEventKind.Spill, Cell = n.Cell, Dir = (Dir)d, Color = pf.Color, T0 = t1, T1 = t1 + SpillTime * k });
                        end = Math.Max(end, t1 + SpillTime * k);
                    }
                }
                end = Math.Max(end, outStart);
            }

            foreach (var e in tl.Events) end = Math.Max(end, e.T1);
            tl.Events.Sort((a, b) => a.T0.CompareTo(b.T0));
            tl.Duration = end + 0.35f;
            return tl;
        }

        static long PortKey(Cell c, Dir d) => ((long)(c.X + 1000) * 4096 + (c.Y + 1000)) * 4 + (int)d;
    }
}
