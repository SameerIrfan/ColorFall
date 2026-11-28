using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Colorfall.Core;

namespace Colorfall.Tools
{
    /// <summary>
    /// Procedural level generator (dotnet run -- generate). It builds the flow network first (destinations ← mixers /
    /// splitters / merges ← sources), lays it out on a grid by routing pipe paths between the pieces, then turns the
    /// layout into a .cflevel with the layout as its recorded solution. Every level is kept only if the game's own
    /// solver and LevelValidator accept it (3-star solution, hints solve it, empty board doesn't win, …).
    /// </summary>
    public static class LevelGen
    {
        enum GK { Src, Dst, Mix, Split, Tee, Cross, Res }

        sealed class GNode
        {
            public GK Kind;
            public LiquidColor Color;
            public int Amount;
            public readonly List<GEdge> Ins = new List<GEdge>();
            public readonly List<GEdge> Outs = new List<GEdge>();
            public bool Placed;
            public Cell Cell;
            public int Rot;
            public Dir Port; // Src: outlet direction · Dst: inlet direction
            public int Stage; // mixing depth (two-stage = 2)
        }

        sealed class GEdge
        {
            public GNode From, To;
            public LiquidColor Color;
            public int Amount;
            public Dir ToPort;   // side of the consumer the liquid enters through
            public bool Routed;
            public List<Cell> Path = new List<Cell>();
        }

        public sealed class Spec
        {
            public int World;
            public double T;              // 0 = start of the world's generated range, 1 = end
            public int MinW, MaxW, MinH, MaxH;
            public int MinDest, MaxDest;
            public int MinBudget, MaxBudget;
            public double PMix, PShare, PMerge, PCross, PRes;
            public bool Secondary;        // Orange / Violet allowed
            public double RockFrac, VoidFrac;
            public int MaxLocked;
            public int MinPieces, MaxPieces;
            public double MaxDensity = 0.8;
        }

        static readonly LiquidColor[] Primaries = { LiquidColor.Cyan, LiquidColor.Magenta, LiquidColor.Yellow };
        static readonly LiquidColor[] MixedA = { LiquidColor.Green, LiquidColor.Red, LiquidColor.Blue };
        static readonly LiquidColor[] MixedB = { LiquidColor.Orange, LiquidColor.Violet };

        static bool Recipe(LiquidColor c, bool secondary, out LiquidColor a, out LiquidColor b)
        {
            for (int i = 0; i < RecipeBook.EnabledCount; i++)
            {
                var r = RecipeBook.All[i];
                if (r.Result != c) continue;
                if (!secondary && (c == LiquidColor.Orange || c == LiquidColor.Violet)) break;
                a = r.A; b = r.B;
                return true;
            }
            a = b = LiquidColor.None;
            return false;
        }

        // ================================================================== graph

        sealed class Graph
        {
            public readonly List<GNode> Nodes = new List<GNode>();
            public readonly List<GEdge> Edges = new List<GEdge>();
            public int Sources => Nodes.Count(n => n.Kind == GK.Src);
            public int Dests => Nodes.Count(n => n.Kind == GK.Dst);
        }

        sealed class Demand { public GNode Consumer; public LiquidColor Color; public int Amount; public int Stage; }

        static GEdge Connect(Graph g, GNode from, GNode to, LiquidColor c, int amount)
        {
            var e = new GEdge { From = from, To = to, Color = c, Amount = amount };
            from.Outs.Add(e);
            to.Ins.Add(e);
            g.Edges.Add(e);
            return e;
        }

