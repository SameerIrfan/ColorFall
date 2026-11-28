using System.Collections.Generic;

namespace Colorfall.Core
{
    public enum HintKind : byte { None, Place, Rotate, Remove }

    public struct Hint
    {
        public HintKind Kind;
        public Placement Target;
        public Cell Cell;
        public override string ToString() => Kind + " " + Target + " " + Cell;
    }

    /// <summary>Finds the next useful step toward the closest recorded solution (workflow §4 "Hint behaviour").</summary>
    public static class HintFinder
    {
        public static bool Matches(PieceInstance p, Placement s) =>
            p != null && p.Type == s.Type &&
            PieceCatalog.Canonical(p.Type, p.Rotation) == PieceCatalog.Canonical(s.Type, s.Rotation);

        public static List<Placement> ClosestSolution(Board board)
        {
            List<Placement> best = null;
            int bestScore = -1;
            foreach (var sol in board.Level.Solutions)
            {
                int score = 0;
                foreach (var s in sol)
                {
                    var p = board.At(s.Cell);
                    if (p != null && p.PlayerPlaced && p.Type == s.Type) score += Matches(p, s) ? 3 : 1;
                }
                if (score > bestScore) { bestScore = score; best = sol; }
            }
            return best;
        }

        /// <summary>Solution placements sorted along the flow path (sources first).</summary>
        public static List<Placement> FlowOrdered(LevelData level, List<Placement> sol)
        {
            var scratch = new Board(level);
            scratch.Apply(sol);
            var res = FlowSolver.Solve(scratch);
            var list = new List<Placement>(sol);
            list.Sort((a, b) =>
            {
                var na = res.Node(a.Cell); var nb = res.Node(b.Cell);
                int oa = na != null && na.Order >= 0 ? na.Order : 9999;
                int ob = nb != null && nb.Order >= 0 ? nb.Order : 9999;
                if (oa != ob) return oa.CompareTo(ob);
                return level.Index(a.Cell).CompareTo(level.Index(b.Cell));
            });
            return list;
        }

        public static Hint Find(Board board)
        {
            var sol = ClosestSolution(board);
            if (sol == null) return new Hint { Kind = HintKind.None };
            foreach (var s in FlowOrdered(board.Level, sol))
            {
                var p = board.At(s.Cell);
                if (Matches(p, s)) continue;
                if (p != null && p.PlayerPlaced && p.Type == s.Type)
                    return new Hint { Kind = HintKind.Rotate, Target = s, Cell = s.Cell };
                return new Hint { Kind = HintKind.Place, Target = s, Cell = s.Cell };
            }
            // Every solution piece is in place: remove any extra player piece that spoils the result.
            var inSol = new HashSet<Cell>();
            foreach (var s in sol) inSol.Add(s.Cell);
            foreach (var kv in board.AllPieces())
            {
                if (kv.Value.PlayerPlaced && !inSol.Contains(kv.Key))
                    return new Hint { Kind = HintKind.Remove, Cell = kv.Key };
            }
            return new Hint { Kind = HintKind.None };
        }

