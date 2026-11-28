using System;
using System.Collections.Generic;

namespace Colorfall.Core
{
    public enum FailReason : byte
    {
        None = 0,
        /// <summary>Two different colors met outside a Mixing Chamber.</summary>
        Contaminated,
        /// <summary>A destination received the wrong color.</summary>
        WrongColor,
        /// <summary>A Mixing Chamber only received one input.</summary>
        MixerMissingInput,
        /// <summary>A Mixing Chamber received colors with no recipe.</summary>
        MixerIncompatible,
        /// <summary>A mandatory destination didn't get enough liquid.</summary>
        Underfilled,
        /// <summary>More liquid was spilled than the level allows.</summary>
        ExcessiveWaste,
        /// <summary>The network loops back on itself.</summary>
        Loop,
    }

    public enum PortFlowKind : byte
    {
        /// <summary>No port on this side.</summary>
        None = 0,
        /// <summary>Port exists but nothing flows (unused, stagnant or blocked).</summary>
        Idle,
        In,
        Out,
        /// <summary>Open end: liquid spills out here.</summary>
        Spill,
    }

    public struct PortFlow
    {
        public PortFlowKind Kind;
        public LiquidColor Color;
        public int Amount;
        /// <summary>True when the port faces an incompatible port (Out-Out / In-In).</summary>
        public bool Incompatible;
        /// <summary>True when the port is connected to a neighbour (compatible link).</summary>
        public bool Connected;
    }

    public struct FailInfo
    {
        public FailReason Reason;
        public Cell Cell;
        public bool HasCell;
        public FailInfo(FailReason r, Cell c) { Reason = r; Cell = c; HasCell = true; }
        public FailInfo(FailReason r) { Reason = r; Cell = default; HasCell = false; }
        public override string ToString() => HasCell ? Reason + "@" + Cell : Reason.ToString();
    }

    public sealed class NodeResult
    {
        public Cell Cell;
        public PieceInstance Piece;
        /// <summary>BFS distance from the nearest source; -1 = never reached by liquid.</summary>
        public int Dist = -1;
        /// <summary>Processing order (topological); -1 = not processed.</summary>
        public int Order = -1;
        public readonly PortFlow[] Ports = new PortFlow[4];
        public LiquidColor InColor;
        public int InAmount;
        public LiquidColor OutColor;
        public int OutAmount;
        public int Wasted;
        public bool Blocked;     // dead end: liquid has nowhere to go
        public FailReason Error; // error raised at this node
        // Destinations
        public int Received;
        public bool Satisfied;

        public bool Reached => Dist >= 0;
    }

    public sealed class SimResult
    {
        public readonly Dictionary<Cell, NodeResult> Nodes = new Dictionary<Cell, NodeResult>();
        /// <summary>Nodes in processing order (sources first). Unreached nodes excluded.</summary>
        public readonly List<NodeResult> Ordered = new List<NodeResult>();
        public readonly List<FailInfo> Fails = new List<FailInfo>();
        public int TotalEmitted;
        public int Waste;
        public bool Win;
        public int Moves;
        public int Par;
        public int Stars;
        public int DestinationCount;
        public int SatisfiedCount;

        public NodeResult Node(Cell c) => Nodes.TryGetValue(c, out var n) ? n : null;

        public bool HasFail(FailReason r)
        {
            foreach (var f in Fails) if (f.Reason == r) return true;
            return false;
        }

        public FailReason PrimaryFail => Fails.Count > 0 ? Fails[0].Reason : FailReason.None;

        /// <summary>Stable hash of the outcome (determinism tests).</summary>
        public long Hash()
        {
            unchecked
            {
                long h = 1469598103934665603L;
                void Mix(long v) { h ^= v; h *= 1099511628211L; }
                Mix(Win ? 1 : 0); Mix(Waste); Mix(TotalEmitted); Mix(Stars);
                foreach (var n in Ordered)
                {
                    Mix(n.Cell.X); Mix(n.Cell.Y); Mix(n.Order); Mix(n.OutAmount); Mix((int)n.OutColor); Mix(n.Wasted); Mix(n.Received);
                    for (int d = 0; d < 4; d++) { Mix((int)n.Ports[d].Kind); Mix(n.Ports[d].Amount); Mix((int)n.Ports[d].Color); }
                }
                foreach (var f in Fails) { Mix((int)f.Reason); Mix(f.Cell.X); Mix(f.Cell.Y); }
                return h;
            }
        }
    }