        static Graph BuildGraph(Spec s, Random r)
        {
            var g = new Graph();
            int dests = r.Next(s.MinDest, s.MaxDest + 1);
            int budget = (int)Math.Round(s.MinBudget + (s.MaxBudget - s.MinBudget) * (0.35 + 0.65 * r.NextDouble()));
            var pending = new List<Demand>();
            // Destinations: often pairs of the same colour/amount so they can share one supply.
            LiquidColor last = LiquidColor.None;
            int lastAmt = 0;
            for (int i = 0; i < dests; i++)
            {
                LiquidColor c;
                int amt;
                if (i > 0 && r.NextDouble() < 0.35) { c = last; amt = lastAmt; }
                else
                {
                    double p = r.NextDouble();
                    if (s.Secondary && p < 0.45) c = MixedB[r.Next(MixedB.Length)];
                    else if (p < (s.Secondary ? 0.75 : 0.55)) c = MixedA[r.Next(MixedA.Length)];
                    else c = Primaries[r.Next(Primaries.Length)];
                    amt = new[] { 60, 120, 120, 120, 180, 240, 240 }[r.Next(7)];
                }
                last = c; lastAmt = amt;
                var d = new GNode { Kind = GK.Dst, Color = c, Amount = amt };
                g.Nodes.Add(d);
                pending.Add(new Demand { Consumer = d, Color = c, Amount = amt });
            }

            int guard = 0;
            while (pending.Count > 0 && guard++ < 200)
            {
                var dm = pending[r.Next(pending.Count)];
                pending.Remove(dm);
                // 1) share one supply between several equal demands (Splitter / Tee / Cross)
                if (budget > 0 && r.NextDouble() < s.PShare)
                {
                    var mates = pending.Where(o => o.Color == dm.Color && o.Amount == dm.Amount && o.Consumer != dm.Consumer).ToList();
                    if (mates.Count >= 2 && r.NextDouble() < s.PCross && dm.Amount * 3 <= 480)
                    {
                        var m1 = mates[0]; var m2 = mates[1];
                        pending.Remove(m1); pending.Remove(m2);
                        var x = new GNode { Kind = GK.Cross, Color = dm.Color, Amount = dm.Amount * 3 };
                        g.Nodes.Add(x);
                        Connect(g, x, dm.Consumer, dm.Color, dm.Amount);
                        Connect(g, x, m1.Consumer, dm.Color, dm.Amount);
                        Connect(g, x, m2.Consumer, dm.Color, dm.Amount);
                        pending.Add(new Demand { Consumer = x, Color = dm.Color, Amount = dm.Amount * 3, Stage = Math.Max(dm.Stage, Math.Max(m1.Stage, m2.Stage)) });
                        budget--;
                        continue;
                    }
                    if (mates.Count >= 1 && dm.Amount * 2 <= 480)
                    {
                        var m = mates[r.Next(mates.Count)];
                        pending.Remove(m);
                        var sp = new GNode { Kind = r.NextDouble() < 0.65 ? GK.Split : GK.Tee, Color = dm.Color, Amount = dm.Amount * 2 };
                        g.Nodes.Add(sp);
                        Connect(g, sp, dm.Consumer, dm.Color, dm.Amount);
                        Connect(g, sp, m.Consumer, dm.Color, dm.Amount);
                        pending.Add(new Demand { Consumer = sp, Color = dm.Color, Amount = dm.Amount * 2, Stage = Math.Max(dm.Stage, m.Stage) });
                        budget--;
                        continue;
                    }
                    // otherwise: split this demand's supply with a brand-new destination (same colour & amount)
                    if (g.Dests < 9 && dm.Consumer.Kind == GK.Dst && dm.Amount * 2 <= 480 && r.NextDouble() < 0.5)
                    {
                        var d2 = new GNode { Kind = GK.Dst, Color = dm.Color, Amount = dm.Amount };
                        g.Nodes.Add(d2);
                        var sp = new GNode { Kind = r.NextDouble() < 0.65 ? GK.Split : GK.Tee, Color = dm.Color, Amount = dm.Amount * 2 };
                        g.Nodes.Add(sp);
                        Connect(g, sp, dm.Consumer, dm.Color, dm.Amount);
                        Connect(g, sp, d2, dm.Color, dm.Amount);
                        pending.Add(new Demand { Consumer = sp, Color = dm.Color, Amount = dm.Amount * 2, Stage = dm.Stage });
                        budget--;
                        continue;
                    }
                }
                // 2) mix it from two other colours
                if (budget > 0 && dm.Amount % 2 == 0 && dm.Amount / 2 >= 60 && r.NextDouble() < s.PMix
                    && Recipe(dm.Color, s.Secondary, out var ca, out var cb))
                {
                    var mx = new GNode { Kind = GK.Mix, Color = dm.Color, Amount = dm.Amount, Stage = dm.Stage + 1 };
                    g.Nodes.Add(mx);
                    Connect(g, mx, dm.Consumer, dm.Color, dm.Amount);
                    pending.Add(new Demand { Consumer = mx, Color = ca, Amount = dm.Amount / 2, Stage = dm.Stage + 1 });
                    pending.Add(new Demand { Consumer = mx, Color = cb, Amount = dm.Amount / 2, Stage = dm.Stage + 1 });
                    budget--;
                    continue;
                }
                // 3) merge two (or three) equal springs
                if (budget > 0 && r.NextDouble() < s.PMerge)
                {
                    bool res = r.NextDouble() < s.PRes;
                    int n = res && dm.Amount % 3 == 0 && dm.Amount / 3 >= 60 && r.NextDouble() < 0.4 ? 3 : 2;
                    if (dm.Amount % n == 0 && dm.Amount / n >= 60)
                    {
                        var mg = new GNode { Kind = res ? GK.Res : GK.Tee, Color = dm.Color, Amount = dm.Amount };
                        g.Nodes.Add(mg);
                        Connect(g, mg, dm.Consumer, dm.Color, dm.Amount);
                        for (int k = 0; k < n; k++) pending.Add(new Demand { Consumer = mg, Color = dm.Color, Amount = dm.Amount / n, Stage = dm.Stage });
                        budget--;
                        continue;
                    }
                }
                // 4) a spring
                if (dm.Amount > 480 || dm.Amount < 30) return null;
                var src = new GNode { Kind = GK.Src, Color = dm.Color, Amount = dm.Amount, Stage = dm.Stage };
                g.Nodes.Add(src);
                Connect(g, src, dm.Consumer, dm.Color, dm.Amount);
            }
            if (pending.Count > 0 || g.Sources > 9 || g.Dests > 9) return null;
            return g;
        }

        // ================================================================== layout

        sealed class Layout
        {
            public int W, H;
            public GNode[] Node;       // node occupying a cell
            public GEdge[] PathOf;     // edge whose path occupies a cell
            public GEdge[] Reserved;   // cell kept free for this (not yet routed) edge's end
            public Layout(int w, int h) { W = w; H = h; Node = new GNode[w * h]; PathOf = new GEdge[w * h]; Reserved = new GEdge[w * h]; }
            public bool In(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < W && c.Y < H;
            public int I(Cell c) => c.Y * W + c.X;
            public bool Free(Cell c) => In(c) && Node[I(c)] == null && PathOf[I(c)] == null && Reserved[I(c)] == null;
            public bool FreeFor(Cell c, GEdge e) => In(c) && Node[I(c)] == null && PathOf[I(c)] == null && (Reserved[I(c)] == null || Reserved[I(c)] == e);
        }

