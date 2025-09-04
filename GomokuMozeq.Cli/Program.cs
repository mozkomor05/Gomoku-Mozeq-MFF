using GomokuMozeq.Core;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Cli;

internal static class Program
{
    private static async Task Main()
    {
        var eval = new PatternBoardEvaluator<FixedArrayBoard>();
        var engine = new IterativeParallelPvs<FixedArrayBoard, PatternBoardEvaluator<FixedArrayBoard>>(eval);

        var playerX = new HumanPlayer<FixedArrayBoard>(Player.X);
        var playerO = new AiPlayer<FixedArrayBoard>(Player.O, engine, AiDifficulty.Hard);

        await using var game = new GomokuGame<FixedArrayBoard>(playerX, playerO);

        game.MoveMade += (_, e) =>
        {
            // Console.Clear();
            Console.WriteLine(e.Board);
            Console.WriteLine($"{e.Side.ToChar()} played {e.Move.Point}");

            if (e.Stats is not null)
            {
                Console.WriteLine(
                    $"depth {e.Stats.DepthReached} | " +
                    $"nodes {e.Stats.Nodes:N0} | " +
                    $"time {e.Stats.LastIterMs:F1} ms | " +
                    $"nps  {e.Stats.NodesPerSecond:N0}");
            }
        };

        game.GameEnded += (_, e) =>
        {
            Console.WriteLine($"\nGame ended – winner: {e.Winner}");
            Environment.Exit(0);
        };

        Console.Clear();
        Console.WriteLine(game.Board);

        _ = game.StartAsync(); // run the internal game loop

        while (true)
        {
            while (game.IsAiThinking)
                await Task.Delay(50);

            Console.Write("\nEnter move as \"col row\" (or q to quit): ");
            var line = Console.ReadLine();
            if (line is null) continue;

            if (line.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
                break;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], out var col) ||
                !int.TryParse(parts[1], out var row))
            {
                Console.WriteLine("Invalid input.");
                continue;
            }

            if (!game.HumanPlay(new BoardPoint(col, row)))
                Console.WriteLine("Illegal move. Try again.");
        }
    }
}