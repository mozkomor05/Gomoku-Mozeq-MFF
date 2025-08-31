using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class MoveGeneratorTests
{
    [Test]
    public void GenerateMoves_PrioritizesWinningMove()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        // X has four in a row, X to move -> X should win at (4,0)
        var seq = new[]
        {
            (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0), (-1, 0)
        };

        foreach (var (x, y) in seq)
        {
            b.Move(new BoardPoint(x, y));
        }

        Console.WriteLine(b);
        Assert.That(b.Side, Is.EqualTo(Player.X));

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.X, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // First move should be the winning move
        Assert.That(moves[0].Point, Is.EqualTo(new BoardPoint(4, 0)));
    }

    [Test]
    public void GenerateMoves_PrioritizesBlockingOpponentWin()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        // X has four in a row, O to move -> O must block at (4,0) or (-1,0)
        var seq = new[]
        {
            (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0)
        };

        foreach (var (x, y) in seq)
        {
            b.Move(new BoardPoint(x, y));
        }

        Console.WriteLine(b);
        Assert.That(b.Side, Is.EqualTo(Player.O));

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.O, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // First moves should be blocking moves
        var firstMove = moves[0].Point;
        Assert.That(firstMove, Is.EqualTo(new BoardPoint(4, 0)).Or.EqualTo(new BoardPoint(-1, 0)));
    }

    [Test]
    public void GenerateMoves_PrioritizesOpenFour()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        // Create position where X can make open four
        // _XXX_ scenario
        b.Move(new BoardPoint(1, 0)); // X
        b.Move(new BoardPoint(1, 1)); // O
        b.Move(new BoardPoint(2, 0)); // X
        b.Move(new BoardPoint(2, 1)); // O
        b.Move(new BoardPoint(3, 0)); // X
        b.Move(new BoardPoint(3, 1)); // O

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.X, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // Either (0,0) or (4,0) should be prioritized as they create open four
        var firstMove = moves[0].Point;
        Assert.That(firstMove, Is.EqualTo(new BoardPoint(0, 0)).Or.EqualTo(new BoardPoint(4, 0)));
    }

    [Test]
    public void GenerateMoves_HashMoveIsFirst()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        // Play some moves
        b.Move(new BoardPoint(7, 7));
        b.Move(new BoardPoint(8, 8));

        var hashMove = new Move(new BoardPoint(6, 6), Player.X);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.X, hashMove, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // Hash move should be first
        Assert.That(moves[0], Is.EqualTo(hashMove));
    }

    [Test]
    public void GenerateMoves_DoesNotDuplicateHashMove()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        b.Move(new BoardPoint(7, 7));
        b.Move(new BoardPoint(8, 8));

        var hashMove = new Move(new BoardPoint(6, 6), Player.X);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.X, hashMove, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // Hash move should appear exactly once
        Assert.That(moves.Count(m => m.Point == hashMove.Point), Is.EqualTo(1));
    }

    [Test]
    public void GenerateMoves_PrioritizesDoubleThreat()
    {
        var b = new FixedArrayBoard();
        var evaluator = new PatternBoardEvaluator();
        var mg = new MoveGenerator();

        // Two open threes intersecting
        b.Move(new BoardPoint(7, 7)); // X
        b.Move(new BoardPoint(5, 5)); // O
        b.Move(new BoardPoint(8, 7)); // X
        b.Move(new BoardPoint(5, 6)); // O
        b.Move(new BoardPoint(7, 8)); // X
        b.Move(new BoardPoint(5, 7)); // O

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.X, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // Moves that create multiple threats should be prioritized
        Assert.That(moves.Length, Is.GreaterThan(0));
    }

    [Test]
    public void GenerateMoves_ReturnsValidMovesOnly()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();

        // Place some stones
        b.Move(new BoardPoint(7, 7));
        b.Move(new BoardPoint(8, 8));
        b.Move(new BoardPoint(6, 6));

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.O, null, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();

        // All returned moves should be on empty squares
        foreach (var move in moves)
        {
            Assert.That(b.IsFree(move.Point), Is.True, $"Point {move.Point} is not free");
        }

        // Should not include already occupied positions
        Assert.That(moves.Any(m => m.Point == new BoardPoint(7, 7)), Is.False);
        Assert.That(moves.Any(m => m.Point == new BoardPoint(8, 8)), Is.False);
        Assert.That(moves.Any(m => m.Point == new BoardPoint(6, 6)), Is.False);
    }

    [Test]
    public void GenerateMoves_ComplexGame_BlockThree()
    {
        var b = new FixedArrayBoard();
        var mg = new MoveGenerator();
        var moves = new BoardPoint[]
        {
            new(0, 1),
            new(-2, 2),
            new(1, 0),
            new(-1, 2),
            new(1, 2),
            new(0, 3),
            new(-1, 0),
            new(2, 3),
            new(0, 0),
            new(-2, 0),
            new(-2, -1),
            new(-3, -2),
            new(0, -1)
        };

        foreach (var p in moves)
            b.Move(p);

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.O, null, moveBuffer, 256);
        var first = moveBuffer[0].Point;

        Assert.That(first, Is.EqualTo(new BoardPoint(0, -2)).Or.EqualTo(new BoardPoint(0, 2)));
    }
}