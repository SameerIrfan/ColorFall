using System;

namespace Colorfall.Core
{
    /// <summary>Grid direction. North is +Y on the board (away from the camera).</summary>
    public enum Dir : byte { N = 0, E = 1, S = 2, W = 3 }

    [Flags]
    public enum DirMask : byte { None = 0, N = 1, E = 2, S = 4, W = 8, All = 15 }

    public static class DirUtil
    {
        public static readonly Dir[] All = { Dir.N, Dir.E, Dir.S, Dir.W };

        public static Dir Opposite(this Dir d) => (Dir)(((int)d + 2) & 3);

        /// <summary>Rotate clockwise by <paramref name="steps"/> quarter turns (N→E→S→W).</summary>
        public static Dir Rotate(this Dir d, int steps) => (Dir)((((int)d + steps) % 4 + 4) % 4);

        public static DirMask ToMask(this Dir d) => (DirMask)(1 << (int)d);

        public static int Dx(this Dir d) => d == Dir.E ? 1 : d == Dir.W ? -1 : 0;
        public static int Dy(this Dir d) => d == Dir.N ? 1 : d == Dir.S ? -1 : 0;

        /// <summary>Rotate a mask clockwise (cyclic 4-bit shift).</summary>
        public static DirMask RotateMask(DirMask m, int steps)
        {
            steps = ((steps % 4) + 4) % 4;
            int v = (int)m & 15;
            v = ((v << steps) | (v >> (4 - steps))) & 15;
            return (DirMask)v;
        }

        public static bool Parse(string s, out Dir d)
        {
            switch (s.Trim().ToUpperInvariant())
            {
                case "N": d = Dir.N; return true;
                case "E": d = Dir.E; return true;
                case "S": d = Dir.S; return true;
                case "W": d = Dir.W; return true;
            }
            d = Dir.N;
            return false;
        }
    }

    /// <summary>Integer grid coordinate. (0,0) is the south-west cell.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public Cell Step(Dir d) => new Cell(X + d.Dx(), Y + d.Dy());
        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => "(" + X + "," + Y + ")";
    }
}