        static PieceType TypeOf(GK k)
        {
            switch (k)
            {
                case GK.Mix: return PieceType.Mixer;
                case GK.Split: return PieceType.Splitter;
                case GK.Tee: return PieceType.Tee;
                case GK.Cross: return PieceType.Cross;
                case GK.Res: return PieceType.Reservoir;
                case GK.Src: return PieceType.Source;
                default: return PieceType.Destination;
            }
        }

        /// <summary>Ports of a node at a rotation, split into the directions that can be outputs and inputs.</summary>
        static void Ports(GNode n, int rot, List<Dir> outs, List<Dir> ins, List<Dir> passive)
        {
            outs.Clear(); ins.Clear(); passive.Clear();
            var t = TypeOf(n.Kind);
            foreach (var d in DirUtil.All)
            {
                var k = PieceCatalog.GetPort(t, rot, d);
                if (k == PortKind.Out) outs.Add(d);
                else if (k == PortKind.In) ins.Add(d);
                else if (k == PortKind.Passive) passive.Add(d);
            }
        }

        static IEnumerable<int[]> Perms(int n)
        {
            if (n == 1) { yield return new[] { 0 }; yield break; }
            if (n == 2) { yield return new[] { 0, 1 }; yield return new[] { 1, 0 }; yield break; }
            yield return new[] { 0, 1, 2 }; yield return new[] { 0, 2, 1 }; yield return new[] { 1, 0, 2 };
            yield return new[] { 1, 2, 0 }; yield return new[] { 2, 0, 1 }; yield return new[] { 2, 1, 0 };
        }

        /// <summary>One way of attaching a node's edges to its ports at one rotation.</summary>
        sealed class PortPlan { public int Rot; public Dir[] OutDirs; public Dir[] InDirs; }

        static IEnumerable<PortPlan> Plans(GNode n, Random r)
        {
            var outs = new List<Dir>(); var ins = new List<Dir>(); var pas = new List<Dir>();
            var rots = new List<int> { 0, 1, 2, 3 }.OrderBy(_ => r.Next()).ToList();
            foreach (int rot in rots)
            {
                Ports(n, rot, outs, ins, pas);
                int no = n.Outs.Count, ni = n.Ins.Count;
                if (n.Kind == GK.Tee || n.Kind == GK.Cross)
                {
                    if (pas.Count != no + ni) continue;
                    // choose which passive ports are outputs
                    foreach (var perm in PermsOf(pas.Count))
                    {
                        var o = perm.Take(no).Select(i => pas[i]).ToArray();
                        var iDirs = perm.Skip(no).Select(i => pas[i]).ToArray();
                        yield return new PortPlan { Rot = rot, OutDirs = o, InDirs = iDirs };
                    }
                    continue;
                }
                if (outs.Count != no) continue;
                if (n.Kind == GK.Res) { if (ins.Count < ni) continue; }
                else if (ins.Count != ni) continue;
                foreach (var po in Perms(no))
                {
                    var o = po.Select(i => outs[i]).ToArray();
                    if (ni == 0) { yield return new PortPlan { Rot = rot, OutDirs = o, InDirs = new Dir[0] }; continue; }
                    foreach (var pi in PermsOf(ins.Count))
                        yield return new PortPlan { Rot = rot, OutDirs = o, InDirs = pi.Take(ni).Select(i => ins[i]).ToArray() };
                }
            }
        }

        static IEnumerable<int[]> PermsOf(int n)
        {
            if (n <= 3) { foreach (var p in Perms(n)) yield return p; yield break; }
            var a = Enumerable.Range(0, n).ToArray();
            foreach (var p in Permute(a, 0)) yield return p;
        }

        static IEnumerable<int[]> Permute(int[] a, int k)
        {
            if (k == a.Length) { yield return (int[])a.Clone(); yield break; }
            for (int i = k; i < a.Length; i++)
            {
                (a[k], a[i]) = (a[i], a[k]);
                foreach (var p in Permute(a, k + 1)) yield return p;
                (a[k], a[i]) = (a[i], a[k]);
            }
        }

