using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class BoardEvaluatorTests
{
    [Test]
    public void Score_InitializedCorrectly()
    {
        var eval1 = new BoardEvaluator();
        Assert.That(eval1.Score, Is.EqualTo(0));

        var eval2 = new BoardEvaluator(100);
        Assert.That(eval2.Score, Is.EqualTo(100));
    }

    [Test]
    public void OnMoveUndone_RestoresScore()
    {
        var b = new FixedArrayBoard();
        var eval = new BoardEvaluator();

        var initialScore = eval.Score;
        
        var move = b.Move(new BoardPoint(7, 7));
        eval.OnMoveApplied(b, move);
        var scoreAfterMove = eval.Score;
        
        b.Undo();
        eval.OnMoveUndone(b, move);
        
        Assert.That(eval.Score, Is.EqualTo(initialScore));
    }

    [Test]
    public void MultipleMovesAndUndos_MaintainsCorrectScore()
    {
        var b = new FixedArrayBoard();
        var eval = new BoardEvaluator();

        var moves = new[]
        {
            new BoardPoint(7, 7),
            new BoardPoint(8, 8),
            new BoardPoint(6, 6),
            new BoardPoint(9, 9)
        };

        var moveHistory = new List<Move>();
        var scores = new List<double> { eval.Score };

        // Apply moves and record scores
        foreach (var pt in moves)
        {
            var move = b.Move(pt);
            moveHistory.Add(move);
            eval.OnMoveApplied(b, move);
            scores.Add(eval.Score);
        }

        // Undo moves and verify scores
        for (var i = moveHistory.Count - 1; i >= 0; i--)
        {
            b.Undo();
            eval.OnMoveUndone(b, moveHistory[i]);
            Assert.That(eval.Score, Is.EqualTo(scores[i]));
        }
    }

    [Test]
    public void SymmetricPosition_ProducesSameScore()
    {
        var b1 = new FixedArrayBoard();
        var eval1 = new BoardEvaluator();

        var b2 = new FixedArrayBoard();
        var eval2 = new BoardEvaluator();

        // Create symmetric positions
        var moves1 = new[] { new BoardPoint(7, 7), new BoardPoint(8, 8) };
        var moves2 = new[] { new BoardPoint(8, 8), new BoardPoint(7, 7) };

        foreach (var pt in moves1)
        {
            var move = b1.Move(pt);
            eval1.OnMoveApplied(b1, move);
        }

        foreach (var pt in moves2)
        {
            var move = b2.Move(pt);
            eval2.OnMoveApplied(b2, move);
        }

        // Positions should have same absolute evaluation
        Assert.That(Math.Abs(eval1.Score), Is.EqualTo(Math.Abs(eval2.Score)));
    }

    [Test]
    public void WinningPosition_HasHighScore()
    {
        var b = new FixedArrayBoard();
        var eval = new BoardEvaluator();

        // Create five in a row
        for (var i = 0; i < 5; i++)
        {
            var move = b.Move(new BoardPoint(i, 0));
            eval.OnMoveApplied(b, move);
            if (i < 4)
            {
                move = b.Move(new BoardPoint(i, 1));
                eval.OnMoveApplied(b, move);
            }
        }

        Assert.That(Math.Abs(eval.Score), Is.GreaterThanOrEqualTo(BoardEvaluation.WinScore * 0.9));
    }
}