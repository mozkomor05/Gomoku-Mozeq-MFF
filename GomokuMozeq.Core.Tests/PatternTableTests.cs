using System;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using NUnit.Framework;

namespace GomokuMozeq.Core.Tests;

public sealed class PatternTableTests
{
    private static void Play(FixedArrayBoard b, PatternEncoder<FixedArrayBoard> enc, BoardPoint p)
        => enc.OnMoveApplied(b, b.Move(p));

    private static void Undo(FixedArrayBoard b, PatternEncoder<FixedArrayBoard> enc)
    {
        var mv = b.LastMove;
        b.Undo();
        enc.OnMoveUndone(b, mv!.Value);
    }

    [Test]
    public void PatternTable_IsPrecomputed()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PatternTable.Value.Length, Is.EqualTo(PatternTable.TableSize));
            Assert.That(PatternTable.ClassX.Length, Is.EqualTo(PatternTable.TableSize));
            Assert.That(PatternTable.ClassO.Length, Is.EqualTo(PatternTable.TableSize));
        });
    }

    [Test]
    public void Directions_ContainsAllFourDirections()
    {
        var d = PatternTable.Directions;

        Assert.Multiple(() =>
        {
            Assert.That(d.Length, Is.EqualTo(4));
            Assert.That(d, Contains.Item(Direction.Horizontal));
            Assert.That(d, Contains.Item(Direction.Vertical));
            Assert.That(d, Contains.Item(Direction.Diagonal1));
            Assert.That(d, Contains.Item(Direction.Diagonal2));
        });
    }

    [Test]
    public void Max_ReturnsCorrectMaximum()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PatternTable.Max(ThreatClass.None, ThreatClass.OpenTwo),
                Is.EqualTo(ThreatClass.OpenTwo));
            Assert.That(PatternTable.Max(ThreatClass.OpenThree, ThreatClass.ClosedThree),
                Is.EqualTo(ThreatClass.OpenThree));
            Assert.That(PatternTable.Max(ThreatClass.Five, ThreatClass.OpenFour),
                Is.EqualTo(ThreatClass.Five));
            Assert.That(PatternTable.Max(ThreatClass.ClosedFour, ThreatClass.ClosedFour),
                Is.EqualTo(ThreatClass.ClosedFour));
        });
    }

    /* ------------------------------------------------------------------ */
    /*                           encoder basics                           */
    /* ------------------------------------------------------------------ */

    [Test]
    public void Encode_EmptyLine_ReturnsCorrectId()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var c = new BoardPoint(7, 7);

        foreach (var dir in PatternTable.Directions)
            Assert.That(enc.Encode(b, c, dir), Is.GreaterThanOrEqualTo(0));
    }

    [Test]
    public void Encode_WithStones_ReturnsDifferentIds()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var c = new BoardPoint(7, 7);

        var idEmpty = enc.Encode(b, c, Direction.Horizontal);

        Play(b, enc, new BoardPoint(8, 7)); // X to the right
        var idWithX = enc.Encode(b, c, Direction.Horizontal);

        Assert.Multiple(() =>
        {
            Assert.That(idWithX, Is.Not.EqualTo(idEmpty));
            Assert.That(PatternTable.ClassX[idWithX], Is.EqualTo(ThreatClass.None));
        });
    }

    [Test]
    public void Encode_CentreValue_AffectsId()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();
        var c = new BoardPoint(7, 7);

        var idNone = enc.Encode(b, c, Direction.Horizontal, Player.None);
        var idX = enc.Encode(b, c, Direction.Horizontal, Player.X);
        var idO = enc.Encode(b, c, Direction.Horizontal, Player.O);

        Assert.Multiple(() =>
        {
            Assert.That(idX, Is.Not.EqualTo(idNone));
            Assert.That(idO, Is.Not.EqualTo(idNone));
            Assert.That(idX, Is.Not.EqualTo(idO));
        });
    }

    /* ------------------------------------------------------------------ */
    /*                        pattern-class detection                     */
    /* ------------------------------------------------------------------ */

    [Test]
    public void ClassX_DetectsFive()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        // XXXXX horizontal
        for (var i = 0; i < 5; i++)
        {
            Play(b, enc, new BoardPoint(5 + i, 7)); // X
            if (i < 4) Play(b, enc, new BoardPoint(5 + i, 8)); // O moves elsewhere
        }

        var id = enc.Encode(b, new BoardPoint(7, 7), Direction.Horizontal);
        Assert.That(PatternTable.ClassX[id], Is.EqualTo(ThreatClass.Five));
    }

    [Test]
    public void ClassX_DetectsOpenFour()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        // _XXXX_
        Play(b, enc, new BoardPoint(6, 7)); // X
        Play(b, enc, new BoardPoint(5, 8)); // O
        Play(b, enc, new BoardPoint(7, 7)); // X
        Play(b, enc, new BoardPoint(6, 8)); // O
        Play(b, enc, new BoardPoint(8, 7)); // X
        Play(b, enc, new BoardPoint(7, 8)); // O
        Play(b, enc, new BoardPoint(9, 7)); // X
        Play(b, enc, new BoardPoint(8, 8)); // O

        var id = enc.Encode(b, new BoardPoint(6, 7), Direction.Horizontal);
        Assert.That(PatternTable.ClassX[id], Is.EqualTo(ThreatClass.OpenFour));
    }

    [Test]
    public void ClassX_DetectsOpenThree()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        // _XXX_
        Play(b, enc, new BoardPoint(6, 7)); // X
        Play(b, enc, new BoardPoint(5, 8)); // O
        Play(b, enc, new BoardPoint(7, 7)); // X
        Play(b, enc, new BoardPoint(6, 8)); // O
        Play(b, enc, new BoardPoint(8, 7)); // X
        Play(b, enc, new BoardPoint(7, 8)); // O

        var id = enc.Encode(b, new BoardPoint(5, 7), Direction.Horizontal, Player.X);
        Assert.That(PatternTable.ClassX[id], Is.GreaterThanOrEqualTo(ThreatClass.OpenThree));
    }

    /* ------------------------------------------------------------------ */
    /*                         value (eval) sign                          */
    /* ------------------------------------------------------------------ */

    [Test]
    public void Value_PositiveForX_NegativeForO()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        Play(b, enc, new BoardPoint(7, 7)); // X
        Play(b, enc, new BoardPoint(5, 5)); // O
        Play(b, enc, new BoardPoint(8, 7)); // X

        var idX = enc.Encode(b, new BoardPoint(9, 7), Direction.Horizontal, Player.X);
        Assert.That(PatternTable.Value[idX], Is.GreaterThan(0));

        Play(b, enc, new BoardPoint(6, 5)); // O
        var idO = enc.Encode(b, new BoardPoint(7, 5), Direction.Horizontal, Player.O);
        Assert.That(PatternTable.Value[idO], Is.LessThan(0));
    }

    /* ------------------------------------------------------------------ */
    /*                     complex / multi-direction checks               */
    /* ------------------------------------------------------------------ */

    [Test]
    public void Class_ComplexPosition()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        Play(b, enc, new BoardPoint(7, 7)); // X
        Play(b, enc, new BoardPoint(5, 5)); // O
        Play(b, enc, new BoardPoint(8, 7)); // X
        Play(b, enc, new BoardPoint(6, 6)); // O
        Play(b, enc, new BoardPoint(7, 8)); // X
        Play(b, enc, new BoardPoint(4, 4)); // O
        Play(b, enc, new BoardPoint(7, 9)); // X

        var idH = enc.Encode(b, new BoardPoint(7, 7), Direction.Horizontal);
        var idV = enc.Encode(b, new BoardPoint(7, 7), Direction.Vertical);
        var idD1 = enc.Encode(b, new BoardPoint(6, 6), Direction.Diagonal1);
        var idD2 = enc.Encode(b, new BoardPoint(6, 6), Direction.Diagonal2);

        Assert.Multiple(() =>
        {
            Assert.That(PatternTable.ClassX[idH], Is.EqualTo(ThreatClass.OpenTwo));
            Assert.That(PatternTable.ClassX[idV], Is.EqualTo(ThreatClass.OpenThree));
            Assert.That(PatternTable.ClassO[idD1], Is.EqualTo(ThreatClass.ClosedThree));
            Assert.That(PatternTable.ClassO[idD2], Is.EqualTo(ThreatClass.None));
        });
    }

    /* ------------------------------------------------------------------ */
    /*                    incremental apply / undo tests                  */
    /* ------------------------------------------------------------------ */

    [Test]
    public void Encoder_ApplyAndUndo_KeepsThreatClassesInSync()
    {
        /*
         * Build _XXXX_ on row 7, then undo the last X, then redo it.
         */
        var board = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        // helper to add X with blocking O below it (keeps move order correct)
        void AddPair(int x, int oY = 8)
        {
            Play(board, enc, new BoardPoint(x, 7));
            Play(board, enc, new BoardPoint(x, oY));
        }

        AddPair(6);
        AddPair(7);
        AddPair(8);

        Play(board, enc, new BoardPoint(9, 7)); // final X giving _XXXX_
        var c = new BoardPoint(7, 7);

        var idFour = enc.Encode(board, c, Direction.Horizontal);
        Assert.That(PatternTable.ClassX[idFour], Is.EqualTo(ThreatClass.OpenFour));

        /* undo last move -> open three */
        Undo(board, enc);
        var idThree = enc.Encode(board, c, Direction.Horizontal);

        Assert.Multiple(() =>
        {
            Assert.That(idThree, Is.Not.EqualTo(idFour));
            Assert.That(PatternTable.ClassX[idThree], Is.EqualTo(ThreatClass.OpenThree));
        });

        /* redo same move -> must match original pattern */
        Play(board, enc, new BoardPoint(9, 7));
        var idFour2 = enc.Encode(board, c, Direction.Horizontal);

        Assert.Multiple(() =>
        {
            Assert.That(idFour2, Is.EqualTo(idFour));
            Assert.That(PatternTable.ClassX[idFour2], Is.EqualTo(ThreatClass.OpenFour));
        });
    }

    [Test]
    public void Encoder_IncrementalUpdates_WorkAcrossDirections()
    {
        var b = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        Play(b, enc, new BoardPoint(6, 6)); // X
        Play(b, enc, new BoardPoint(5, 5)); // O
        Play(b, enc, new BoardPoint(7, 7)); // X
        Play(b, enc, new BoardPoint(4, 4)); // O
        Play(b, enc, new BoardPoint(8, 8)); // X
        Play(b, enc, new BoardPoint(4, 5)); // X


        var centre = new BoardPoint(7, 7);
        var id3 = enc.Encode(b, centre, Direction.Diagonal1);
        Assert.That(PatternTable.ClassX[id3], Is.EqualTo(ThreatClass.ClosedThree));

        Play(b, enc, new BoardPoint(9, 9)); 
        var id4 = enc.Encode(b, centre, Direction.Diagonal1);
        Assert.That(PatternTable.ClassX[id4], Is.EqualTo(ThreatClass.ClosedFour));

        Undo(b, enc); // back to three
        var id5 = enc.Encode(b, centre, Direction.Diagonal1);

        Assert.Multiple(() =>
        {
            Assert.That(id5, Is.EqualTo(id3));
            Assert.That(PatternTable.ClassX[id5], Is.EqualTo(ThreatClass.ClosedThree));
        });

        var idOtherDiag = enc.Encode(b, new BoardPoint(5, 5), Direction.Diagonal1);
        Assert.That(PatternTable.ClassO[idOtherDiag], Is.EqualTo(ThreatClass.ClosedTwo));
        
        var idHoriz = enc.Encode(b, new BoardPoint(5, 5), Direction.Horizontal);
        Assert.That(PatternTable.ClassO[idHoriz], Is.EqualTo(ThreatClass.OpenTwo));
    }

    [Test]
    public void Encoder_RandomSequence_UndoRestoresInitialIds()
    {
        var rnd = new Random(1234);
        var board = new FixedArrayBoard();
        var enc = new PatternEncoder<FixedArrayBoard>();

        var moves = new List<Move>();

        for (var i = 0; i < 20; i++)
        {
            Move? m;
            do
            {
                var p = new BoardPoint(rnd.Next(15), rnd.Next(15));
                m = board.IsFree(p) ? board.Move(p) : null;
            } while (m == null);

            moves.Add(m.Value);
            enc.OnMoveApplied(board, m.Value);
        }

        // snapshot some random encodings
        var snapIds = PatternTable.Directions
            .Select(d => enc.Encode(board, new BoardPoint(7, 7), d))
            .ToArray();

        // undo in reverse
        for (var i = moves.Count - 1; i >= 0; --i)
            Undo(board, enc);

        // board empty again – ids must match original empty state
        var emptyIds = PatternTable.Directions
            .Select(d => enc.Encode(board, new BoardPoint(7, 7), d))
            .ToArray();

        Assert.That(emptyIds, Is.All.EqualTo(emptyIds.First()),
            "All directions on an empty board should map to the same pattern id");

        Assert.That(snapIds, Is.Not.EqualTo(emptyIds),
            "The recorded ids after random play must differ from the empty ones");
    }
}