        /// <summary>Shortest-ish route (random weights) for edge e from cell <paramref name="start"/> to <paramref name="goal"/>.</summary>
        static List<Cell> Route(Layout L, GEdge e, Cell start, Cell goal, HashSet<Cell> blocked, Random r, int maxLen)
        {
            if (!L.FreeFor(start, e) || blocked.Contains(start)) return null;
            if (start == goal) return new List<Cell> { start };
            var dist = new Dictionary<Cell, double> { [start] = 0 };
            var prev = new Dictionary<Cell, Cell>();
            var steps = new Dictionary<Cell, int> { [start] = 1 };
            var open = new List<Cell> { start };
            double turnPenalty = 0.7 + r.NextDouble() * 0.8;
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (dist[open[i]] < dist[open[bi]]) bi = i;
                var c = open[bi];
                open.RemoveAt(bi);
                if (c == goal) break;
                if (steps[c] >= maxLen) continue;
                foreach (var d in DirUtil.All.OrderBy(_ => r.Next()))
                {
                    var n = c.Step(d);
                    if (!L.FreeFor(n, e) || blocked.Contains(n)) continue;
                    double w = 1 + r.NextDouble() * 0.35;
                    if (prev.TryGetValue(c, out var pc) && (pc.Step(d) != c)) w += turnPenalty; // turning
                    double nd = dist[c] + w;
                    if (dist.TryGetValue(n, out var od) && od <= nd) continue;
                    dist[n] = nd;
                    prev[n] = c;
                    steps[n] = steps[c] + 1;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
            if (!prev.ContainsKey(goal)) return null;
            var path = new List<Cell> { goal };
            var cur = goal;
            while (cur != start) { cur = prev[cur]; path.Add(cur); }
            path.Reverse();
            return path;
        }

        static void Reserve(Layout L, GNode n, PortPlan plan)
        {
            for (int i = 0; i < n.Ins.Count; i++)
            {
                var e = n.Ins[i];
                e.ToPort = plan.InDirs[i];
                L.Reserved[L.I(n.Cell.Step(e.ToPort))] = e;
            }
        }

        /// <summary>Try to put node n somewhere: its out edges are routed to their (already placed) consumers.</summary>
        static bool PlaceNode(Layout L, GNode n, Random r, int maxLen)
        {
            // candidate cells: free, or the reserved end-cell of one of its own out edges (direct connection)
            var cands = new List<Cell>();
            for (int y = 0; y < L.H; y++)
                for (int x = 0; x < L.W; x++)
                {
                    var c = new Cell(x, y);
                    if (L.Node[L.I(c)] != null || L.PathOf[L.I(c)] != null) continue;
                    var res = L.Reserved[L.I(c)];
                    if (res != null && !n.Outs.Contains(res)) continue;
                    cands.Add(c);
                }
            // prefer cells near (and usually below) the consumers
            var targets = n.Outs.Select(e => e.To.Cell.Step(e.ToPort)).ToList();
            double Score(Cell c)
            {
                double s = 0;
                foreach (var t in targets)
                {
                    int md = Math.Abs(t.X - c.X) + Math.Abs(t.Y - c.Y);
                    s += Math.Abs(md - (1.5 + r.NextDouble() * 2.5));
                    if (c.Y > t.Y) s += n.Kind == GK.Src ? 1.6 : 0.6;
                }
                return s + r.NextDouble() * 2.5;
            }
            foreach (var c in cands.OrderBy(Score).Take(30))
            {
                n.Cell = c;
                foreach (var plan in Plans(n, r).Take(24))
                {
                    // in-port end cells must exist and be free
                    bool ok = true;
                    var inCells = new HashSet<Cell>();
                    foreach (var d in plan.InDirs)
                    {
                        var ic = c.Step(d);
                        if (!L.Free(ic) || inCells.Contains(ic) || targets.Contains(ic)) { ok = false; break; }
                        inCells.Add(ic);
                    }
                    if (!ok) continue;
                    var blocked = new HashSet<Cell>(inCells) { c };
                    var routes = new List<List<Cell>>();
                    for (int i = 0; i < n.Outs.Count && ok; i++)
                    {
                        var e = n.Outs[i];
                        var goal = e.To.Cell.Step(e.ToPort);
                        var start = c.Step(plan.OutDirs[i]);
                        if (goal == c)
                        {
                            // direct: the node sits on the consumer's end cell and must face it
                            if (start == e.To.Cell) { routes.Add(new List<Cell>()); continue; }
                            ok = false; break;
                        }
                        if (start == e.To.Cell) { ok = false; break; }
                        var path = Route(L, e, start, goal, blocked, r, maxLen);
                        if (path == null) { ok = false; break; }
                        foreach (var pc in path) blocked.Add(pc);
                        routes.Add(path);
                    }
                    if (!ok) continue;
                    // commit
                    n.Rot = plan.Rot;
                    if (n.Kind == GK.Src) n.Port = plan.OutDirs[0];
                    L.Node[L.I(c)] = n;
                    L.Reserved[L.I(c)] = null;
                    for (int i = 0; i < n.Outs.Count; i++)
                    {
                        var e = n.Outs[i];
                        e.Path = routes[i];
                        e.Routed = true;
                        var end = e.To.Cell.Step(e.ToPort);
                        if (L.Reserved[L.I(end)] == e) L.Reserved[L.I(end)] = null;
                        foreach (var pc in e.Path) L.PathOf[L.I(pc)] = e;
                    }
                    Reserve(L, n, plan);
                    n.Placed = true;
                    return true;
                }
            }
            return false;
        }

        static bool LayOut(Graph g, Layout L, Random r, int maxLen)
        {
            // destinations along the top (sometimes the sides), inlets facing into the board
            var dests = g.Nodes.Where(n => n.Kind == GK.Dst).ToList();
            var topCells = Enumerable.Range(0, L.W).OrderBy(_ => r.Next()).ToList();
            int ti = 0;
            foreach (var d in dests)
            {
                bool placed = false;
                for (int attempt = 0; attempt < 20 && !placed; attempt++)
                {
                    Cell c; Dir inlet;
                    if (r.NextDouble() < 0.78 && ti < topCells.Count)
                    {
                        int y = L.H - 1 - (r.NextDouble() < 0.2 ? 1 : 0);
                        c = new Cell(topCells[ti++ % topCells.Count], y);
                        inlet = Dir.S;
                    }
                    else
                    {
                        bool left = r.NextDouble() < 0.5;
                        c = new Cell(left ? 0 : L.W - 1, r.Next(L.H / 2, L.H));
                        inlet = left ? Dir.E : Dir.W;
                    }
                    var end = c.Step(inlet);
                    if (!L.Free(c) || !L.Free(end)) continue;
                    // keep a destination's neighbours from crowding: no two inlets into the same cell
                    d.Cell = c; d.Port = inlet; d.Rot = RotFor(PieceType.Destination, inlet);
                    L.Node[L.I(c)] = d;
                    d.Ins[0].ToPort = inlet;
                    L.Reserved[L.I(end)] = d.Ins[0];
                    d.Placed = true;
                    placed = true;
                }
                if (!placed) return false;
            }
            // then every other node once all of its consumers are placed (sources last)
            int guard = 0;
            while (g.Nodes.Any(n => !n.Placed) && guard++ < 100)
            {
                var ready = g.Nodes.Where(n => !n.Placed && n.Outs.All(e => e.To.Placed))
                    .OrderBy(n => n.Kind == GK.Src ? 1 : 0).ThenBy(_ => r.Next()).ToList();
                if (ready.Count == 0) return false;
                foreach (var n in ready)
                    if (!PlaceNode(L, n, r, maxLen)) return false;
            }
            return g.Nodes.All(n => n.Placed);
        }

        static int RotFor(PieceType t, Dir portDir)
        {
            for (int rot = 0; rot < 4; rot++)
                if (PieceCatalog.GetPort(t, rot, portDir) != PortKind.None) return rot;
            return 0;
        }

        static Dir Toward(Cell a, Cell b)
        {
            if (b.X > a.X) return Dir.E;
            if (b.X < a.X) return Dir.W;
            return b.Y > a.Y ? Dir.N : Dir.S;
        }

        /// <summary>Straight or corner (and its rotation) joining two sides of a cell.</summary>
        static (PieceType, int) PipeFor(Dir a, Dir b)
        {
            if (a == b.Opposite()) return (PieceType.Straight, a == Dir.N || a == Dir.S ? 0 : 1);
            for (int rot = 0; rot < 4; rot++)
                if (PieceCatalog.GetPort(PieceType.Corner, rot, a) != PortKind.None && PieceCatalog.GetPort(PieceType.Corner, rot, b) != PortKind.None)
                    return (PieceType.Corner, rot);
            throw new InvalidOperationException("no corner for " + a + "/" + b);
        }

        // ================================================================== output

        sealed class Built
        {
            public string Text;
            public LevelData Data;
            public double Score;
            public string Key;
            public int Pieces;
        }

        static string ColorName(LiquidColor c) => c.ToString().ToLowerInvariant();

        static Built Emit(Graph g, Layout L, Spec s, Random r)
        {
            // pieces of the solution
            var sol = new Dictionary<Cell, (PieceType t, int rot)>();
            foreach (var n in g.Nodes)
                if (n.Kind != GK.Src && n.Kind != GK.Dst) sol[n.Cell] = (TypeOf(n.Kind), n.Rot);
            foreach (var e in g.Edges)
            {
                for (int i = 0; i < e.Path.Count; i++)
                {
                    var c = e.Path[i];
                    var prev = i == 0 ? e.From.Cell : e.Path[i - 1];
                    var next = i == e.Path.Count - 1 ? e.To.Cell : e.Path[i + 1];
                    sol[c] = PipeFor(Toward(c, prev), Toward(c, next));
                }
            }
            // crop to the used area (+ a margin of free tiles the player can use)
            var used = g.Nodes.Select(n => n.Cell).Concat(sol.Keys).ToList();
            int x0 = used.Min(c => c.X), x1 = used.Max(c => c.X), y0 = used.Min(c => c.Y), y1 = used.Max(c => c.Y);
            if (r.NextDouble() < 0.6 && x0 > 0) x0--;
            if (r.NextDouble() < 0.6 && x1 < L.W - 1) x1++;
            if (r.NextDouble() < 0.4 && y0 > 0) y0--;
            int W = x1 - x0 + 1, H = y1 - y0 + 1;
            if (W < 4 || H < 4 || W > 7 || H > 8) return null;
            if (used.Distinct().Count() > s.MaxDensity * W * H) return null;

            // labels
            var srcs = g.Nodes.Where(n => n.Kind == GK.Src).OrderByDescending(n => n.Cell.Y).ThenBy(n => n.Cell.X).ToList();
            var dsts = g.Nodes.Where(n => n.Kind == GK.Dst).OrderByDescending(n => n.Cell.Y).ThenBy(n => n.Cell.X).ToList();
            var label = new Dictionary<Cell, string>();
            for (int i = 0; i < srcs.Count; i++) label[srcs[i].Cell] = "S" + (i + 1);
            for (int i = 0; i < dsts.Count; i++) label[dsts[i].Cell] = "D" + (i + 1);

            // a few locked pipes as anchors, then rocks / voids on unused tiles
            var lockable = sol.Where(kv => kv.Value.t == PieceType.Straight || kv.Value.t == PieceType.Corner).Select(kv => kv.Key).OrderBy(_ => r.Next()).ToList();
            int nLock = s.MaxLocked > 0 ? r.Next(0, s.MaxLocked + 1) : 0;
            var locked = new HashSet<Cell>(lockable.Take(Math.Min(nLock, lockable.Count / 3)));
            var kind = new Dictionary<Cell, string>();
            var free = new List<Cell>();
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var c = new Cell(x, y);
                    if (!label.ContainsKey(c) && !sol.ContainsKey(c)) free.Add(c);
                }
            foreach (var c in free.OrderBy(_ => r.Next()).Take((int)Math.Round(free.Count * s.VoidFrac))) kind[c] = "__";
            foreach (var c in free.Where(c => !kind.ContainsKey(c)).OrderBy(_ => r.Next()).Take((int)Math.Round(free.Count * s.RockFrac))) kind[c] = "##";

            string Tok(Cell c, bool solution)
            {
                if (label.TryGetValue(c, out var lb)) return lb;
                if (sol.TryGetValue(c, out var p))
                {
                    string code = PieceCatalog.Code(p.t) + "" + p.rot;
                    if (locked.Contains(c)) return code.ToLowerInvariant();
                    return solution ? code : "..";
                }
                return kind.TryGetValue(c, out var k) ? k : "..";
            }

            // inventory: what the solution needs (minus locked pieces), plus a few spares later on
            var inv = new Dictionary<PieceType, int>();
            foreach (var kv in sol)
            {
                if (locked.Contains(kv.Key)) continue;
                inv[kv.Value.t] = (inv.TryGetValue(kv.Value.t, out var n) ? n : 0) + 1;
            }
            if (r.NextDouble() < 0.25 + 0.4 * s.T) inv[PieceType.Straight] = (inv.TryGetValue(PieceType.Straight, out var a1) ? a1 : 0) + r.Next(1, 3);
            if (r.NextDouble() < 0.2 + 0.4 * s.T) inv[PieceType.Corner] = (inv.TryGetValue(PieceType.Corner, out var a2) ? a2 : 0) + r.Next(1, 3);
            var order = new[] { PieceType.Mixer, PieceType.Splitter, PieceType.Reservoir, PieceType.Cross, PieceType.Tee, PieceType.Corner, PieceType.Straight };
            string invText = string.Join(" ", order.Where(inv.ContainsKey).Select(t => PieceCatalog.Code(t) + "=" + inv[t]));

            int resCap = g.Nodes.Where(n => n.Kind == GK.Res).Select(n => n.Amount).DefaultIfEmpty(0).Max();

            var sb = new StringBuilder();
            sb.AppendLine("world: " + s.World);
            if (resCap > 0) sb.AppendLine("reservoir: " + resCap);
            sb.AppendLine("inventory: " + invText);
            foreach (var n in srcs) sb.AppendLine(label[n.Cell] + ": " + ColorName(n.Color) + " " + n.Amount + " " + n.Port);
            foreach (var n in dsts) sb.AppendLine(label[n.Cell] + ": " + ColorName(n.Color) + " " + n.Amount + " " + n.Port);
            sb.AppendLine("grid:");
            for (int y = y1; y >= y0; y--) sb.AppendLine(string.Join(" ", Enumerable.Range(x0, W).Select(x => Tok(new Cell(x, y), false))));
            sb.AppendLine("solution:");
            for (int y = y1; y >= y0; y--) sb.AppendLine(string.Join(" ", Enumerable.Range(x0, W).Select(x => Tok(new Cell(x, y), true))));
            string body = sb.ToString();

            int pieces = sol.Count - locked.Count;
            int mixers = g.Nodes.Count(n => n.Kind == GK.Mix);
            int twoStage = g.Nodes.Count(n => n.Kind == GK.Mix && n.Stage >= 2);
            int shares = g.Nodes.Count(n => n.Kind == GK.Split || n.Kind == GK.Cross || (n.Kind == GK.Tee && n.Outs.Count > 1));
            int merges = g.Nodes.Count(n => n.Kind == GK.Res || (n.Kind == GK.Tee && n.Ins.Count > 1));
            double score = pieces * 1.0 + mixers * 3 + twoStage * 3 + shares * 2.5 + merges * 2 + g.Dests * 1.5 + g.Sources * 0.8 + W * H * 0.06;
            return new Built { Text = body, Score = score, Key = body.Substring(body.IndexOf("inventory:")), Pieces = pieces };
        }

