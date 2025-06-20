using GomokuMozeq.Core;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Cli;

class Program
{
    static async Task Main()
    {
        var eval = new ThreatBoardEvaluator();
        var ai = new IterativeParallelPvs(Player.O, eval);

        await using var gc = new GameController(ai);

        // every move (human or computer) → redraw board
        gc.MoveMade += static (sender, args) =>
        {
            var gc = (GameController)sender!;

            Console.Clear();
            Console.WriteLine(args.Board);
            Console.WriteLine($"{args.Move.Player.ToChar()} played {args.Move.Point}");

            var stats = args.Stats;

            if (stats is not null)
            {
                Console.WriteLine($"[search] depth {stats.DepthReached} | " +
                                  $"nodes {stats.Nodes:N0} | " +
                                  $"time {stats.LastIterMs:F1} ms");
            }
        };

        gc.GameEnded += static (_, args) =>
        {
            Console.WriteLine($"\nGame ended – winner: {args.Winner}");
            Environment.Exit(0);
        };

        Console.Clear();
        Console.WriteLine(gc.GetCurrentBoard());

        await gc.EnsureFirstAiMove();

        while (true)
        {
            Console.Write("\nEnter move as \"col row\" (or q to quit): ");
            var line = Console.ReadLine();
            if (line is null) continue;
            if (line.Trim().Equals("q", StringComparison.OrdinalIgnoreCase)) break;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], out var x) ||
                !int.TryParse(parts[1], out var y))
            {
                Console.WriteLine("Invalid input.");
                continue;
            }

            var res = await gc.PlayHumanMoveAsync(new BoardPoint(x, y));

            if (!res)
            {
                Console.WriteLine("Invalid move. Try again.");
            }
        }
    }
}