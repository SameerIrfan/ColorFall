using System;

namespace Colorfall.Core
{
    public enum PieceType : byte
    {
        Source = 0,
        Destination = 1,
        Straight = 2,
        Corner = 3,
        Tee = 4,
        Cross = 5,
        Splitter = 6,
        Mixer = 7,
        Reservoir = 8,
        Blocker = 9,
    }

    public enum PortKind : byte { None = 0, Passive = 1, In = 2, Out = 3 }

    /// <summary>Static rules for each piece type: ports at rotation 0, symmetry, codes.</summary>
    public static class PieceCatalog
    {
        // Ports indexed by local direction N,E,S,W at rotation 0.
        static readonly PortKind[][] Ports0 =
        {
            /* Source      */ new[] { PortKind.Out, PortKind.None, PortKind.None, PortKind.None },
            /* Destination */ new[] { PortKind.None, PortKind.None, PortKind.In, PortKind.None },
            /* Straight    */ new[] { PortKind.Passive, PortKind.None, PortKind.Passive, PortKind.None },
            /* Corner      */ new[] { PortKind.Passive, PortKind.Passive, PortKind.None, PortKind.None },
            /* Tee         */ new[] { PortKind.Passive, PortKind.Passive, PortKind.None, PortKind.Passive },
            /* Cross       */ new[] { PortKind.Passive, PortKind.Passive, PortKind.Passive, PortKind.Passive },
            /* Splitter    */ new[] { PortKind.None, PortKind.Out, PortKind.In, PortKind.Out },
            /* Mixer       */ new[] { PortKind.Out, PortKind.In, PortKind.None, PortKind.In },
            /* Reservoir   */ new[] { PortKind.Out, PortKind.In, PortKind.In, PortKind.In },
            /* Blocker     */ new[] { PortKind.None, PortKind.None, PortKind.None, PortKind.None },
        };

        /// <summary>Port facing world direction <paramref name="worldDir"/> for a piece rotated clockwise <paramref name="rotation"/> times.</summary>
        public static PortKind GetPort(PieceType type, int rotation, Dir worldDir)
        {
            int local = (((int)worldDir - rotation) % 4 + 4) % 4;
            return Ports0[(int)type][local];
        }

        public static bool IsPlaceable(PieceType t) =>
            t == PieceType.Straight || t == PieceType.Corner || t == PieceType.Tee || t == PieceType.Cross ||
            t == PieceType.Splitter || t == PieceType.Mixer || t == PieceType.Reservoir;

        public static bool IsPassive(PieceType t) =>
            t == PieceType.Straight || t == PieceType.Corner || t == PieceType.Tee || t == PieceType.Cross;

        /// <summary>Number of visually/logically distinct rotations.</summary>
        public static int DistinctRotations(PieceType t)
        {
            switch (t)
            {
                case PieceType.Straight: return 2;
                case PieceType.Cross: return 1;
                case PieceType.Blocker: return 1;
                default: return 4;
            }
        }

        /// <summary>Canonical rotation (0..DistinctRotations-1) that yields identical ports.</summary>
        public static int Canonical(PieceType t, int rotation)
        {
            int r = ((rotation % 4) + 4) % 4;
            return r % DistinctRotations(t);
        }

        /// <summary>Taps needed to go from rotation <paramref name="from"/> to an equivalent of <paramref name="to"/> (clockwise only).</summary>
        public static int TapsBetween(PieceType t, int from, int to)
        {
            int n = DistinctRotations(t);
            int a = Canonical(t, from), b = Canonical(t, to);
            return ((b - a) % n + n) % n;
        }

        public static char Code(PieceType t)
        {
            switch (t)
            {
                case PieceType.Straight: return 'I';
                case PieceType.Corner: return 'L';
                case PieceType.Tee: return 'T';
                case PieceType.Cross: return 'X';
                case PieceType.Splitter: return 'Y';
                case PieceType.Mixer: return 'M';
                case PieceType.Reservoir: return 'R';
                case PieceType.Source: return 'S';
                case PieceType.Destination: return 'D';
                case PieceType.Blocker: return '#';
            }
            throw new ArgumentOutOfRangeException(nameof(t));
        }

        public static bool TryFromCode(char c, out PieceType t)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'I': t = PieceType.Straight; return true;
                case 'L': t = PieceType.Corner; return true;
                case 'T': t = PieceType.Tee; return true;
                case 'X': t = PieceType.Cross; return true;
                case 'Y': t = PieceType.Splitter; return true;
                case 'M': t = PieceType.Mixer; return true;
                case 'R': t = PieceType.Reservoir; return true;
            }
            t = PieceType.Blocker;
            return false;
        }

        public static string DisplayName(PieceType t)
        {
            switch (t)
            {
                case PieceType.Straight: return "Straight Pipe";
                case PieceType.Corner: return "Corner Pipe";
                case PieceType.Tee: return "T-Junction";
                case PieceType.Cross: return "Cross Junction";
                case PieceType.Splitter: return "Splitter";
                case PieceType.Mixer: return "Mixing Chamber";
                case PieceType.Reservoir: return "Reservoir";
                case PieceType.Source: return "Source";
                case PieceType.Destination: return "Destination";
                default: return "Stone";
            }
        }

        public static readonly PieceType[] PlaceableOrder =
        {
            PieceType.Straight, PieceType.Corner, PieceType.Tee, PieceType.Cross,
            PieceType.Splitter, PieceType.Mixer, PieceType.Reservoir,
        };
    }

    /// <summary>A piece on the board (fixed by the level or placed by the player).</summary>
    public sealed class PieceInstance
    {
        public PieceType Type;
        public int Rotation;
        /// <summary>True for level-defined pieces the player can't move or rotate.</summary>
        public bool Locked;
        /// <summary>True if placed by the player from the inventory.</summary>
        public bool PlayerPlaced;
        /// <summary>True if this piece was placed by a hint.</summary>
        public bool FromHint;

        // Source / Destination data
        public LiquidColor Color;
        public int Amount;          // source emits / destination requires
        public int ThresholdPct = 100;
        public bool Mandatory = true;
        public int Capacity;        // reservoir
        public string Label;        // legend key, e.g. "S1"

        public PortKind Port(Dir worldDir) => PieceCatalog.GetPort(Type, Rotation, worldDir);

        public PieceInstance Clone() => (PieceInstance)MemberwiseClone();
    }
}