        /// <summary>One random level for this spec, or null.</summary>
        static Built Try(Spec s, Random r)
        {
            var g = BuildGraph(s, r);
            if (g == null) return null;
            int complex = g.Nodes.Count(n => n.Kind != GK.Src && n.Kind != GK.Dst);
            if (complex < s.MinBudget) return null;
            if (s.Secondary && !g.Nodes.Any(n => n.Kind == GK.Dst && (n.Color == LiquidColor.Orange || n.Color == LiquidColor.Violet) || n.Kind == GK.Mix && (n.Color == LiquidColor.Orange || n.Color == LiquidColor.Violet)) && r.NextDouble() < 0.7) return null;
            int w = r.Next(s.MinW, s.MaxW + 1), h = r.Next(s.MinH, s.MaxH + 1);
            var L = new Layout(w, h);
            if (!LayOut(g, L, r, 9 + (int)(s.T * 4))) return null;
            var b = Emit(g, L, s, r);
            if (b == null || b.Pieces < s.MinPieces || b.Pieces > s.MaxPieces) return null;
            return b;
        }

        // ================================================================== names

        static readonly Dictionary<int, (string[] adj, string[] noun)> Words = new Dictionary<int, (string[], string[])>
        {
            [1] = (new[] { "Morning", "Dewy", "Quiet", "Hidden", "Sunlit", "Mossy", "Velvet", "Silver", "Amber", "Gentle", "Wandering", "Twin", "Little", "Secret", "Golden", "Misty", "Rose", "Blossom", "Spring", "Tender", "Whispering", "Shady", "Bright", "Clover", "Honey", "Fresh", "Winding", "Sleepy", "Lantern", "Rain" },
                   new[] { "Fern", "Arbor", "Trellis", "Pond", "Bloom", "Hedge", "Petal", "Lily", "Orchid", "Terrace", "Fountain", "Bower", "Glade", "Meadow", "Ivy", "Willow", "Tulip", "Sprout", "Path", "Bud", "Greenhouse", "Pergola", "Lawn", "Birdbath", "Seedling", "Rosebed", "Daisy", "Garden Gate", "Moss Wall", "Brook" }),
            [2] = (new[] { "Brass", "Copper", "Ticking", "Polished", "Humming", "Gilded", "Steady", "Clockwork", "Iron", "Burnished", "Whirring", "Oiled", "Riveted", "Patient", "Busy", "Old", "Tinker's", "Clever", "Golden", "Smoky", "Quiet", "Midnight", "Precise", "Spinning", "Warm", "Rattling", "Measured", "Gleaming", "Ironwood", "Silvered" },
                   new[] { "Cog", "Gauge", "Valve", "Spindle", "Lathe", "Bellows", "Piston", "Rivet", "Lever", "Boiler", "Flywheel", "Gasket", "Sprocket", "Crank", "Workbench", "Kettle", "Pressure Line", "Manifold", "Toolbox", "Clock", "Furnace", "Regulator", "Drive Shaft", "Gearbox", "Condenser", "Still", "Pump Room", "Assembly", "Foundry", "Loft" }),
            [3] = (new[] { "Glowing", "Hollow", "Deep", "Echoing", "Shimmering", "Amethyst", "Ember", "Quartz", "Opal", "Sleeping", "Prismatic", "Lantern", "Moonlit", "Dripping", "Hidden", "Ancient", "Twilight", "Silent", "Sunken", "Starlit", "Violet", "Copper", "Dusky", "Gleaming", "Winding", "Frosted", "Molten", "Velvet", "Secret", "Lost" },
                   new[] { "Grotto", "Vein", "Geode", "Spire", "Chamber", "Hollow", "Seam", "Lantern", "Pool", "Crystal", "Shard", "Vault", "Cavern", "Stalactite", "Tunnel", "Fissure", "Spring", "Lode", "Prism", "Cluster", "Gallery", "Well", "Mine", "Den", "Passage", "Hall", "Crevice", "Arch", "Nook", "Throne" }),
            [4] = (new[] { "Floating", "Drifting", "Windy", "Cloudy", "High", "Sky", "Breezy", "Azure", "Lofty", "Sunny", "Feathered", "Rainbow", "Hanging", "Soaring", "Misty", "Gusty", "Dawn", "Dusk", "Weightless", "Golden", "Silver", "Distant", "Hidden", "Little", "Wandering", "Kite", "Starry", "Paper", "Bright", "Calm" },
                   new[] { "Isle", "Cloud", "Bridge", "Mill", "Kite", "Lagoon", "Cliff", "Harbor", "Balloon", "Perch", "Atoll", "Terrace", "Waterfall", "Lighthouse", "Windmill", "Rope Bridge", "Skydock", "Orchard", "Nest", "Outpost", "Garden", "Beacon", "Rookery", "Cove", "Mooring", "Steps", "Archipelago", "Updraft", "Spire", "Haven" }),
        };