    /// <summary>
    /// Deterministic, graph-based flow solver (Docs/SIMULATION_RULES.md). Pure logic, no visuals.
    /// The same board always yields the same result.
    /// </summary>
    public static class FlowSolver
    {
        sealed class Link
        {
            public NodeResult A, B;
            public Dir DirFromA;
            public bool AtoB, BtoA;   // allowed directions
            public int Orient;        // +1 A->B, -1 B->A, 0 none
            public LiquidColor Color;
            public int Amount;
            public bool Done;
        }

        public static SimResult Solve(Board board)
        {
            var lv = board.Level;
            var res = new SimResult { Moves = board.Moves, Par = lv.Par };

            // 1. Nodes
            foreach (var kv in board.AllPieces())
            {
                if (kv.Value.Type == PieceType.Blocker) continue;
                res.Nodes[kv.Key] = new NodeResult { Cell = kv.Key, Piece = kv.Value };
            }

            // 2. Links (one per facing port pair) and open ends
            var links = new Dictionary<long, Link>();
            var linkAt = new Dictionary<NodeResult, Link[]>();
            foreach (var n in res.Nodes.Values) linkAt[n] = new Link[4];

            foreach (var n in SortedNodes(res, lv))
            {
                foreach (var d in DirUtil.All)
                {
                    var pu = n.Piece.Port(d);
                    if (pu == PortKind.None) { n.Ports[(int)d].Kind = PortFlowKind.None; continue; }
                    n.Ports[(int)d].Kind = PortFlowKind.Idle;
                    var vc = n.Cell.Step(d);
                    res.Nodes.TryGetValue(vc, out var v);
                    var pv = v != null ? v.Piece.Port(d.Opposite()) : PortKind.None;
                    if (v == null || pv == PortKind.None) continue; // open end, resolved later
                    bool uv = (pu == PortKind.Out || pu == PortKind.Passive) && (pv == PortKind.In || pv == PortKind.Passive);
                    bool vu = (pv == PortKind.Out || pv == PortKind.Passive) && (pu == PortKind.In || pu == PortKind.Passive);
                    if (!uv && !vu) { n.Ports[(int)d].Incompatible = true; continue; }
                    n.Ports[(int)d].Connected = true;
                    if (linkAt[n][(int)d] != null) continue;
                    var link = new Link { A = n, B = v, DirFromA = d, AtoB = uv, BtoA = vu };
                    linkAt[n][(int)d] = link;
                    linkAt[v][(int)d.Opposite()] = link;
                    links[Key(n.Cell, d, lv)] = link;
                }
            }

            // 3. Multi-source BFS (deterministic order)
            var queue = new Queue<NodeResult>();
            foreach (var n in SortedNodes(res, lv))
            {
                if (n.Piece.Type == PieceType.Source) { n.Dist = 0; queue.Enqueue(n); }
            }
            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                foreach (var d in DirUtil.All)
                {
                    var l = linkAt[u][(int)d];
                    if (l == null) continue;
                    var v = l.A == u ? l.B : l.A;
                    bool allowed = l.A == u ? l.AtoB : l.BtoA;
                    if (!allowed || v.Dist >= 0) continue;
                    v.Dist = u.Dist + 1;
                    queue.Enqueue(v);
                }
            }

            // 4. Orient links between reached nodes.
            //    Forced links follow their ports. A two-way (passive) link carries liquid from the end that is
            //    fed by a source toward the end that can still drain to an outlet, so streams of different
            //    lengths merge correctly. Ambiguous links fall back to BFS distance (equal = stagnant).
            var outlet = new HashSet<NodeResult>();
            foreach (var n in res.Nodes.Values)
            {
                if (n.Piece.Type == PieceType.Destination) { outlet.Add(n); continue; }
                foreach (var d in DirUtil.All)
                {
                    var pk = n.Piece.Port(d);
                    if ((pk == PortKind.Out || pk == PortKind.Passive) && linkAt[n][(int)d] == null) { outlet.Add(n); break; }
                }
            }
            var sourceNodes = new List<NodeResult>();
            foreach (var n in SortedNodes(res, lv)) if (n.Piece.Type == PieceType.Source) sourceNodes.Add(n);
            foreach (var l in links.Values)
            {
                if (!l.A.Reached || !l.B.Reached) continue;
                if (l.AtoB && l.BtoA)
                {
                    int byBridge = FlowDirection(l, linkAt, outlet, sourceNodes);
                    if (byBridge != 0) l.Orient = byBridge;
                    else if (l.A.Dist < l.B.Dist) l.Orient = 1;
                    else if (l.A.Dist > l.B.Dist) l.Orient = -1;
                    else l.Orient = 0; // stagnant
                }
                else if (l.AtoB) l.Orient = 1;
                else if (l.BtoA) l.Orient = -1;
            }