        /// <summary>Apply a hint to the board without counting moves. Returns false if nothing changed.</summary>
        public static bool Apply(Board board, Hint h)
        {
            switch (h.Kind)
            {
                case HintKind.Rotate:
                {
                    var r = board.SetRotation(h.Cell, h.Target.Rotation);
                    var p = board.At(h.Cell);
                    if (p != null) p.FromHint = true;
                    return r == BoardOpResult.Ok;
                }
                case HintKind.Remove:
                    return board.Remove(h.Cell, countMove: false) == BoardOpResult.Ok;
                case HintKind.Place:
                {
                    var existing = board.At(h.Cell);
                    if (existing != null)
                    {
                        if (!existing.PlayerPlaced) return false;
                        board.Remove(h.Cell, countMove: false);
                    }
                    if (board.Remaining(h.Target.Type) == 0)
                    {
                        // Free one piece of this type that is not where the solution needs it.
                        var sol = ClosestSolution(board);
                        Cell? free = null;
                        foreach (var kv in board.AllPieces())
                        {
                            if (!kv.Value.PlayerPlaced || kv.Value.Type != h.Target.Type) continue;
                            bool needed = false;
                            if (sol != null)
                                foreach (var s in sol) if (s.Cell == kv.Key && Matches(kv.Value, s)) { needed = true; break; }
                            if (!needed) { free = kv.Key; break; }
                        }
                        if (free == null) return false;
                        board.Remove(free.Value, countMove: false);
                    }
                    var res = board.Place(h.Target.Type, h.Cell, h.Target.Rotation, countMove: false);
                    if (res != BoardOpResult.Ok) return false;
                    board.At(h.Cell).FromHint = true;
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Automated level checks (workflow P3.8). Uses exactly the gameplay solver.</summary>
    public static class LevelValidator
    {
        public static List<string> Validate(LevelData lv)
        {
            var issues = new List<string>();
            int sources = 0, dests = 0;
            foreach (var kv in lv.Fixed)
            {
                if (kv.Value.Type == PieceType.Source) sources++;
                if (kv.Value.Type == PieceType.Destination) dests++;
                if (lv.KindAt(kv.Key) != CellKind.Empty) issues.Add("Fixed piece on non-tile cell " + kv.Key);
            }
            if (sources == 0) issues.Add("No source");
            if (dests == 0) issues.Add("No destination");
            if (lv.Solutions.Count == 0) issues.Add("No recorded solution");

            // Empty board must not already be solved
            var empty = new Board(lv);
            var r0 = FlowSolver.Solve(empty);
            if (r0.Win) issues.Add("Level is solved without placing anything");

            int best = int.MaxValue;
            for (int i = 0; i < lv.Solutions.Count; i++)
            {
                var sol = lv.Solutions[i];
                var b = new Board(lv);
                try { b.Apply(sol); }
                catch (System.Exception e) { issues.Add("Solution " + (i + 1) + " cannot be built: " + e.Message); continue; }
                int moves = LevelData.MovesFor(sol);
                b.SetMoves(moves);
                var r = FlowSolver.Solve(b);
                if (!r.Win)
                {
                    var why = new List<string>();
                    foreach (var f in r.Fails) why.Add(f.ToString());
                    issues.Add("Solution " + (i + 1) + " does not win: " + string.Join(", ", why.ToArray()) + " waste=" + r.Waste);
                }
                else if (r.Stars < 3) issues.Add("Solution " + (i + 1) + " wins with only " + r.Stars + " stars (waste=" + r.Waste + ", moves=" + moves + ", par=" + lv.Par + ")");
                var r2 = FlowSolver.Solve(b);
                if (r.Hash() != r2.Hash()) issues.Add("Solution " + (i + 1) + " is not deterministic");
                if (moves < best) best = moves;

                // Restart must return to the initial state (no level can be permanently blocked)
                b.Restart();
                if (b.PlayerPlacements().Count != 0 || b.Moves != 0) issues.Add("Restart does not clear the board");
                foreach (var t in PieceCatalog.PlaceableOrder)
                    if (b.Remaining(t) != lv.InventoryOf(t)) issues.Add("Restart does not restore inventory of " + t);
            }
            if (best != int.MaxValue && lv.Par < best) issues.Add("Par " + lv.Par + " is below the best solution's " + best + " moves");

            // Hints must lead from an empty board to a win
            if (lv.Solutions.Count > 0 && issues.Count == 0)
            {
                var hb = new Board(lv);
                for (int step = 0; step < 64; step++)
                {
                    var h = HintFinder.Find(hb);
                    if (h.Kind == HintKind.None) break;
                    if (!HintFinder.Apply(hb, h)) { issues.Add("Hint could not be applied: " + h); break; }
                }
                if (!FlowSolver.Solve(hb).Win) issues.Add("Following hints from an empty board does not solve the level");
            }
            return issues;
        }
    }
}
