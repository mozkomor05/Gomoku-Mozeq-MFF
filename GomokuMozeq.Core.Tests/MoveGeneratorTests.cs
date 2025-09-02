using System.Xml;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class MoveGeneratorTests
{
    [Test]
    public void GenerateMoves_PrioritizesWinningMove()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // X has four in a row, X to move -> X should win at (4,0)
        var seq = new[]
        {
            (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0), (-1, 0)
        };

        foreach (var (x, y) in seq)
        {
            enc.OnMoveApplied(b, b.Move(new BoardPoint(x, y)));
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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // X has four in a row, O to move -> O must block at (4,0) or (-1,0)
        var seq = new[]
        {
            (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0)
        };

        foreach (var (x, y) in seq)
        {
            enc.OnMoveApplied(b, b.Move(new BoardPoint(x, y)));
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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Create position where X can make open four
        // _XXX_ scenario
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 1))); // O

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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Play some moves
        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 7)));
        enc.OnMoveApplied(b, b.Move(new BoardPoint(8, 8)));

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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 7)));
        enc.OnMoveApplied(b, b.Move(new BoardPoint(8, 8)));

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
        var evaluator = new PatternBoardEvaluator<FixedArrayBoard>();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Two open threes intersecting
        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 7))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 5))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(8, 7))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 6))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 8))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 7))); // O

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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Place some stones
        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 7)));
        enc.OnMoveApplied(b, b.Move(new BoardPoint(8, 8)));
        enc.OnMoveApplied(b, b.Move(new BoardPoint(6, 6)));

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
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);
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
            enc.OnMoveApplied(b, b.Move(p));

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateMoves(b, Player.O, null, moveBuffer, 256);
        var first = moveBuffer[0].Point;

        Assert.That(first, Is.EqualTo(new BoardPoint(0, -2)).Or.EqualTo(new BoardPoint(0, 2)));
    }


    [Test]
    public void GenerateForcingMoves_FindsWinningMove_X_OOO()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // X_OOO pattern - O must win at (1,0)
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 2))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(4, 0))); // O
        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.O, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should return exactly one winning move");
        // The pattern X_OOO at positions 0,_,2,3,4 can be completed at 1 or 5
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(1, 0)).Or.EqualTo(new BoardPoint(5, 0)),
            "Winning move should be at (1,0) or (5,0)");
    }

    [Test]
    public void GenerateForcingMoves_FindsWinningMove_XX_XX()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // XX_XX pattern - X must win at (2,0)
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(4, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 1))); // O
        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should return exactly one winning move");
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(2, 0)),
            "Winning move should be at (2,0) to complete XX_XX");
    }

    [Test]
    public void GenerateForcingMoves_CreatesOpenFour_XXX()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // _XXX_ pattern - X should create open four
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 1))); // O
        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        var moves = moveBuffer.Slice(0, count).ToArray();
        var points = moves.Select(m => m.Point).ToArray();

        // Should play at (0,0) or (4,0) to create open four
        Assert.That(points.Contains(new BoardPoint(0, 0)) && points.Contains(new BoardPoint(4, 0)),
            Is.True, $"Should create open four at (0,0) or (4,0), but got: {string.Join(", ", points)}");
    }

    [Test]
    public void GenerateForcingMoves_BlocksOpenFour()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // O has _OOO_ pattern - X must block
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 2))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 3))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 1))); // O

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should return exactly one winning move");

        var moves = moveBuffer.Slice(0, count).ToArray();
        var points = moves.Select(m => m.Point).ToArray();

        Assert.That(points, Does.Contain(new BoardPoint(0, 1)), "Should block at (0,1)");
    }

    [Test]
    public void GenerateForcingMoves_FindOpponentThreat()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 7))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 5))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(8, 7))); // X 
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 6))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(7, 8))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 7))); // O

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(2), "Should return two blocking moves");

        var moves = moveBuffer.Slice(0, count).ToArray();
        var points = moves.Select(m => m.Point).ToArray();

        Assert.That(points.Contains(new BoardPoint(5, 4)), Is.True, "Should block at (5,4)");
        Assert.That(points.Contains(new BoardPoint(5, 8)), Is.True, "Should block at (5,8)");
    }

    [Test]
    public void GenerateForcingMoves_ComplexPosition_MultipleThreats()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Complex position: X has XXXX_, O has _OOO_
        // X should win immediately
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // X

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should return only winning move despite O's threat");
        // Can win at either end of XXXX pattern
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(-1, 0)).Or.EqualTo(new BoardPoint(4, 0)),
            "Should win at (-1,0) or (4,0)");
    }

    [Test]
    public void GenerateForcingMoves_DiagonalWin()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Diagonal XXXX_
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 2))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 2))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 3))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 3))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 4))); // O

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should find diagonal winning move");
        // Diagonal can be completed at either end
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(4, 4)).Or.EqualTo(new BoardPoint(-1, -1)),
            "Should win at (4,4) or (-1,-1) diagonally");
    }

    [Test]
    public void GenerateForcingMoves_VerticalWin()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Vertical O_OOO
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 2))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 2))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 3))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 3))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 4))); // O

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.O, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should find vertical winning move");
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(1, 1)), "Should win at (1,1) vertically");
    }

    [Test]
    public void GenerateForcingMoves_PriorityOrder_WinOverBlock()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(3, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(5, 5))); // O 

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(1), "Should return only winning move");
        Assert.That(moveBuffer[0].Point, Is.EqualTo(new BoardPoint(-1, 0)).Or.EqualTo(new BoardPoint(4, 0)),
            "Should win, not block");
    }

    [Test]
    public void GenerateForcingMoves_OnlyForcingMove()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(-1, 0))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(1, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(-1, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 3))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(2, 2))); // O 

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);
        var moves = moveBuffer.Slice(0, count).ToArray();
        var points = moves.Select(m => m.Point).ToArray();

        Assert.That(count, Is.EqualTo(2), "Should return exactly one forcing move");
        Assert.That(points.Contains(new BoardPoint(3, 0)) && points.Contains(new BoardPoint(4, 0)),
            Is.True, "Forcing moves should be at (3,0) or (4,0)");
    }

    [Test]
    public void GenerateForcingMoves_NoForcingMoves_ReturnsEmpty()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        // Simple position with no threats
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 0))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 1))); // O
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 2))); // X
        enc.OnMoveApplied(b, b.Move(new BoardPoint(0, 3))); // O

        Console.WriteLine(b);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(0), "Should return no moves when there are no forcing moves");
    }

    [Test]
    public void GenerateForcingMoves_EmptyBoard_ReturnsEmpty()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var mg = new MoveGenerator<FixedArrayBoard>(enc);

        Span<Move> moveBuffer = stackalloc Move[256];
        var count = mg.GenerateForcingMoves(b, Player.X, moveBuffer, 256);

        Assert.That(count, Is.EqualTo(0), "Empty board should have no forcing moves");
    }
}