            // 5. Kahn topological processing, ties broken by (dist, index)
            var indeg = new Dictionary<NodeResult, int>();
            var reached = new List<NodeResult>();
            foreach (var n in SortedNodes(res, lv))
            {
                if (!n.Reached) continue;
                reached.Add(n);
                int c = 0;
                for (int d = 0; d < 4; d++)
                {
                    var l = linkAt[n][d];
                    if (l != null && IsInto(l, n)) c++;
                }
                indeg[n] = c;
            }

            var ready = new List<NodeResult>();
            foreach (var n in reached) if (indeg[n] == 0) ready.Add(n);
            int order = 0;
            while (ready.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < ready.Count; i++)
                    if (Less(ready[i], ready[bi], lv)) bi = i;
                var n = ready[bi];
                ready.RemoveAt(bi);
                n.Order = order++;
                res.Ordered.Add(n);
                ProcessNode(n, linkAt[n], lv, res);
                for (int d = 0; d < 4; d++)
                {
                    var l = linkAt[n][d];
                    if (l == null || !IsOutOf(l, n)) continue;
                    var v = l.A == n ? l.B : l.A;
                    indeg[v]--;
                    if (indeg[v] == 0) ready.Add(v);
                }
            }

            // Loop detection: reached nodes never processed
            NodeResult loopNode = null;
            foreach (var n in reached)
            {
                if (n.Order >= 0) continue;
                if (loopNode == null) loopNode = n;
                n.Error = FailReason.Loop;
            }
            if (loopNode != null) res.Fails.Add(new FailInfo(FailReason.Loop, loopNode.Cell));

            // 6. Evaluate destinations
            foreach (var n in SortedNodes(res, lv))
            {
                if (n.Piece.Type != PieceType.Destination) continue;
                var p = n.Piece;
                if (p.Mandatory) res.DestinationCount++;
                bool enough = n.Error == FailReason.None && (long)n.Received * 100 >= (long)p.Amount * p.ThresholdPct && n.InColor == p.Color;
                n.Satisfied = enough;
                if (enough && p.Mandatory) res.SatisfiedCount++;
                if (!enough && p.Mandatory && n.Error == FailReason.None)
                {
                    n.Error = FailReason.Underfilled;
                    res.Fails.Add(new FailInfo(FailReason.Underfilled, n.Cell));
                }
            }

            res.Waste = 0;
            foreach (var n in res.Nodes.Values) res.Waste += n.Wasted;
            if (res.TotalEmitted > 0 && (long)res.Waste * 100 > (long)res.TotalEmitted * lv.MaxWastePct)
                res.Fails.Add(new FailInfo(FailReason.ExcessiveWaste));

