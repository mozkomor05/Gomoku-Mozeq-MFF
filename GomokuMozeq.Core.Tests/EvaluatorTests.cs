using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class EvaluatorTests
{
    private static void Play(BoardState b, BoardPoint p, IIncrementalEvaluator eval) =>
        eval.OnMoveApplied(b, b.Move(p));

    [Test]
    public void Evaluate_ReturnsPositiveForXWin_NegativeForOWin()
    {
        var b = new BoardState();
        var eval = new ThreatBoardEvaluator();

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
}