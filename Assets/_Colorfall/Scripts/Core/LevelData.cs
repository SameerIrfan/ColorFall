using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Colorfall.Core
{
    public enum CellKind : byte
    {
        /// <summary>Buildable porcelain tile.</summary>
        Empty = 0,
        /// <summary>Visible obstacle (stone/decor). Not buildable.</summary>
        Rock = 1,
        /// <summary>No tile at all. Not buildable.</summary>
        Void = 2,
    }

    public struct Placement
    {
        public Cell Cell;
        public PieceType Type;
        public int Rotation;
        public Placement(Cell c, PieceType t, int r) { Cell = c; Type = t; Rotation = r; }
        public override string ToString() => PieceCatalog.Code(Type) + "" + Rotation + "@" + Cell;
    }

    /// <summary>Immutable-ish definition of one puzzle, parsed from a .cflevel file.</summary>
    public sealed class LevelData
    {
        public string Id = "";
        public string Name = "";
        public int World = 1;
        public int Number = 1;
        public int Width, Height;
        public CellKind[] Cells;
        public readonly Dictionary<Cell, PieceInstance> Fixed = new Dictionary<Cell, PieceInstance>();
        /// <summary>Inventory per placeable type; -1 = unlimited.</summary>
        public readonly Dictionary<PieceType, int> Inventory = new Dictionary<PieceType, int>();
        /// <summary>0 = auto (computed from the best recorded solution).</summary>
        public int ParOverride;
        public int MaxWastePct = 50;
        public int ReservoirCapacity = 120;
        public string Tutorial = "";
        public string Intro = "";
        public readonly List<List<Placement>> Solutions = new List<List<Placement>>();

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public int Index(Cell c) => c.Y * Width + c.X;
        public CellKind KindAt(Cell c) => InBounds(c) ? Cells[Index(c)] : CellKind.Void;

        public bool IsBuildable(Cell c) => InBounds(c) && Cells[Index(c)] == CellKind.Empty && !Fixed.ContainsKey(c);

        public int InventoryOf(PieceType t) => Inventory.TryGetValue(t, out var n) ? n : 0;

        /// <summary>Minimal moves to build a solution from an empty board (1 per placement + rotation taps from rotation 0).</summary>
        public static int MovesFor(List<Placement> solution)
        {
            int m = 0;
            foreach (var p in solution) m += 1 + PieceCatalog.TapsBetween(p.Type, 0, p.Rotation);
            return m;
        }

        public int BestSolutionMoves()
        {
            int best = int.MaxValue;
            foreach (var s in Solutions) best = Math.Min(best, MovesFor(s));
            return best == int.MaxValue ? 0 : best;
        }

        /// <summary>Recommended move limit (GDD 5: 2-star / 3-star threshold).</summary>
        public int Par
        {
            get
            {
                if (ParOverride > 0) return ParOverride;
                int best = BestSolutionMoves();
                int slack = Math.Max(2, (best + 3) / 4);
                return best + slack;
            }
        }

        public IEnumerable<PieceType> PlaceableTypesInLevel()
        {
            foreach (var t in PieceCatalog.PlaceableOrder)
                if (InventoryOf(t) != 0) yield return t;
        }

        public bool UsesType(PieceType t)
        {
            if (InventoryOf(t) != 0) return true;
            foreach (var kv in Fixed) if (kv.Value.Type == t) return true;
            return false;
        }
    }

    public sealed class LevelParseException : Exception
    {
        public LevelParseException(string msg) : base(msg) { }
    }

    /// <summary>
    /// Parses the human-readable .cflevel format. See Docs/SIMULATION_RULES.md for the format reference.
    /// </summary>
    public static class LevelParser
    {
        public static LevelData Parse(string text, string sourceName = "level")
        {
            var lv = new LevelData();
            var legend = new Dictionary<string, PieceInstance>(StringComparer.OrdinalIgnoreCase);
            List<string> gridLines = null;
            var solutionBlocks = new List<List<string>>();
            List<string> current = null;
            string sizeDecl = null;

            var lines = text.Replace("\r", "").Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                string raw = lines[li];
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#!") || line.StartsWith("//")) { continue; }
                if (line.StartsWith("%")) continue; // comment

                if (line.Equals("grid:", StringComparison.OrdinalIgnoreCase)) { gridLines = new List<string>(); current = gridLines; continue; }
                if (line.Equals("solution:", StringComparison.OrdinalIgnoreCase)) { current = new List<string>(); solutionBlocks.Add(current); continue; }

                int colon = line.IndexOf(':');
                if (current != null && colon < 0)
                {
                    if (!LooksLikeGridRow(line)) throw Err(sourceName, li, "Grid rows must be 2-character tokens separated by spaces");
                    current.Add(line);
                    continue;
                }
                if (colon <= 0) throw Err(sourceName, li, "Expected 'key: value'");
                current = null;
                string key = line.Substring(0, colon).Trim();
                string val = line.Substring(colon + 1).Trim();
                switch (key.ToLowerInvariant())
                {
                    case "id": lv.Id = val; break;
                    case "name": lv.Name = val; break;
                    case "world": lv.World = Int(val, sourceName, li); break;
                    case "number": lv.Number = Int(val, sourceName, li); break;
                    case "size": sizeDecl = val; break;
                    case "par": lv.ParOverride = val.Equals("auto", StringComparison.OrdinalIgnoreCase) ? 0 : Int(val, sourceName, li); break;
                    case "waste": lv.MaxWastePct = Int(val, sourceName, li); break;
                    case "reservoir": lv.ReservoirCapacity = Int(val, sourceName, li); break;
                    case "tutorial": lv.Tutorial = val; break;
                    case "intro": lv.Intro = val; break;
                    case "inventory": ParseInventory(lv, val, sourceName, li); break;
                    default:
                        if (key.Length >= 2 && (key[0] == 'S' || key[0] == 's' || key[0] == 'D' || key[0] == 'd'))
                            legend[key] = ParseLegend(key, val, sourceName, li);
                        else throw Err(sourceName, li, "Unknown key '" + key + "'");
                        break;
                }
            }

            if (gridLines == null || gridLines.Count == 0) throw new LevelParseException(sourceName + ": missing grid");
            var rows = new List<string[]>();
            foreach (var g in gridLines) rows.Add(Tokens(g));
            lv.Height = rows.Count;
            lv.Width = rows[0].Length;
            foreach (var r in rows)
                if (r.Length != lv.Width) throw new LevelParseException(sourceName + ": grid rows have different widths");
            if (sizeDecl != null)
            {
                var parts = sizeDecl.ToLowerInvariant().Split('x');
                if (parts.Length != 2 || Int(parts[0], sourceName, 0) != lv.Width || Int(parts[1], sourceName, 0) != lv.Height)
                    throw new LevelParseException(sourceName + ": size " + sizeDecl + " does not match grid " + lv.Width + "x" + lv.Height);
            }
            lv.Cells = new CellKind[lv.Width * lv.Height];

            for (int row = 0; row < lv.Height; row++)
            {
                int y = lv.Height - 1 - row; // first text row is the northernmost
                for (int x = 0; x < lv.Width; x++)
                {
                    string tok = rows[row][x];
                    var c = new Cell(x, y);
                    int idx = lv.Index(c);
                    if (tok == "..") { lv.Cells[idx] = CellKind.Empty; continue; }
                    if (tok == "##") { lv.Cells[idx] = CellKind.Rock; continue; }
                    if (tok == "__") { lv.Cells[idx] = CellKind.Void; continue; }
                    if (legend.TryGetValue(tok, out var lp))
                    {
                        lv.Cells[idx] = CellKind.Empty;
                        var inst = lp.Clone();
                        lv.Fixed[c] = inst;
                        continue;
                    }
                    // Locked pre-installed pipe: lowercase code + rotation, e.g. "l1"
                    if (tok.Length == 2 && char.IsLower(tok[0]) && PieceCatalog.TryFromCode(tok[0], out var lt) && char.IsDigit(tok[1]))
                    {
                        lv.Cells[idx] = CellKind.Empty;
                        lv.Fixed[c] = new PieceInstance { Type = lt, Rotation = tok[1] - '0', Locked = true, Capacity = lv.ReservoirCapacity };
                        continue;
                    }
                    throw new LevelParseException(sourceName + ": unknown grid token '" + tok + "' at " + c);
                }
            }

            foreach (var kv in lv.Fixed)
                if (kv.Value.Type == PieceType.Reservoir) kv.Value.Capacity = lv.ReservoirCapacity;

            foreach (var block in solutionBlocks)
            {
                if (block.Count != lv.Height) throw new LevelParseException(sourceName + ": solution grid height " + block.Count + " != " + lv.Height);
                var sol = new List<Placement>();
                for (int row = 0; row < lv.Height; row++)
                {
                    var toks = Tokens(block[row]);
                    if (toks.Length != lv.Width) throw new LevelParseException(sourceName + ": solution row width mismatch");
                    int y = lv.Height - 1 - row;
                    for (int x = 0; x < lv.Width; x++)
                    {
                        string tok = toks[x];
                        if (tok.Length == 2 && char.IsUpper(tok[0]) && char.IsDigit(tok[1]) && PieceCatalog.TryFromCode(tok[0], out var pt))
                        {
                            if (legend.ContainsKey(tok)) continue; // S1 / D1 legend references
                            sol.Add(new Placement(new Cell(x, y), pt, tok[1] - '0'));
                        }
                    }
                }
                lv.Solutions.Add(sol);
            }

            if (string.IsNullOrEmpty(lv.Id)) lv.Id = "w" + lv.World + "_" + lv.Number.ToString("00");
            return lv;
        }

        static bool LooksLikeGridRow(string line)
        {
            var t = Tokens(line);
            if (t.Length < 1) return false;
            foreach (var s in t) if (s.Length != 2) return false;
            return true;
        }

        static string[] Tokens(string line) => line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        static void ParseInventory(LevelData lv, string val, string src, int li)
        {
            foreach (var part in Tokens(val))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 || kv[0].Length != 1 || !PieceCatalog.TryFromCode(kv[0][0], out var t))
                    throw Err(src, li, "Bad inventory entry '" + part + "'");
                lv.Inventory[t] = kv[1] == "*" ? -1 : Int(kv[1], src, li);
            }
        }

        static PieceInstance ParseLegend(string key, string val, string src, int li)
        {
            // S1: cyan 120 N        D1: green 120 S [threshold%] [optional]
            var t = Tokens(val);
            if (t.Length < 3) throw Err(src, li, "Legend needs 'color amount dir'");
            if (!LiquidColorUtil.TryParse(t[0], out var color)) throw Err(src, li, "Unknown color " + t[0]);
            int amount = Int(t[1], src, li);
            if (!DirUtil.Parse(t[2], out var dir)) throw Err(src, li, "Bad direction " + t[2]);
            bool isSource = char.ToUpperInvariant(key[0]) == 'S';
            var p = new PieceInstance
            {
                Type = isSource ? PieceType.Source : PieceType.Destination,
                Color = color,
                Amount = amount,
                Locked = true,
                Label = key.ToUpperInvariant(),
            };
            // Source rot0 outputs N; destination rot0 inputs from S.
            p.Rotation = isSource ? (int)dir : (((int)dir - (int)Dir.S) % 4 + 4) % 4;
            for (int i = 3; i < t.Length; i++)
            {
                string s = t[i].ToLowerInvariant();
                if (s == "optional") p.Mandatory = false;
                else if (s.EndsWith("%")) p.ThresholdPct = Int(s.TrimEnd('%'), src, li);
                else throw Err(src, li, "Unknown legend flag " + s);
            }
            return p;
        }

        static int Int(string s, string src, int li)
        {
            if (!int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
                throw Err(src, li, "Expected integer, got '" + s + "'");
            return v;
        }

        static LevelParseException Err(string src, int li, string msg) => new LevelParseException(src + ":" + (li + 1) + ": " + msg);

        /// <summary>Render a board (fixed + player pieces) back into grid text; used by the editor and debugging.</summary>
        public static string BoardToText(Board b)
        {
            var sb = new StringBuilder();
            var lv = b.Level;
            for (int y = lv.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < lv.Width; x++)
                {
                    var c = new Cell(x, y);
                    var p = b.At(c);
                    string tok;
                    if (p == null) tok = lv.KindAt(c) == CellKind.Rock ? "##" : lv.KindAt(c) == CellKind.Void ? "__" : "..";
                    else if (p.Type == PieceType.Source || p.Type == PieceType.Destination) tok = p.Label ?? (p.Type == PieceType.Source ? "S?" : "D?");
                    else
                    {
                        char code = PieceCatalog.Code(p.Type);
                        tok = (p.Locked ? char.ToLowerInvariant(code) : code) + "" + PieceCatalog.Canonical(p.Type, p.Rotation);
                    }
                    sb.Append(tok);
                    if (x < lv.Width - 1) sb.Append(' ');
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
