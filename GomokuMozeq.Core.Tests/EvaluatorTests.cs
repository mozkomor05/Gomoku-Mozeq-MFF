using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class EvaluatorTests
{
    private static void Play(FixedArrayBoard b, BoardPoint p, IIncrementalEvaluator<FixedArrayBoard> eval) =>
        eval.OnMoveApplied(b, b.Move(p));

    [Test]
    public void Evaluate_ReturnsPositiveForXWin_NegativeForOWin()
    {
        var b = new FixedArrayBoard();
        var eval = new PatternBoardEvaluator<FixedArrayBoard>();

        // X wins
        for (var i = 0; i < 5; i++)
        {
            Play(b, new(i, 0), eval);
            if (i != 4) Play(b, new BoardPoint(i, 1), eval); // O
        }

        Console.WriteLine(b);
        Assert.That(eval.Evaluate(b), Is.GreaterThanOrEqualTo(BoardEvaluation.SufficientWinScore));

        // Roll back to empty and let O win
        while (b.Ply > 0) b.Undo();

        for (var i = 0; i < 5; i++)
        {
            Play(b, new(i * 2, 0), eval);
            Play(b, new(i, 1), eval);
        }

        Console.WriteLine(b);
        Assert.That(eval.Evaluate(b), Is.LessThanOrEqualTo(-BoardEvaluation.SufficientWinScore));
    }

    [Test]
    public void Evaluate_ComplexPositions()
    {
        var b = new FixedArrayBoard();
        var eval = new PatternBoardEvaluator<FixedArrayBoard>();

        (int x, int y)[] position = [(0, 1), (-2, 2), (0, 0), (-4, 0), (0, 2), (0, -1), (1, 1), (-1, 3), (-3, 1)];
        foreach (var (x, y) in position)
            Play(b, new BoardPoint(x, y), eval);

        var score = eval.Evaluate(b);

        Console.WriteLine(b);
        Console.WriteLine(score);
        Assert.That(score, Is.GreaterThan(0));
    }

    [Test]
    public void Evaluate_FindBestMove()
    {
        var b = new FixedArrayBoard();
        var eval = new PatternBoardEvaluator<FixedArrayBoard>();

        var position = new (int x, int y)[]
        {
            (0, 1), // X
            (-2, 2), // O
            (0, 0), // X
            (-2, 1), // O
            (0, -1), // X
            (0, 2), // O
            (-2, 0), // X
            (-1, 2), // O
            (1, 2), // X
            (-1, 0), // O
            (-1, -1) // X
        };

        foreach (var (x, y) in position)
            Play(b, new BoardPoint(x, y), eval);

        Span<Move> moveBuffer = stackalloc Move[256];
        var moveCount = eval.GenerateMoves(b, Player.O, null, moveBuffer, 256);
        var move = moveBuffer[0].Point;
        var possible = new BoardPoint[] { new(-3, 2), new(0, -2) };

        Console.WriteLine(b);
        Assert.That(possible, Has.Member(move),
            $"Expected one of: {string.Join(", ", possible)}, got {move}");
    }
}