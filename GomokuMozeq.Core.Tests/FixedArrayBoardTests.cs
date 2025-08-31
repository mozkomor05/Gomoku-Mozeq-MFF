using System.Runtime.InteropServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class FixedArrayBoardTests
{
    // ---------- helpers (moved from BoardTestUtils) -----------------
    private static BoardPoint Pt(int x, int y) => new(x, y);

    private static FixedArrayBoard BuildBoard(IEnumerable<BoardPoint> moves)
    {
        var b = new FixedArrayBoard();
        foreach (var p in moves) b.Move(p);
        return b;
    }

    private static ulong HashAfter(params BoardPoint[] moves) => BuildBoard(moves).Hash;

    [Test]
    public void MoveAndUndo_ChangesBoardAndHash()
    {
        var b = new FixedArrayBoard();
        var initialHash = b.Hash;
        var mv = b.Move(new BoardPoint(0, 0));

        Assert.Multiple(() =>
        {
            Assert.That(b[mv.Point], Is.EqualTo(Player.X));
            Assert.That(b.Hash, Is.Not.EqualTo(initialHash));
        });

        b.Undo();
        Assert.Multiple(() =>
        {
            Assert.That(b[mv.Point], Is.EqualTo(Player.None));
            Assert.That(b.Hash, Is.EqualTo(initialHash));
            Assert.That(b.Side, Is.EqualTo(Player.X)); // turn rolled back
        });
    }

    [Test]
    public void WinnerDetection_FindsHorizontalFive()
    {
        var b = new FixedArrayBoard();
        for (var x = 0; x < 5; x++)
        {
            b.Move(new BoardPoint(x, 0)); // X
            if (x != 4) b.Move(new BoardPoint(x, 1)); // O (keep turn order)
        }

        Assert.That(b.GetWinner(), Is.EqualTo(Player.X));
    }

    [Test]
    public void ZobristHash_Consistent_AfterMultipleMovesAndUndos()
    {
        var board = new FixedArrayBoard();

        // Keep every hash value as we apply moves
        var hashes = new List<ulong> { board.Hash };

        var moves = new[]
        {
            new BoardPoint(0, 0),
            new BoardPoint(1, 0),
            new BoardPoint(0, 1),
            new BoardPoint(1, 1),
            new BoardPoint(2, 0),
            new BoardPoint(2, 1)
        };

        // Play all moves, recording the hash after each
        foreach (var pt in moves)
        {
            board.Move(pt);
            hashes.Add(board.Hash);
        }

        // Undo them one-by-one and make sure the hash rolls back correctly
        for (var i = moves.Length - 1; i >= 0; --i)
        {
            board.Undo();
            Assert.That(board.Hash, Is.EqualTo(hashes[i]),
                $"Hash mismatch after undo #{moves.Length - i}.");
        }
    }

    [Test]
    public void ZobristHash_SamePositionDifferentMoveOrders_SameHash()
    {
        // six-ply sequences, board ends up identical
        var seq1 = new[]
        {
            Pt(0, 0), Pt(0, 1), // X, O
            Pt(1, 0), Pt(1, 1), // X, O
            Pt(2, 0), Pt(2, 1) // X, O
        };

        var seq2 = new[]
        {
            Pt(0, 0), Pt(0, 1), // X, O
            Pt(2, 0), Pt(1, 1), // X, O
            Pt(1, 0), Pt(2, 1) // X, O
        };

        var h1 = HashAfter(seq1);
        var h2 = HashAfter(seq2);

        Assert.That(h1, Is.EqualTo(h2),
            "Hashes should be identical for equivalent board positions.");
    }

    [Test]
    public void ZobristHash_SamePositionAfterUndos_SameHash()
    {
        // reference position
        var targetHash = HashAfter(
            Pt(0, 0), Pt(1, 0),
            Pt(0, 1), Pt(1, 1));

        // reach the same position but using an extra move + undo
        var b = new FixedArrayBoard();
        b.Move(Pt(0, 0)); // X
        b.Move(Pt(1, 0)); // O
        b.Move(Pt(2, 0)); // X (to be undone)
        b.Undo(); // back to O’s turn, board unchanged
        b.Move(Pt(0, 1)); // X
        b.Move(Pt(1, 1)); // O

        Assert.That(b.Hash, Is.EqualTo(targetHash),
            "Hash must match after alternative play/undo sequence.");
    }

    [Test]
    public void ZobristHash_UndoSequence_MaintainsCorrectHashes()
    {
        var moves = new BoardPoint?[]
        {
            Pt(5, 5), Pt(3, 3), Pt(3, 5), Pt(4, 5), Pt(4, 6),
            null,
            Pt(5, 3),
            null,
            Pt(5, 7),
            null,
            Pt(3, 6),
            null,
            Pt(3, 7),
            null,
            Pt(4, 3),
            null,
            Pt(4, 4),
            null,
            Pt(5, 4),
            null,
            Pt(5, 6),
            null,
            Pt(1, 3),
            null, null,
            Pt(6, 5), Pt(5, 3),
            null, null,
            Pt(2, 5), Pt(5, 3),
            null, null,
            Pt(5, 3), Pt(2, 5), Pt(4, 5), Pt(6, 5),
            null, null
        };

        var b = new FixedArrayBoard();
        var hashes = new ulong[moves.Length];
        var step = -1;

        foreach (var move in moves)
        {
            if (move.HasValue)
            {
                step++;
                b.Move(move.Value);
            }
            else
            {
                step--;
                b.Undo();

                Assert.That(b.Hash, Is.EqualTo(hashes[step]),
                    $"Hash mismatch after undo #{step + 1}.");
            }

            hashes[step] = b.Hash;
        }

        Console.WriteLine(b);
        Console.WriteLine("final hash: " + b.Hash);
    }
}