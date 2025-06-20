using System.Linq;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class ThreatAnalyzerTests
{
    private static void Play(BoardState b, ThreatAnalyzer ta, BoardPoint p)
    {
        var mv = b.Move(p);
        ta.OnMoveApplied(b, mv);
    }

    /* ---------- Board-level summaries -------------------------------- */

    [Test]
    public void SummaryDetectsWin()
    {
        var b = new BoardState();
        var ta = new ThreatAnalyzer();

        for (int x = 0; x < 5; x++)
        {
            Play(b, ta, new(x, 0)); // X
            if (x != 4) Play(b, ta, new(x, 1)); // O
        }

        var sum = ta.GetSummary(b);

        Assert.Multiple(() =>
        {
            Assert.That(sum[Player.X].Has(ThreatType.Five));
            Assert.That(sum[Player.O].Has(ThreatType.Five), Is.False);
            Assert.That(sum.Evaluate(), Is.GreaterThanOrEqualTo(BoardEvaluation.WinScore * 0.9));
        });
    }

    [Test]
    public void SummaryDetectsOpenFour()
    {
        var b = new BoardState();
        var ta = new ThreatAnalyzer();

        for (var x = 0; x < 4; x++)
        {
            Play(b, ta, new(x, 0)); // X
            Play(b, ta, new(x, 1)); // O
        }

        var sum = ta.GetSummary(b);

        Assert.Multiple(() =>
        {
            Assert.That(sum[Player.X].Has(ThreatType.OpenFour));
            Assert.That(sum[Player.X].Has(ThreatType.Five), Is.False);
            Assert.That(sum.Evaluate(), Is.Zero);
        });
    }

    /* ---------- Per-cell threat scan --------------------------------- */

    [Test]
    public void GetThreatsAt_FindsWinningPlacement()
    {
        var b = new BoardState();
        var ta = new ThreatAnalyzer();

        for (var x = 0; x < 4; x++)
        {
            Play(b, ta, new(x, 0)); // X
            Play(b, ta, new(x, 1)); // O
        }

        Console.WriteLine(b);

        var winPt = new BoardPoint(4, 0);

        var tsX = ta.GetThreatsAt(b, winPt, Player.X);
        var tsO = ta.GetThreatsAt(b, winPt, Player.O);

        Assert.Multiple(() =>
        {
            Assert.That(tsX.Has(ThreatType.Five));
            Assert.That(tsX.IsWinning());
            Assert.That(tsO.Has(ThreatType.Five), Is.False);
        });
    }

    /* ---------- ThreatSet helpers ------------------------------------ */

    [Test]
    public void ThreatSet_HasOrBetter_WorksCorrectly()
    {
        var ts = new ThreatSet();
        ts.Add(ThreatType.OpenFour); // score = 1e5

        Assert.Multiple(() =>
        {
            Assert.That(ts.HasOrBetter(ThreatType.OpenFour));
            Assert.That(ts.HasOrBetter(ThreatType.BlockedFour)); // lower score
            Assert.That(ts.HasOrBetter(ThreatType.Five), Is.False); // higher score
            Assert.That(ts.HasOrBetter(ThreatType.BlockedTwo, ThreatType.BlockedThree)); // sum < 1e5
        });
    }
}