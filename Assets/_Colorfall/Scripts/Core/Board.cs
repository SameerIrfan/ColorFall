using System;
using System.Collections.Generic;

namespace Colorfall.Core
{
    public enum BoardOpResult
    {
        Ok,
        OutOfBounds,
        NotBuildable,
        Occupied,
        NoInventory,
        Empty,
        Locked,
        NotPlaceable,
    }

    /// <summary>
    /// Mutable puzzle state: fixed level pieces + player-placed pieces + remaining inventory + move counter.
    /// All player actions go through here so moves are counted consistently (rules §3 "Moves").
    /// </summary>
    public sealed class Board
    {
        public readonly LevelData Level;
        readonly PieceInstance[] grid;
        readonly Dictionary<PieceType, int> remaining = new Dictionary<PieceType, int>();
        public int Moves { get; private set; }

        /// <summary>Raised after any change (place, rotate, move, remove, restart).</summary>
        public event Action Changed;

        public Board(LevelData level)
        {
            Level = level;
            grid = new PieceInstance[level.Width * level.Height];
            Restart();
        }

        public PieceInstance At(Cell c) => Level.InBounds(c) ? grid[Level.Index(c)] : null;

        public int Remaining(PieceType t) => remaining.TryGetValue(t, out var n) ? n : 0;
        public bool IsUnlimited(PieceType t) => Remaining(t) < 0;

        public IEnumerable<KeyValuePair<Cell, PieceInstance>> AllPieces()
        {
            for (int y = 0; y < Level.Height; y++)
                for (int x = 0; x < Level.Width; x++)
                {
                    var p = grid[y * Level.Width + x];
                    if (p != null) yield return new KeyValuePair<Cell, PieceInstance>(new Cell(x, y), p);
                }
        }

        public void Restart()
        {
            Array.Clear(grid, 0, grid.Length);
            foreach (var kv in Level.Fixed) grid[Level.Index(kv.Key)] = kv.Value.Clone();
            remaining.Clear();
            foreach (var kv in Level.Inventory) remaining[kv.Key] = kv.Value;
            Moves = 0;
            Changed?.Invoke();
        }

        public BoardOpResult CanPlace(PieceType type, Cell c)
        {
            if (!PieceCatalog.IsPlaceable(type)) return BoardOpResult.NotPlaceable;
            if (!Level.InBounds(c)) return BoardOpResult.OutOfBounds;
            if (Level.KindAt(c) != CellKind.Empty) return BoardOpResult.NotBuildable;
            if (grid[Level.Index(c)] != null) return BoardOpResult.Occupied;
            int r = Remaining(type);
            if (r == 0) return BoardOpResult.NoInventory;
            return BoardOpResult.Ok;
        }

        public BoardOpResult Place(PieceType type, Cell c, int rotation = 0, bool countMove = true)
        {
            var res = CanPlace(type, c);
            if (res != BoardOpResult.Ok) return res;
            Take(type);
            grid[Level.Index(c)] = new PieceInstance
            {
                Type = type,
                Rotation = ((rotation % 4) + 4) % 4,
                PlayerPlaced = true,
                Capacity = Level.ReservoirCapacity,
            };
            if (countMove) Moves++;
            Changed?.Invoke();
            return BoardOpResult.Ok;
        }

        public BoardOpResult Rotate(Cell c, bool countMove = true)
        {
            var p = At(c);
            if (p == null) return BoardOpResult.Empty;
            if (p.Locked || !p.PlayerPlaced) return BoardOpResult.Locked;
            p.Rotation = (p.Rotation + 1) % 4;
            if (countMove) Moves++;
            Changed?.Invoke();
            return BoardOpResult.Ok;
        }

        public BoardOpResult SetRotation(Cell c, int rotation)
        {
            var p = At(c);
            if (p == null) return BoardOpResult.Empty;
            if (p.Locked || !p.PlayerPlaced) return BoardOpResult.Locked;
            p.Rotation = ((rotation % 4) + 4) % 4;
            Changed?.Invoke();
            return BoardOpResult.Ok;
        }

        public BoardOpResult Move(Cell from, Cell to, bool countMove = true)
        {
            var p = At(from);
            if (p == null) return BoardOpResult.Empty;
            if (p.Locked || !p.PlayerPlaced) return BoardOpResult.Locked;
            if (from == to) return BoardOpResult.Ok;
            if (!Level.InBounds(to)) return BoardOpResult.OutOfBounds;
            if (Level.KindAt(to) != CellKind.Empty) return BoardOpResult.NotBuildable;
            if (At(to) != null) return BoardOpResult.Occupied;
            grid[Level.Index(from)] = null;
            grid[Level.Index(to)] = p;
            if (countMove) Moves++;
            Changed?.Invoke();
            return BoardOpResult.Ok;
        }

        /// <summary>Return a player piece to the inventory.</summary>
        public BoardOpResult Remove(Cell c, bool countMove = true)
        {
            var p = At(c);
            if (p == null) return BoardOpResult.Empty;
            if (p.Locked || !p.PlayerPlaced) return BoardOpResult.Locked;
            grid[Level.Index(c)] = null;
            Give(p.Type);
            if (countMove) Moves++;
            Changed?.Invoke();
            return BoardOpResult.Ok;
        }

        /// <summary>Apply a full placement list without counting moves (tests, solution playback).</summary>
        public void Apply(IEnumerable<Placement> placements)
        {
            foreach (var p in placements)
            {
                var r = Place(p.Type, p.Cell, p.Rotation, countMove: false);
                if (r != BoardOpResult.Ok) throw new InvalidOperationException("Cannot apply " + p + ": " + r);
            }
        }

        /// <summary>Snapshot of player placements (for saving an in-progress board or recording a solution).</summary>
        public List<Placement> PlayerPlacements()
        {
            var list = new List<Placement>();
            foreach (var kv in AllPieces())
                if (kv.Value.PlayerPlaced) list.Add(new Placement(kv.Key, kv.Value.Type, kv.Value.Rotation));
            return list;
        }

        public void SetMoves(int moves) { Moves = Math.Max(0, moves); }

        void Take(PieceType t)
        {
            int r = Remaining(t);
            if (r > 0) remaining[t] = r - 1;
        }

        void Give(PieceType t)
        {
            int r = Remaining(t);
            if (r >= 0) remaining[t] = r + 1;
        }
    }
}
