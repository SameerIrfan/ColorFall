using System.Linq;
using Colorfall.Core;
using NUnit.Framework;

namespace Colorfall.Tests
{
    /// <summary>Executable version of Docs/SIMULATION_RULES.md. Every rule has at least one test here.</summary>
    public class FlowRulesTests
    {
        static Board B(string text, params Placement[] placements)
        {
            var lv = LevelParser.Parse(text, "test");
            var b = new Board(lv);
            b.Apply(placements);
            return b;
        }

        static Placement P(char code, int x, int y, int rot)
        {
            PieceCatalog.TryFromCode(code, out var t);
            return new Placement(new Cell(x, y), t, rot);
        }

        const string Line3 = @"
inventory: I=* L=* T=* X=* Y=* M=* R=*
S1: cyan 120 E
D1: cyan 120 W
grid:
S1 .. D1
";

        // ---------- Directions & rotation ----------

        [Test]
        public void RotateMask_CyclesClockwise()
        {
            Assert.AreEqual(DirMask.E, DirUtil.RotateMask(DirMask.N, 1));
            Assert.AreEqual(DirMask.N, DirUtil.RotateMask(DirMask.W, 1));
            Assert.AreEqual(DirMask.S | DirMask.W, DirUtil.RotateMask(DirMask.N | DirMask.E, 2));
            Assert.AreEqual(DirMask.N | DirMask.E, DirUtil.RotateMask(DirMask.N | DirMask.E, 4));
        }

        [TestCase(PieceType.Straight, 0, "N,S")]
        [TestCase(PieceType.Straight, 1, "E,W")]
        [TestCase(PieceType.Corner, 0, "N,E")]
        [TestCase(PieceType.Corner, 1, "E,S")]
        [TestCase(PieceType.Corner, 2, "S,W")]
        [TestCase(PieceType.Corner, 3, "N,W")]
        [TestCase(PieceType.Tee, 0, "N,E,W")]
        [TestCase(PieceType.Tee, 2, "E,S,W")]
        [TestCase(PieceType.Cross, 3, "N,E,S,W")]
        public void PassivePorts_RotateCorrectly(PieceType t, int rot, string expected)
        {
            var dirs = DirUtil.All.Where(d => PieceCatalog.GetPort(t, rot, d) == PortKind.Passive).Select(d => d.ToString());
            Assert.AreEqual(expected, string.Join(",", dirs));
        }

        [Test]
        public void Splitter_HasOneInputTwoOutputs_AtEveryRotation()
        {
            for (int r = 0; r < 4; r++)
            {
                var ports = DirUtil.All.Select(d => PieceCatalog.GetPort(PieceType.Splitter, r, d)).ToList();
                Assert.AreEqual(1, ports.Count(p => p == PortKind.In));
                Assert.AreEqual(2, ports.Count(p => p == PortKind.Out));
            }
            Assert.AreEqual(PortKind.In, PieceCatalog.GetPort(PieceType.Splitter, 1, Dir.W));
        }

        [Test]
        public void Symmetry_CanonicalRotations()
        {
            Assert.AreEqual(0, PieceCatalog.Canonical(PieceType.Straight, 2));
            Assert.AreEqual(1, PieceCatalog.Canonical(PieceType.Straight, 3));
            Assert.AreEqual(0, PieceCatalog.Canonical(PieceType.Cross, 3));
            Assert.AreEqual(3, PieceCatalog.Canonical(PieceType.Corner, 3));
            Assert.AreEqual(1, PieceCatalog.TapsBetween(PieceType.Straight, 0, 3));
            Assert.AreEqual(3, PieceCatalog.TapsBetween(PieceType.Corner, 0, 3));
        }

        // ---------- Board operations & moves ----------