        static string NameFor(int world, HashSet<string> used, Random r)
        {
            var (adj, noun) = Words[world];
            for (int i = 0; i < 500; i++)
            {
                string n = adj[r.Next(adj.Length)] + " " + noun[r.Next(noun.Length)];
                if (r.NextDouble() < 0.18) n = "The " + n;
                if (used.Add(n)) return n;
            }
            return "Level " + used.Count;
        }

        static readonly string[] Tips =
        {
            "Tip: count the drops. Splitters always halve, Crosses share three ways.",
            "Tip: open pipe ends spill. Every opening must lead somewhere.",
            "Tip: two streams of the same colour may share one pipe.",
            "Tip: a Mixing Chamber only makes a full batch when both sides get equal amounts.",
            "Tip: fixed pipes are part of the answer. Build around them.",
            "Tip: when stuck, work backwards from each destination.",
        };

        // ================================================================== driver

        public static Spec SpecFor(int world, double t)
        {
            double L(double a, double b) => a + (b - a) * t;
            int Li(double a, double b) => (int)Math.Round(L(a, b));
            switch (world)
            {
                case 1:
                    return new Spec { World = 1, T = t, MinW = 5, MaxW = Li(6, 7), MinH = 5, MaxH = Li(6, 7), MinDest = 1, MaxDest = Li(2, 4), MinBudget = Li(1, 2), MaxBudget = Li(2, 5),
                        PMix = L(0.45, 0.7), PShare = L(0.35, 0.55), PMerge = L(0.2, 0.35), PCross = L(0.1, 0.3), PRes = 0.1, Secondary = false, RockFrac = L(0.05, 0.2), VoidFrac = 0, MaxLocked = t > 0.4 ? 1 : 0, MinPieces = Li(5, 9), MaxPieces = Li(9, 18) };
                case 2:
                    return new Spec { World = 2, T = t, MinW = 5, MaxW = 7, MinH = 5, MaxH = Li(6, 8), MinDest = Li(1, 2), MaxDest = Li(3, 5), MinBudget = Li(2, 3), MaxBudget = Li(4, 7),
                        PMix = L(0.5, 0.7), PShare = L(0.45, 0.6), PMerge = L(0.35, 0.45), PCross = L(0.2, 0.35), PRes = 0.6, Secondary = false, RockFrac = L(0.1, 0.25), VoidFrac = 0, MaxLocked = Li(1, 2), MinPieces = Li(7, 12), MaxPieces = Li(12, 21) };
                case 3:
                    return new Spec { World = 3, T = t, MinW = 5, MaxW = 7, MinH = 5, MaxH = Li(6, 8), MinDest = 1, MaxDest = Li(3, 5), MinBudget = Li(2, 4), MaxBudget = Li(5, 8),
                        PMix = L(0.7, 0.85), PShare = L(0.45, 0.6), PMerge = L(0.25, 0.35), PCross = 0.3, PRes = 0.4, Secondary = true, RockFrac = L(0.1, 0.25), VoidFrac = L(0, 0.1), MaxLocked = Li(1, 2), MinPieces = Li(8, 13), MaxPieces = Li(13, 23) };
                default:
                    return new Spec { World = 4, T = t, MinW = 5, MaxW = 7, MinH = Li(5, 6), MaxH = Li(7, 8), MinDest = Li(1, 2), MaxDest = Li(3, 6), MinBudget = Li(2, 4), MaxBudget = Li(5, 9),
                        PMix = L(0.6, 0.85), PShare = L(0.5, 0.65), PMerge = L(0.3, 0.4), PCross = 0.35, PRes = 0.5, Secondary = true, RockFrac = L(0.05, 0.1), VoidFrac = L(0.55, 0.75), MaxLocked = Li(1, 3), MinPieces = Li(7, 14), MaxPieces = Li(13, 24), MaxDensity = 0.62 };
            }
        }

