using System;
using System.IO;
using System.Linq;
using Colorfall.Core;
using NUnitLite;

namespace Colorfall.Harness
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "sim")
            {
                // dotnet run -- sim <file.cflevel> [solutionIndex]
                var lv = LevelParser.Parse(File.ReadAllText(args[1]), args[1]);
                int si = args.Length > 2 ? int.Parse(args[2]) : 0;
                var b = new Board(lv);
                if (lv.Solutions.Count > si) b.Apply(lv.Solutions[si]);
                Console.WriteLine(LevelParser.BoardToText(b));
                var r = FlowSolver.Solve(b);
                Console.WriteLine($"win={r.Win} waste={r.Waste}/{r.TotalEmitted} par={lv.Par} best={lv.BestSolutionMoves()} fails={string.Join(",", r.Fails)}");
                foreach (var n in r.Ordered)
                    Console.WriteLine($"  {n.Cell} {n.Piece.Type} in={n.InColor}:{n.InAmount} out={n.OutColor}:{n.OutAmount} waste={n.Wasted} recv={n.Received} err={n.Error}");
                return 0;
            }
            if (args.Length > 0 && args[0] == "generate")
            {
                // dotnet run -- generate <world> <firstNumber> <count> <seed> <out.txt>
                return Colorfall.Tools.LevelGen.Run(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4]), args[5],
                    Colorfall.Tests.TestPaths.LevelsDir);
            }
            if (args.Length > 0 && args[0] == "validate")
            {
                string dir = args.Length > 1 ? args[1] : Colorfall.Tests.TestPaths.LevelsDir;
                int bad = 0;
                foreach (var f in Directory.GetFiles(dir, "*.cflevel", SearchOption.AllDirectories).OrderBy(x => x))
                {
                    try
                    {
                        var lv = LevelParser.Parse(File.ReadAllText(f), Path.GetFileName(f));
                        var issues = LevelValidator.Validate(lv);
                        Console.WriteLine($"{(issues.Count == 0 ? "OK  " : "FAIL")} {Path.GetFileName(f),-16} {lv.Width}x{lv.Height} best={lv.BestSolutionMoves(),3} par={lv.Par,3}  {lv.Name}");
                        foreach (var i in issues) Console.WriteLine("       - " + i);
                        if (issues.Count > 0) bad++;
                    }
                    catch (Exception e) { Console.WriteLine("ERR  " + Path.GetFileName(f) + ": " + e.Message); bad++; }
                }
                return bad;
            }
            return new AutoRun(typeof(Program).Assembly).Execute(args.Concat(new[] { "--noresult", "--labels=Off" }).ToArray());
        }
    }
}
