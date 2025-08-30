using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

internal sealed class MoveGenerator(ThreatAnalyzer threatAnalyzer)
{
    private const double WinningThreatBias = 1e5;
    private const double HashMoveBias = 1e6;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double EvaluateMove(IReadOnlyBoardState board, Move move)
    {
        var tx = threatAnalyzer.GetThreatsAt(board, move.Point, Player.X);
        var to = threatAnalyzer.GetThreatsAt(board, move.Point, Player.O);

        var score = tx.Score + to.Score;
        if (tx.IsWinning()) score += WinningThreatBias;
        if (to.IsWinning()) score += WinningThreatBias;
        return score;
    }

    public IEnumerable<Move> GetSortedMoves(IScanningBoardState board, Player player, Move? hashMove = null)
    {
        // Not using LINQ here to avoid allocations
        Span<BoardPoint> visible = stackalloc BoardPoint[256];
        var n = board.GenerateVisibleMoves(visible);

        var buf = GC.AllocateUninitializedArray<ScoredMove>(n);

        for (var i = 0; i < n; i++)
        {
            var bp = visible[i];
            var mv = new Move(bp, player);
            var k = EvaluateMove(board, mv);
            if (hashMove is not null && mv.Equals(hashMove.Value))
                k += HashMoveBias;

            buf[i] = new(mv, k);
        }

        Array.Sort(buf, 0, n);

        for (var i = 0; i < n; ++i)
            yield return buf[i].Move;
    }

    public IEnumerable<Move> GetKillerMoves(IScanningBoardState board, Player player)
    {
        Span<BoardPoint> visible = stackalloc BoardPoint[256];
        var n = board.GenerateVisibleMoves(visible);

        var pKillers = new List<ThreatMove>(n);
        var oKillers = new List<ThreatMove>(n);

        var opp = player.Opponent();

        for (var i = 0; i < n; i++)
        {
            var pt = visible[i];
            var tP = threatAnalyzer.GetThreatsAt(board, pt, player);
            var tO = threatAnalyzer.GetThreatsAt(board, pt, opp);

            if (tP.IsWinning()) pKillers.Add(new ThreatMove(new Move(pt, player), tP));
            if (tO.IsWinning()) oKillers.Add(new ThreatMove(new Move(pt, player), tO));
        }

        if (pKillers.Count == 0) return EnumerateMoves(oKillers);
        if (oKillers.Count == 0) return EnumerateMoves(pKillers);

        pKillers.Sort();
        oKillers.Sort();

        var bestP = pKillers[0];
        var bestO = oKillers[0];

        if (bestP.ThreatSet.Has(ThreatType.Five))
            return [bestP.Move];

        if (bestO.ThreatSet.Has(ThreatType.Five))
            return [bestO.Move];

        if (bestO.ThreatSet.HasOrBetter(ThreatType.OpenFour))
            return CollectBoth(
                p => p.HasOrBetter(ThreatType.BlockedFour),
                o => o.HasOrBetter(ThreatType.OpenFour));

        if (bestO.ThreatSet.HasOrBetter(ThreatType.BlockedFour, ThreatType.OpenThree))
            return CollectBoth(
                p => p.HasOrBetter(ThreatType.BlockedFour),
                o => o.HasOrBetter(ThreatType.BlockedFour, ThreatType.OpenThree));

        // default: be aggressive
        return EnumerateMoves(pKillers);

        static IEnumerable<Move> EnumerateMoves(IEnumerable<ThreatMove> tms)
        {
            foreach (var tm in tms)
                yield return tm.Move;
        }

        IEnumerable<Move> CollectBoth(Func<ThreatSet, bool> pickP, Func<ThreatSet, bool> pickO)
        {
            foreach (var tm in pKillers)
            {
                if (pickP(tm.ThreatSet))
                    yield return tm.Move;
            }

            foreach (var tm in oKillers)
            {
                if (pickO(tm.ThreatSet))
                    yield return tm.Move;
            }
        }
    }
}