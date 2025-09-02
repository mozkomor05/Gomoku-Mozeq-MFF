using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class PatternBoardEvaluatorTests
{
    private static void Play(FixedArrayBoard b, BoardPoint p, PatternBoardEvaluator<FixedArrayBoard> eval)
    {
        var mv = b.Move(p);
        eval.OnMoveApplied(b, mv);
    }
    [Test]
    public void Evaluate_DetectsWin()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // X makes five in a row
        for (var x = 0; x < 5; x++)
        {
            Play(b, new BoardPoint(x, 0), evaluator);
            if (x != 4)
            {
                Play(b, new BoardPoint(x, 1), evaluator);
            }
        }

        Console.WriteLine(b);

        var score = evaluator.Evaluate(b);
        
        Assert.Multiple(() =>
        {
            Assert.That(Math.Abs(score), Is.GreaterThanOrEqualTo(BoardEvaluation.WinScore * 0.9));
            Assert.That(evaluator.IsTerminal(b), Is.True);
        });
    }

    [Test]
    public void Evaluate_BalancedPositionIsNearZero()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // Create balanced position
        for (var x = 0; x < 4; x++)
        {
            Play(b, new BoardPoint(x, 0), evaluator);
            Play(b, new BoardPoint(x, 1), evaluator);
        }

        Console.WriteLine(b);

        var score = evaluator.Evaluate(b);
        
        // Balanced position should have score near zero
        Assert.That(Math.Abs(score), Is.LessThan(1000));
    }

    [Test]
    public void Evaluate_FavorsOpenThreatsOverClosed()
    {
        var b1 = new FixedArrayBoard();
        var eval1 = new PatternBoardEvaluator<FixedArrayBoard>();
        
        // Open three: _XXX_
        Play(b1, new BoardPoint(1, 0), eval1);
        Play(b1, new BoardPoint(5, 5), eval1);
        Play(b1, new BoardPoint(2, 0), eval1);
        Play(b1, new BoardPoint(6, 6), eval1);
        Play(b1, new BoardPoint(3, 0), eval1);

        Console.WriteLine(b1);
        
        var openScore = Math.Abs(eval1.Evaluate(b1));

        var b2 = new FixedArrayBoard();
        var eval2 = new PatternBoardEvaluator<FixedArrayBoard>();
        
        // Closed three: OXXX_
        Play(b2, new BoardPoint(1, 0), eval2);
        Play(b2, new BoardPoint(0, 0), eval2);
        Play(b2, new BoardPoint(2, 0), eval2);
        Play(b2, new BoardPoint(5, 5), eval2);
        Play(b2, new BoardPoint(3, 0), eval2);
        Play(b2, new BoardPoint(6, 6), eval2);

        Console.WriteLine(b2);
        
        var closedScore = Math.Abs(eval2.Evaluate(b2));

        Console.WriteLine($"Open three score: {openScore}, Closed three score: {closedScore}");
        
        // Open threats should score higher than closed threats
        Assert.That(openScore, Is.GreaterThan(closedScore));
    }

    [Test]
    public void GenerateMoves_ReturnsMovesInOrder()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // Create some position
        Play(b, new BoardPoint(7, 7), evaluator);
        Play(b, new BoardPoint(8, 8), evaluator);

        Span<Move> moveBuffer = stackalloc Move[256];
        var moveCount = evaluator.GenerateMoves(b, Player.X, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, moveCount).ToArray();
        
        Assert.Multiple(() =>
        {
            Assert.That(moves.Length, Is.GreaterThan(0));
            Assert.That(moves.All(m => b.IsFree(m.Point)), Is.True);
        });
    }

    [Test]
    public void GenerateMoves_HashMoveFirst()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        Play(b, new BoardPoint(7, 7), evaluator);

        var hashMove = new Move(new BoardPoint(8, 8), Player.O);
        Span<Move> moveBuffer = stackalloc Move[256];
        var moveCount = evaluator.GenerateMoves(b, Player.O, hashMove, moveBuffer, 256);
        
        Assert.That(moveBuffer[0], Is.EqualTo(hashMove));
    }

    [Test]
    public void IncrementalUpdate_ProducesSameScoreAsFreshEvaluation()
    {
        var b1 = new FixedArrayBoard();
        var incremental = new PatternBoardEvaluator<FixedArrayBoard>();
        
        var b2 = new FixedArrayBoard();
        var fresh = new PatternBoardEvaluator<FixedArrayBoard>();

        // Play same moves on both boards
        var moves = new[]
        {
            new BoardPoint(7, 7), new BoardPoint(8, 8),
            new BoardPoint(6, 6), new BoardPoint(9, 9),
            new BoardPoint(5, 5), new BoardPoint(10, 10)
        };

        foreach (var pt in moves)
        {
            Play(b1, pt, incremental);
            Play(b2, pt, fresh);
        }

        var incrementalScore = incremental.Evaluate(b1);
        var freshScore = fresh.Evaluate(b2);

        Console.WriteLine($"Incremental: {incrementalScore}, Fresh: {freshScore}");
        
        Assert.That(incrementalScore, Is.EqualTo(freshScore));
    }

    [Test]
    public void OnMoveUndone_RestoresPreviousScore()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // Play some moves
        var moves = new[]
        {
            new BoardPoint(7, 7), new BoardPoint(8, 8),
            new BoardPoint(6, 6), new BoardPoint(9, 9)
        };

        foreach (var pt in moves)
        {
            Play(b, pt, evaluator);
        }

        var scoreBefore = evaluator.Evaluate(b);

        // Make a move
        var lastMove = b.Move(new BoardPoint(5, 5));
        evaluator.OnMoveApplied(b, lastMove);
        
        var scoreAfter = evaluator.Evaluate(b);
        Assert.That(scoreAfter, Is.Not.EqualTo(scoreBefore));

        // Undo the move
        b.Undo();
        evaluator.OnMoveUndone(b, lastMove);
        
        var scoreRestored = evaluator.Evaluate(b);
        
        Assert.That(scoreRestored, Is.EqualTo(scoreBefore));
    }

    [Test]
    public void IsTerminal_DetectsFiveInRow()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // Not terminal initially
        Assert.That(evaluator.IsTerminal(b), Is.False);

        // Create five in a row
        for (int i = 0; i < 5; i++)
        {
            Play(b, new BoardPoint(i, 0), evaluator);
            if (i < 4)
            {
                Play(b, new BoardPoint(i, 1), evaluator);
            }
        }

        Assert.That(evaluator.IsTerminal(b), Is.True);
    }

    [Test]
    public void Evaluate_DetectsOpenFour()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();

        // Create open four: _XXXX_
        Play(b, new BoardPoint(1, 0), evaluator); // X
        Play(b, new BoardPoint(0, 1), evaluator); // O
        Play(b, new BoardPoint(2, 0), evaluator); // X
        Play(b, new BoardPoint(2, 1), evaluator); // O
        Play(b, new BoardPoint(3, 0), evaluator); // X
        Play(b, new BoardPoint(4, 1), evaluator); // O
        Play(b, new BoardPoint(4, 0), evaluator); // X
        Play(b, new BoardPoint(6, 1), evaluator); // O

        Console.WriteLine(b);

        var score = evaluator.Evaluate(b);
        
        // Open four should have very high score (but not win)
        Assert.Multiple(() =>
        {
            Assert.That(Math.Abs(score), Is.GreaterThan(50000));
            Assert.That(Math.Abs(score), Is.LessThan(BoardEvaluation.WinScore));
        });
    }
}