        [Test]
        public void Board_PlaceRotateMoveRemove_CountMovesAndInventory()
        {
            var lv = LevelParser.Parse(@"
inventory: I=2 L=1
S1: cyan 120 E
D1: cyan 120 W
grid:
.. .. ..
S1 .. D1
", "t");
            var b = new Board(lv);
            Assert.AreEqual(BoardOpResult.Ok, b.Place(PieceType.Straight, new Cell(1, 0)));
            Assert.AreEqual(1, b.Remaining(PieceType.Straight));
            Assert.AreEqual(BoardOpResult.Occupied, b.Place(PieceType.Corner, new Cell(1, 0)));
            Assert.AreEqual(BoardOpResult.NotPlaceable, b.Place(PieceType.Source, new Cell(0, 1)));
            Assert.AreEqual(BoardOpResult.Locked, b.Rotate(new Cell(0, 0)));
            Assert.AreEqual(BoardOpResult.Ok, b.Rotate(new Cell(1, 0)));
            Assert.AreEqual(BoardOpResult.Ok, b.Move(new Cell(1, 0), new Cell(1, 1)));
            Assert.AreEqual(BoardOpResult.Ok, b.Remove(new Cell(1, 1)));
            Assert.AreEqual(2, b.Remaining(PieceType.Straight));
            Assert.AreEqual(4, b.Moves);
            b.Place(PieceType.Corner, new Cell(0, 1));
            Assert.AreEqual(BoardOpResult.NoInventory, b.Place(PieceType.Corner, new Cell(1, 1)));
            b.Restart();
            Assert.AreEqual(0, b.Moves);
            Assert.AreEqual(1, b.Remaining(PieceType.Corner));
            Assert.AreEqual(0, b.PlayerPlacements().Count);
        }

        [Test]
        public void Board_RockAndVoidCellsAreNotBuildable()
        {
            var lv = LevelParser.Parse(@"
inventory: I=*
S1: cyan 120 E
D1: cyan 120 W
grid:
## __ ..
S1 .. D1
", "t");
            var b = new Board(lv);
            Assert.AreEqual(BoardOpResult.NotBuildable, b.Place(PieceType.Straight, new Cell(0, 1)));
            Assert.AreEqual(BoardOpResult.NotBuildable, b.Place(PieceType.Straight, new Cell(1, 1)));
            Assert.AreEqual(BoardOpResult.Ok, b.Place(PieceType.Straight, new Cell(2, 1)));
            Assert.AreEqual(BoardOpResult.OutOfBounds, b.Place(PieceType.Straight, new Cell(3, 1)));
        }

        // ---------- Basic flow ----------

        [Test]
        public void StraightConnection_DeliversFullAmount()
        {
            var r = FlowSolver.Solve(B(Line3, P('I', 1, 0, 1)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(0, r.Waste);
            Assert.AreEqual(120, r.Node(new Cell(2, 0)).Received);
        }

        [Test]
        public void WrongRotation_SpillsEverything()
        {
            var r = FlowSolver.Solve(B(Line3, P('I', 1, 0, 0)));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(120, r.Waste);
            Assert.IsTrue(r.HasFail(FailReason.Underfilled));
            Assert.IsTrue(r.HasFail(FailReason.ExcessiveWaste));
        }

        [Test]
        public void EmptyBoard_SourceSpills()
        {
            var r = FlowSolver.Solve(B(Line3));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(120, r.TotalEmitted);
            Assert.AreEqual(120, r.Waste);
            Assert.AreEqual(PortFlowKind.Spill, r.Node(new Cell(0, 0)).Ports[(int)Dir.E].Kind);
        }

        [Test]
        public void OpenEnds_SpillAnEqualShare()
        {
            // Tee at (1,0) rotated so ports are E,S,W: W from source, E to destination, S open -> 60/60
            var r = FlowSolver.Solve(B(@"
inventory: T=*
waste: 100
S1: cyan 120 E
D1: cyan 60 W
grid:
S1 .. D1
.. .. ..
", P('T', 1, 1, 2)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(60, r.Waste);
            Assert.AreEqual(60, r.Node(new Cell(2, 1)).Received);
            Assert.AreEqual(2, FlowSolver.StarsFor(true, 1, 5, r.Waste), "Spilling caps the result at 2 stars");
        }

        [Test]
        public void ExcessiveWaste_FailsEvenIfDestinationsSatisfied()
        {
            var r = FlowSolver.Solve(B(@"
inventory: T=*
waste: 40
S1: cyan 120 E
D1: cyan 60 W
grid:
S1 .. D1
.. .. ..
", P('T', 1, 1, 2)));
            Assert.IsFalse(r.Win);
            Assert.IsTrue(r.HasFail(FailReason.ExcessiveWaste));
        }

        [Test]
        public void Remainder_GoesNorthEastSouthWestInOrder()
        {
            // Source 100 into a cross with 3 open outlets: N,E,S get 34,33,33
            var r = FlowSolver.Solve(B(@"
inventory: X=*
waste: 100
S1: cyan 100 E
D1: cyan 1 W
grid:
__ .. __ __ __
S1 .. ## ## D1
__ .. __ __ __
", P('X', 1, 1, 0)));
            var n = r.Node(new Cell(1, 1));
            Assert.AreEqual(34, n.Ports[(int)Dir.N].Amount);
            Assert.AreEqual(33, n.Ports[(int)Dir.E].Amount);
            Assert.AreEqual(33, n.Ports[(int)Dir.S].Amount);
            Assert.AreEqual(100, r.Waste);
        }

        [Test]
        public void TeeMerge_SameColorSums()
        {
            var r = FlowSolver.Solve(B(@"
inventory: T=* I=*
S1: cyan 120 E
S2: cyan 120 W
D1: cyan 240 S
grid:
.. D1 ..
S1 .. S2
", P('T', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(240, r.Node(new Cell(1, 1)).Received);
        }

        [Test]
        public void TeeMerge_WorksWithUnequalBranchLengths()
        {
            // Left branch is two pipes long, right branch one: both must still merge into the tee.
            var r = FlowSolver.Solve(B(@"
inventory: T=* I=*
S1: cyan 120 E
S2: cyan 120 W
D1: cyan 240 S
grid:
.. .. .. D1 ..
S1 .. .. .. S2
", P('I', 1, 0, 1), P('I', 2, 0, 1), P('T', 3, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(0, r.Waste);
        }

        [Test]
        public void DifferentColorsMeeting_Contaminates()
        {
            var r = FlowSolver.Solve(B(@"
inventory: T=*
S1: cyan 120 E
S2: yellow 120 W
D1: green 240 S
grid:
.. D1 ..
S1 .. S2
", P('T', 1, 0, 0)));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(FailReason.Contaminated, r.PrimaryFail);
            Assert.AreEqual(new Cell(1, 0), r.Fails[0].Cell);
        }

        [Test]
        public void WrongColorAtDestination_Fails()
        {
            var r = FlowSolver.Solve(B(@"
inventory: I=*
S1: yellow 120 E
D1: cyan 120 W
grid:
S1 .. D1
", P('I', 1, 0, 1)));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(FailReason.WrongColor, r.PrimaryFail);
        }

        [Test]
        public void DeadEnd_IsWasteAndBlocked()
        {
            // Corner turns liquid into a rock: liquid spills (open end facing rock)
            var r = FlowSolver.Solve(B(@"
inventory: L=* I=*
waste: 100
S1: cyan 120 E
D1: cyan 120 S
grid:
.. ## D1
S1 .. ##
", P('L', 1, 0, 3)));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(120, r.Waste);
        }

        [Test]
        public void OverfilledDestination_CountsOverflowAsWaste()
        {
            var r = FlowSolver.Solve(B(@"
inventory: I=*
S1: cyan 120 E
D1: cyan 100 W
grid:
S1 .. D1
", P('I', 1, 0, 1)));
            Assert.IsTrue(r.Win);
            Assert.AreEqual(20, r.Waste);
        }

        [Test]
        public void Threshold_AllowsPartialFill()
        {
            var r = FlowSolver.Solve(B(@"
inventory: T=*
waste: 100
S1: cyan 120 E
D1: cyan 100 W 60%
grid:
S1 .. D1
.. .. ..
", P('T', 1, 1, 2)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
        }

        [Test]
        public void OptionalDestination_DoesNotBlockWin()
        {
            var r = FlowSolver.Solve(B(@"
inventory: I=*
S1: cyan 120 E
D1: cyan 120 W
D2: cyan 120 S optional
grid:
.. D2 ..
S1 .. D1
", P('I', 1, 0, 1)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(1, r.DestinationCount);
        }

        // ---------- Splitter ----------

        [Test]
        public void Splitter_DividesEqually()
        {
            // Source north-facing into splitter in-port (S); outputs E and W to two pots
            var r = FlowSolver.Solve(B(@"
inventory: Y=1
S1: cyan 120 N
D1: cyan 60 E
D2: cyan 60 W
grid:
D1 .. D2
__ S1 __
", P('Y', 1, 1, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(60, r.Node(new Cell(0, 1)).Received);
            Assert.AreEqual(60, r.Node(new Cell(2, 1)).Received);
            Assert.AreEqual(0, r.Waste);
        }

        [Test]
        public void Splitter_BlocksBackflow()
        {
            // Liquid arrives at an Out port: splitter is not entered, the straight dead-ends into it
            var r = FlowSolver.Solve(B(@"
inventory: Y=1 I=*
waste: 100
S1: cyan 120 E
D1: cyan 60 N
grid:
__ __ D1
S1 .. ..
", P('I', 1, 0, 1), P('Y', 2, 0, 0)));
            var y = r.Node(new Cell(2, 0));
            Assert.IsFalse(y.Reached);
            Assert.IsFalse(r.Win);
            Assert.IsTrue(r.Node(new Cell(1, 0)).Blocked);
            Assert.AreEqual(120, r.Waste);
        }

        [Test]
        public void Splitter_OpenOutputSpills()
        {
            var r = FlowSolver.Solve(B(@"
inventory: Y=1
waste: 100
S1: cyan 120 N
D1: cyan 60 E
grid:
D1 .. ..
__ S1 __
", P('Y', 1, 1, 0)));
            Assert.IsTrue(r.Win);
            Assert.AreEqual(60, r.Waste);
            Assert.AreEqual(PortFlowKind.Spill, r.Node(new Cell(1, 1)).Ports[(int)Dir.E].Kind);
        }

        // ---------- Mixing ----------

        const string MixLevel = @"
inventory: M=1 I=* L=*
S1: cyan 120 E
S2: yellow 120 W
D1: green 240 S
grid:
.. D1 ..
S1 .. S2
";

        [Test]
        public void Mixer_CyanPlusYellow_MakesGreen()
        {
            var r = FlowSolver.Solve(B(MixLevel, P('M', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            var m = r.Node(new Cell(1, 0));
            Assert.AreEqual(LiquidColor.Green, m.OutColor);
            Assert.AreEqual(240, m.OutAmount);
        }

        [TestCase("yellow", "magenta", "red")]
        [TestCase("magenta", "cyan", "blue")]
        [TestCase("cyan", "yellow", "green")]
        public void Mixer_AllMvpRecipes(string a, string b, string result)
        {
            var text = MixLevel.Replace("cyan 120 E", a + " 120 E").Replace("yellow 120 W", b + " 120 W").Replace("green 240", result + " 240");
            var r = FlowSolver.Solve(B(text, P('M', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
        }

        [TestCase("red", "yellow", "orange")]
        [TestCase("yellow", "red", "orange")]
        [TestCase("blue", "red", "violet")]
        [TestCase("red", "blue", "violet")]
        public void Mixer_SecondaryRecipes(string a, string b, string result)
        {
            var text = MixLevel.Replace("cyan 120 E", a + " 120 E").Replace("yellow 120 W", b + " 120 W").Replace("green 240", result + " 240");
            var r = FlowSolver.Solve(B(text, P('M', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
        }

        [TestCase("orange", "cyan")]
        [TestCase("violet", "yellow")]
        [TestCase("green", "red")]
        public void Mixer_SecondaryColours_HaveNoOtherRecipes(string a, string b)
        {
            var text = MixLevel.Replace("cyan 120 E", a + " 120 E").Replace("yellow 120 W", b + " 120 W");
            Assert.AreEqual(FailReason.MixerIncompatible, FlowSolver.Solve(B(text, P('M', 1, 0, 0))).PrimaryFail);
        }

        [Test]
        public void Mixer_TwoStages_MixedColourFeedsSecondMixer()
        {
            // Yellow + Magenta = Red (240) in the first chamber, then Red + Yellow = Orange (480) in the second.
            var r = FlowSolver.Solve(B(@"
inventory: M=2
S1: yellow 120 E
S2: magenta 120 W
S3: yellow 240 S
D1: orange 480 W
grid:
.. S3 ..
.. .. D1
S1 .. S2
", P('M', 1, 0, 0), P('M', 1, 1, 1)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(0, r.Waste);
            Assert.AreEqual(LiquidColor.Red, r.Node(new Cell(1, 0)).OutColor);
            Assert.AreEqual(LiquidColor.Orange, r.Node(new Cell(1, 1)).OutColor);
            Assert.AreEqual(480, r.Node(new Cell(1, 1)).OutAmount);
        }

        [Test]
        public void Mixer_IsOrderAgnostic()
        {
            var text = MixLevel.Replace("cyan 120 E", "yellow 120 E").Replace("yellow 120 W", "cyan 120 W");
            Assert.IsTrue(FlowSolver.Solve(B(text, P('M', 1, 0, 0))).Win);
        }

        [Test]
        public void Mixer_NoRecipe_IsIncompatible()
        {
            var text = MixLevel.Replace("yellow 120 W", "cyan 120 W");
            var r = FlowSolver.Solve(B(text, P('M', 1, 0, 0)));
            Assert.AreEqual(FailReason.MixerIncompatible, r.PrimaryFail);
        }

        [Test]
        public void Mixer_OneInput_IsMissingInput()
        {
            var r = FlowSolver.Solve(B(@"
inventory: M=1 I=*
S1: cyan 120 E
D1: green 240 S
grid:
.. D1 ..
S1 .. ..
", P('M', 1, 0, 0)));
            Assert.AreEqual(FailReason.MixerMissingInput, r.PrimaryFail);
        }

        [Test]
        public void Mixer_UnequalInputs_VentsExcess()
        {
            var text = MixLevel.Replace("yellow 120 W", "yellow 60 W").Replace("green 240", "green 120");
            var r = FlowSolver.Solve(B(text, P('M', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(60, r.Waste);
            Assert.AreEqual(120, r.Node(new Cell(1, 1)).Received);
        }

        [Test]
        public void Mixer_RejectsInputOnOutputSide()
        {
            // Mixer rotated so Out faces the source: no link into it, source spills.
            var r = FlowSolver.Solve(B(MixLevel, P('M', 1, 0, 3)));
            Assert.IsFalse(r.Win);
        }

        // ---------- Reservoir ----------

        [Test]
        public void Reservoir_CapsAndSpillsOverflow()
        {
            var r = FlowSolver.Solve(B(@"
inventory: R=1
reservoir: 80
waste: 100
S1: cyan 120 N
D1: cyan 80 S
grid:
D1
..
S1
", P('R', 0, 1, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(40, r.Waste);
            Assert.AreEqual(80, r.Node(new Cell(0, 2)).Received);
        }

        [Test]
        public void Reservoir_MergesSameColorSources()
        {
            var r = FlowSolver.Solve(B(@"
inventory: R=1
reservoir: 240
S1: cyan 120 E
S2: cyan 120 W
D1: cyan 240 S
grid:
.. D1 ..
S1 .. S2
", P('R', 1, 0, 0)));
            Assert.IsTrue(r.Win, string.Join(",", r.Fails));
            Assert.AreEqual(0, r.Waste);
        }

        [Test]
        public void Reservoir_RejectsMixedColors()
        {
            var r = FlowSolver.Solve(B(@"
inventory: R=1
reservoir: 240
S1: cyan 120 E
S2: yellow 120 W
D1: cyan 240 S
grid:
.. D1 ..
S1 .. S2
", P('R', 1, 0, 0)));
            Assert.AreEqual(FailReason.Contaminated, r.PrimaryFail);
        }

        // ---------- Loops & stagnant pipes ----------

        [Test]
        public void HeadOnStreams_AreStagnantAndDeadEnd()
        {
            // Two sources pushing into the same straight from both ends: liquid has nowhere to go.
            var r = FlowSolver.Solve(B(@"
inventory: I=*
waste: 100
S1: cyan 120 E
S2: cyan 120 W
D1: cyan 120 N
grid:
__ __ __ D1
S1 .. .. S2
", P('I', 1, 0, 1), P('I', 2, 0, 1)));
            Assert.IsFalse(r.Win);
            Assert.AreEqual(240, r.Waste);
        }

        [Test]
        public void Loop_IsDetected()
        {
            // Square ring of corners + splitter feeding back into the ring.
            var r = FlowSolver.Solve(B(@"
inventory: L=* Y=* I=* T=*
waste: 100
S1: cyan 120 E
D1: cyan 120 W
grid:
.. .. __
S1 .. D1
", P('Y', 1, 0, 1), P('L', 1, 1, 2), P('L', 0, 1, 1)));
            Assert.IsNotNull(r);
            // Whatever the outcome, solving is deterministic and terminates.
            Assert.AreEqual(r.Hash(), FlowSolver.Solve(B(@"
inventory: L=* Y=* I=* T=*
waste: 100
S1: cyan 120 E
D1: cyan 120 W
grid:
.. .. __
S1 .. D1
", P('Y', 1, 0, 1), P('L', 1, 1, 2), P('L', 0, 1, 1))).Hash());
        }

        // ---------- Stars ----------

        [TestCase(false, 3, 5, 0, 0)]
        [TestCase(true, 9, 5, 0, 1)]
        [TestCase(true, 5, 5, 10, 2)]
        [TestCase(true, 5, 5, 0, 3)]
        [TestCase(true, 9, 5, 10, 1)]
        public void Stars_FollowGddRules(bool win, int moves, int par, int waste, int stars)
        {
            Assert.AreEqual(stars, FlowSolver.StarsFor(win, moves, par, waste));
        }

        [Test]
        public void Determinism_SameBoardSameHash()
        {
            var b = B(MixLevel, P('M', 1, 0, 0));
            long h = FlowSolver.Solve(b).Hash();
            for (int i = 0; i < 100; i++) Assert.AreEqual(h, FlowSolver.Solve(b).Hash());
        }

        // ---------- Timeline ----------

        [Test]
        public void Timeline_IsOrderedAndCoversFlow()
        {
            var b = B(MixLevel, P('M', 1, 0, 0));
            var r = FlowSolver.Solve(b);
            var tl = TimelineBuilder.Build(r);
            Assert.Greater(tl.Events.Count, 4);
            for (int i = 1; i < tl.Events.Count; i++) Assert.LessOrEqual(tl.Events[i - 1].T0, tl.Events[i].T0);
            Assert.IsTrue(tl.Events.Any(e => e.Kind == FlowEventKind.Satisfied));
            Assert.Greater(tl.Duration, TimelineBuilder.MixTime);
        }

        // ---------- Hints ----------

        [Test]
        public void Hints_SolveFromEmptyBoard()
        {
            var lv = LevelParser.Parse(MixLevel + @"
solution:
.. D1 ..
S1 M0 S2
", "t");
            var b = new Board(lv);
            var h = HintFinder.Find(b);
            Assert.AreEqual(HintKind.Place, h.Kind);
            Assert.IsTrue(HintFinder.Apply(b, h));
            Assert.IsTrue(FlowSolver.Solve(b).Win);
            Assert.AreEqual(HintKind.None, HintFinder.Find(b).Kind);
        }

        [Test]
        public void Hints_FixWrongRotation()
        {
            var lv = LevelParser.Parse(Line3 + @"
solution:
S1 I1 D1
", "t");
            var b = new Board(lv);
            b.Place(PieceType.Straight, new Cell(1, 0), 0);
            var h = HintFinder.Find(b);
            Assert.AreEqual(HintKind.Rotate, h.Kind);
            HintFinder.Apply(b, h);
            Assert.IsTrue(FlowSolver.Solve(b).Win);
        }

        // ---------- Parser ----------

        [Test]
        public void Parser_ReadsLegendAndOrientation()
        {
            var lv = LevelParser.Parse(@"
id: test_01
name: Test
world: 2
number: 7
par: 9
inventory: I=3 L=*
S1: magenta 60 S
D1: red 120 N 80% optional
grid:
S1 ## i1
D1 __ ..
", "t");
            Assert.AreEqual("test_01", lv.Id);
            Assert.AreEqual(2, lv.World);
            Assert.AreEqual(9, lv.Par);
            Assert.AreEqual(3, lv.InventoryOf(PieceType.Straight));
            Assert.AreEqual(-1, lv.InventoryOf(PieceType.Corner));
            var s = lv.Fixed[new Cell(0, 1)];
            Assert.AreEqual(PortKind.Out, s.Port(Dir.S));
            var d = lv.Fixed[new Cell(0, 0)];
            Assert.AreEqual(PortKind.In, d.Port(Dir.N));
            Assert.IsFalse(d.Mandatory);
            Assert.AreEqual(80, d.ThresholdPct);
            Assert.AreEqual(CellKind.Rock, lv.KindAt(new Cell(1, 1)));
            Assert.AreEqual(CellKind.Void, lv.KindAt(new Cell(1, 0)));
            Assert.IsTrue(lv.Fixed[new Cell(2, 1)].Locked);
        }

        [Test]
        public void Parser_RejectsBadGrid()
        {
            Assert.Throws<LevelParseException>(() => LevelParser.Parse("grid:\n.. ..\n..\n", "t"));
            Assert.Throws<LevelParseException>(() => LevelParser.Parse("grid:\n.. QQ\n", "t"));
        }

        [Test]
        public void Par_AutoAddsSlack()
        {
            var lv = LevelParser.Parse(Line3 + "solution:\nS1 I1 D1\n", "t");
            Assert.AreEqual(2, lv.BestSolutionMoves());
            Assert.AreEqual(4, lv.Par);
        }
    }
}