        /// <summary>Generate <paramref name="count"/> levels for a world, numbered from <paramref name="firstNumber"/>, into a bundle file.</summary>
        public static int Run(int world, int firstNumber, int count, int seed, string outPath, string existingDir)
        {
            var r = new Random(seed);
            var pool = new List<Built>();
            var keys = new HashSet<string>();
            // don't duplicate handcrafted levels
            if (Directory.Exists(existingDir))
                foreach (var f in Directory.GetFiles(existingDir, "*.cflevel", SearchOption.AllDirectories))
                {
                    var txt = File.ReadAllText(f);
                    int i = txt.IndexOf("inventory:");
                    if (i >= 0) keys.Add(txt.Substring(i));
                }
            int want = (int)(count * 1.6);
            int attempts = 0, rejected = 0;
            while (pool.Count < want && attempts < want * 4000)
            {
                attempts++;
                double t = Math.Min(1.0, (pool.Count + 0.5) / want + (r.NextDouble() - 0.5) * 0.1);
                t = Math.Max(0, t);
                var s = SpecFor(world, t);
                Built b;
                try { b = Try(s, r); }
                catch (Exception) { b = null; }
                if (b == null) continue;
                if (!keys.Add(b.Key)) continue;
                // the real solver + validator decide
                var text = "id: probe\nname: probe\nnumber: 1\n" + b.Text;
                LevelData lv;
                try { lv = LevelParser.Parse(text, "probe"); }
                catch (Exception) { rejected++; continue; }
                var issues = LevelValidator.Validate(lv);
                if (issues.Count > 0) { rejected++; continue; }
                b.Data = lv;
                pool.Add(b);
                if (pool.Count % 20 == 0) Console.WriteLine($"  world {world}: {pool.Count}/{want} candidates ({attempts} tries, {rejected} rejected)");
            }
            if (pool.Count < count) { Console.WriteLine("Not enough levels: " + pool.Count); return 1; }

            // pick an even spread of difficulty, then order easy → hard
            var sorted = pool.OrderBy(b => b.Score).ToList();
            var chosen = new List<Built>();
            for (int i = 0; i < count; i++) chosen.Add(sorted[(int)Math.Round(i * (sorted.Count - 1) / (double)Math.Max(1, count - 1))]);
            chosen = chosen.Distinct().OrderBy(b => b.Score).ToList();
            for (int i = 0; chosen.Count < count && i < sorted.Count; i++) if (!chosen.Contains(sorted[i])) chosen.Add(sorted[i]);
            chosen = chosen.OrderBy(b => b.Score).ToList();

            var names = new HashSet<string>();
            var sb = new StringBuilder();
            sb.AppendLine("% Generated by Tools/CoreHarness LevelGen (world " + world + ", seed " + seed + "). Regenerate instead of hand-editing.");
            for (int i = 0; i < chosen.Count; i++)
            {
                int number = firstNumber + i;
                string id = "w" + world + "_" + number.ToString("000");
                sb.AppendLine("=== " + id);
                sb.AppendLine("id: " + id);
                sb.AppendLine("name: " + NameFor(world, names, r));
                sb.AppendLine("number: " + number);
                string intro = IntroFor(world, number, i, r);
                if (intro != null) sb.AppendLine("intro: " + intro);
                sb.Append(chosen[i].Text);
            }
            File.WriteAllText(outPath, sb.ToString().Replace("\r\n", "\n"));
            Console.WriteLine($"world {world}: wrote {chosen.Count} levels ({firstNumber}-{firstNumber + chosen.Count - 1}) to {outPath}; score {chosen.First().Score:0} -> {chosen.Last().Score:0}");
            return 0;
        }

        static string IntroFor(int world, int number, int index, Random r)
        {
            if (world == 4 && number == 1) return "The isles float apart. Pipes can only stand on solid ground.";
            if (world == 4 && number == 2) return "Every colour you know, high above the clouds.";
            if (index > 0 && index % 15 == 0) return Tips[(index / 15) % Tips.Length];
            return null;
        }
    }
}
