using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class MoveGenerator
{
    private enum Bucket : byte
    {
        Win,
        BlockWin,
        Open4,
        BlockOpen4,
        DoubleThreat,
        BlockDoubleThreat,
        Tactical,
        Quiet
    }

    private static readonly Bucket[] BucketOrder =
    {
        Bucket.Win, Bucket.BlockWin, Bucket.Open4, Bucket.BlockOpen4,
        Bucket.DoubleThreat, Bucket.BlockDoubleThreat, Bucket.Tactical, Bucket.Quiet
    };

    private static readonly int BucketCount = BucketOrder.Length;
    private static readonly int ForcingBucketCount = BucketCount - 1; // Exclude Quiet

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateMoves(IAiScannableBoard board, Player side, Move? hashMove, Span<Move> dst, int maxMoves)
    {
        Span<int> head = stackalloc int[BucketCount];
        Span<Move> store = stackalloc Move[BucketCount * maxMoves];

        Span<BoardPoint> vis = stackalloc BoardPoint[256];
        var nVis = board.GenerateVisibleMoves(vis);

        for (var i = 0; i < nVis; ++i)
        {
            var pt = vis[i];

            if (hashMove.HasValue && pt == hashMove.Value.Point)
                continue;

            var bk = (byte)Classify(board, pt, side);

            if (head[bk] == maxMoves)
                continue;

            var pos = bk * maxMoves + head[bk];
            store[pos] = new Move(pt, side);
            head[bk]++;
        }

        var n = 0;

        if (hashMove.HasValue && board.IsFree(hashMove.Value.Point) && n < maxMoves)
            dst[n++] = hashMove.Value with { Player = side };

        foreach (var b in BucketOrder)
        {
            n += CopyBucket(b, head, store, dst, n, maxMoves);
            if (n == maxMoves) break;
        }

        return n;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateForcingMoves(IAiScannableBoard board, Player side, Span<Move> dst, int maxMoves)
    {
        Span<int> head = stackalloc int[ForcingBucketCount];
        Span<Move> store = stackalloc Move[ForcingBucketCount * maxMoves];

        Span<BoardPoint> vis = stackalloc BoardPoint[256];
        var nVis = board.GenerateVisibleMoves(vis);

        for (var i = 0; i < nVis; ++i)
        {
            var pt = vis[i];
            var bk = Classify(board, pt, side);

            if (bk == Bucket.Win)
            {
                dst[0] = new Move(pt, side);
                return 1;
            }

            // Only keep forcing moves, exclude Quiet and Tactical
            if (bk > Bucket.BlockDoubleThreat) continue;

            var bucketIdx = (byte)bk;
            if (head[bucketIdx] < maxMoves)
            {
                var pos = bucketIdx * maxMoves + head[bucketIdx];
                store[pos] = new Move(pt, side);
                head[bucketIdx]++;
            }
        }

        for (var bk = Bucket.BlockWin; bk <= Bucket.BlockDoubleThreat; ++bk)
        {
            var n = CopyBucket(bk, head, store, dst, 0, maxMoves);
            if (n > 0) return n;
        }

        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bucket Classify(IReadOnlyBoardState board, BoardPoint p, Player side)
    {
        var opp = side.Opponent();

        var bestSelf = ThreatClass.None;
        var bestOpp = ThreatClass.None;
        var dangerThreatCntSelf = 0;
        var dangerThreatCntOpp = 0;

        foreach (var (dx, dy) in PatternTable.Directions)
        {
            var id = PatternTable.Encode(board, p, dx, dy, side);
            var threat = PatternTable.ClassByPlayer(side)[id];

            if (threat == ThreatClass.Five) return Bucket.Win;

            if (threat >= ThreatClass.OpenThree)
                dangerThreatCntSelf++;

            bestSelf = PatternTable.Max(bestSelf, threat);

            id = PatternTable.Encode(board, p, dx, dy, opp);
            threat = PatternTable.ClassByPlayer(opp)[id];

            if (threat == ThreatClass.Five) return Bucket.BlockWin;

            if (threat >= ThreatClass.OpenThree)
                dangerThreatCntOpp++;

            bestOpp = PatternTable.Max(bestOpp, threat);
        }

        if (bestSelf == ThreatClass.OpenFour) return Bucket.Open4;
        if (bestOpp == ThreatClass.OpenFour) return Bucket.BlockOpen4;

        if (dangerThreatCntSelf > 1) return Bucket.DoubleThreat;
        if (dangerThreatCntOpp > 1) return Bucket.BlockDoubleThreat;

        if (bestSelf >= ThreatClass.OpenThree ||
            bestOpp >= ThreatClass.OpenThree) return Bucket.Tactical;

        return Bucket.Quiet;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CopyBucket(Bucket b, Span<int> head, Span<Move> store, Span<Move> dst, int offset, int maxMoves)
    {
        var h = head[(byte)b];

        if (h == 0) return 0;

        var toCopy = Math.Min(h, maxMoves - offset);
        store.Slice((byte)b * maxMoves, toCopy)
            .CopyTo(dst.Slice(offset, toCopy));
        return toCopy;
    }
}