            SortFails(res);
            res.Win = res.Fails.Count == 0 && res.DestinationCount > 0;
            res.Stars = StarsFor(res.Win, res.Moves, res.Par, res.Waste);
            return res;
        }

        public static int StarsFor(bool win, int moves, int par, int waste)
        {
            if (!win) return 0;
            int s = 1;
            if (moves <= par) { s++; if (waste == 0) s++; }
            return s;
        }

        static void SortFails(SimResult res)
        {
            // Most informative first: errors at specific pieces, then underfill, then waste.
            int Rank(FailReason r)
            {
                switch (r)
                {
                    case FailReason.Loop: return 0;
                    case FailReason.Contaminated: return 1;
                    case FailReason.MixerIncompatible: return 2;
                    case FailReason.WrongColor: return 3;
                    case FailReason.MixerMissingInput: return 4;
                    case FailReason.Underfilled: return 5;
                    case FailReason.ExcessiveWaste: return 6;
                }
                return 9;
            }
            res.Fails.Sort((a, b) =>
            {
                int c = Rank(a.Reason).CompareTo(Rank(b.Reason));
                if (c != 0) return c;
                c = a.Cell.Y.CompareTo(b.Cell.Y);
                return c != 0 ? c : a.Cell.X.CompareTo(b.Cell.X);
            });
        }

        static void ProcessNode(NodeResult n, Link[] around, LevelData lv, SimResult res)
        {
            var p = n.Piece;

            // Gather inflows per port
            var inColor = new LiquidColor[4];
            var inAmt = new int[4];
            LiquidColor merged = LiquidColor.None;
            bool contaminated = false;
            int total = 0;
            for (int d = 0; d < 4; d++)
            {
                var l = around[d];
                if (l == null || !IsInto(l, n)) continue;
                n.Ports[d].Kind = PortFlowKind.In;
                n.Ports[d].Color = l.Color;
                n.Ports[d].Amount = l.Amount;
                if (l.Amount <= 0 || l.Color == LiquidColor.None) continue;
                inColor[d] = l.Color;
                inAmt[d] = l.Amount;
                total += l.Amount;
                if (merged == LiquidColor.None) merged = l.Color;
                else if (merged != l.Color) contaminated = true;
            }

            n.InAmount = total;
            n.InColor = merged;

            switch (p.Type)
            {
                case PieceType.Source:
                    res.TotalEmitted += p.Amount;
                    Emit(n, around, p.Color, p.Amount);
                    return;

                case PieceType.Destination:
                    if (total == 0) return;
                    if (contaminated) { Fail(n, res, FailReason.Contaminated); n.Wasted += total; return; }
                    if (merged != p.Color) { Fail(n, res, FailReason.WrongColor); n.Wasted += total; return; }
                    n.Received = total;
                    if (total > p.Amount) n.Wasted += total - p.Amount;
                    return;

                case PieceType.Mixer:
                {
                    int a = -1, b = -1;
                    for (int d = 0; d < 4; d++)
                    {
                        if (p.Port((Dir)d) != PortKind.In) continue;
                        if (a < 0) a = d; else b = d;
                    }
                    if (total == 0) return;
                    if (inAmt[a] == 0 || inAmt[b] == 0)
                    {
                        Fail(n, res, FailReason.MixerMissingInput);
                        n.Wasted += total;
                        return;
                    }
                    if (!RecipeBook.TryMix(inColor[a], inColor[b], out var outColor))
                    {
                        Fail(n, res, FailReason.MixerIncompatible);
                        n.Wasted += total;
                        return;
                    }
                    int m = Math.Min(inAmt[a], inAmt[b]);
                    n.Wasted += Math.Abs(inAmt[a] - inAmt[b]);
                    Emit(n, around, outColor, m * 2);
                    return;
                }

                case PieceType.Reservoir:
                {
                    if (total == 0) return;
                    if (contaminated) { Fail(n, res, FailReason.Contaminated); n.Wasted += total; return; }
                    int cap = p.Capacity > 0 ? p.Capacity : lv.ReservoirCapacity;
                    int pass = Math.Min(total, cap);
                    n.Wasted += total - pass;
                    Emit(n, around, merged, pass);
                    return;
                }

                default: // Passive pipes and splitter
                    if (total == 0) return;
                    if (contaminated) { Fail(n, res, FailReason.Contaminated); n.Wasted += total; return; }
                    Emit(n, around, merged, total);
                    return;
            }
        }

        /// <summary>Distribute <paramref name="amount"/> over every outlet (outgoing links + open ends), remainder N→E→S→W.</summary>
        static void Emit(NodeResult n, Link[] around, LiquidColor color, int amount)
        {
            n.OutColor = color;
            n.OutAmount = amount;
            var outlets = new List<int>(4);
            for (int d = 0; d < 4; d++)
            {
                var port = n.Piece.Port((Dir)d);
                if (port != PortKind.Out && port != PortKind.Passive) continue;
                var l = around[d];
                if (l != null)
                {
                    if (IsOutOf(l, n)) outlets.Add(d);
                    // stagnant or inbound or blocked-by-Out: no outflow here
                    continue;
                }
                // No link: open end (no neighbour port, or incompatible facing port) -> spill
                outlets.Add(d);
            }

            if (outlets.Count == 0)
            {
                if (amount > 0) { n.Blocked = true; n.Wasted += amount; }
                return;
            }

            int k = outlets.Count;
            int baseAmt = amount / k, rem = amount % k;
            for (int i = 0; i < k; i++)
            {
                int d = outlets[i];
                int share = baseAmt + (i < rem ? 1 : 0);
                var l = around[d];
                n.Ports[d].Color = color;
                n.Ports[d].Amount = share;
                if (l != null)
                {
                    n.Ports[d].Kind = PortFlowKind.Out;
                    l.Color = color;
                    l.Amount = share;
                    l.Done = true;
                }
                else
                {
                    n.Ports[d].Kind = share > 0 ? PortFlowKind.Spill : PortFlowKind.Idle;
                    n.Wasted += share;
                }
            }
        }

        static void Fail(NodeResult n, SimResult res, FailReason r)
        {
            n.Error = r;
            res.Fails.Add(new FailInfo(r, n.Cell));
        }

        /// <summary>
        /// Direction of a two-way (passive) link: liquid crosses it only if one end is fed by a source and the
        /// other end can still drain to an outlet, both without using this link. Returns +1 (A→B), -1 (B→A),
        /// or 0 when both or neither direction is possible (the caller then falls back to BFS distance).
        /// </summary>
        static int FlowDirection(Link l, Dictionary<NodeResult, Link[]> linkAt, HashSet<NodeResult> outlet, List<NodeResult> sources)
        {
            // Nodes fed by sources without this link
            var fed = new HashSet<NodeResult>();
            var queue = new Queue<NodeResult>();
            foreach (var s in sources) { fed.Add(s); queue.Enqueue(s); }
            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                foreach (var e in linkAt[u])
                {
                    if (e == null || e == l) continue;
                    bool forward = e.A == u ? e.AtoB : e.BtoA;
                    if (!forward) continue;
                    var v = e.A == u ? e.B : e.A;
                    if (fed.Add(v)) queue.Enqueue(v);
                }
            }
            bool fwd = fed.Contains(l.A) && Drains(l.B, l, linkAt, outlet);
            bool bwd = fed.Contains(l.B) && Drains(l.A, l, linkAt, outlet);
            if (fwd && !bwd) return 1;
            if (bwd && !fwd) return -1;
            return 0;
        }

        /// <summary>Can liquid entering <paramref name="start"/> reach an outlet without crossing <paramref name="skip"/>?</summary>
        static bool Drains(NodeResult start, Link skip, Dictionary<NodeResult, Link[]> linkAt, HashSet<NodeResult> outlet)
        {
            var seen = new HashSet<NodeResult> { start };
            var stack = new Stack<NodeResult>();
            stack.Push(start);
            while (stack.Count > 0)
            {
                var u = stack.Pop();
                if (outlet.Contains(u)) return true;
                foreach (var e in linkAt[u])
                {
                    if (e == null || e == skip) continue;
                    bool forward = e.A == u ? e.AtoB : e.BtoA;
                    if (!forward) continue;
                    var v = e.A == u ? e.B : e.A;
                    if (seen.Add(v)) stack.Push(v);
                }
            }
            return false;
        }

        static bool IsInto(Link l, NodeResult n) => (l.Orient == 1 && l.B == n) || (l.Orient == -1 && l.A == n);
        static bool IsOutOf(Link l, NodeResult n) => (l.Orient == 1 && l.A == n) || (l.Orient == -1 && l.B == n);

        static bool Less(NodeResult a, NodeResult b, LevelData lv)
        {
            if (a.Dist != b.Dist) return a.Dist < b.Dist;
            return lv.Index(a.Cell) < lv.Index(b.Cell);
        }

        static long Key(Cell c, Dir d, LevelData lv) => (long)lv.Index(c) * 4 + (int)d;

        static List<NodeResult> SortedNodes(SimResult res, LevelData lv)
        {
            var list = new List<NodeResult>(res.Nodes.Values);
            list.Sort((a, b) => lv.Index(a.Cell).CompareTo(lv.Index(b.Cell)));
            return list;
        }
    }
}
