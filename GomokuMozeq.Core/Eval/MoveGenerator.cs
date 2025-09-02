using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class MoveGenerator<T>(PatternEncoder<T> encoder) where T : IAiScannableBoard<T>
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

    private static Bucket[] BucketOrder =
    {
        Bucket.Win, Bucket.BlockWin, Bucket.Open4, Bucket.BlockOpen4,
        Bucket.DoubleThreat, Bucket.BlockDoubleThreat, Bucket.Tactical, Bucket.Quiet
    };

    private static readonly int BucketCount = BucketOrder.Length;
    private static readonly int ForcingBucketCount = BucketCount - 1; // Exclude Quiet
    private const int BufferSize = 256;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateMoves(T board, Player side, Move? hashMove, Span<Move> dst, int maxMoves)
    {
        Span<int> head = stackalloc int[BucketCount];
        Span<int> quietVals = stackalloc int[BufferSize];
        Span<Move> store = stackalloc Move[(BucketCount - 1) * maxMoves + BufferSize];
        Span<BoardPoint> vis = stackalloc BoardPoint[BufferSize];

        var nVis = board.GenerateVisibleMoves(vis);

        for (var i = 0; i < nVis; ++i)
        {
            var pt = vis[i];

            if (hashMove.HasValue && pt == hashMove.Value.Point)
                continue;

            var (bucket, val) = Classify(board, pt, side);
            var bk = (byte)bucket;

            if (bucket != Bucket.Quiet && head[bk] == maxMoves)
                continue;

            var bkPos = head[bk];

            if (bucket == Bucket.Quiet) quietVals[bkPos] = val;

            store[bk * maxMoves + bkPos] = new Move(pt, side);
            head[bk]++;
        }

        var n = 0;

        if (hashMove.HasValue && board.IsFree(hashMove.Value.Point) && n < maxMoves)
            dst[n++] = hashMove.Value with { Player = side };

        foreach (var b in BucketOrder)
        {
            if (b == Bucket.Quiet)
            {
                var start = (byte)b * maxMoves;
                var length = head[(byte)b];
                var items = store.Slice(start, length);

                quietVals[..length].Sort(items, static (x, y) => y.CompareTo(x));
            }

            n += CopyBucket(b, head, store, dst, n, maxMoves);
            if (n == maxMoves) break;
        }

        return n;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateForcingMoves(T board, Player side, Span<Move> dst, int maxMoves)
    {
        Span<int> head = stackalloc int[ForcingBucketCount];
        Span<Move> store = stackalloc Move[ForcingBucketCount * maxMoves];

        Span<BoardPoint> vis = stackalloc BoardPoint[256];
        var nVis = board.GenerateVisibleMoves(vis);

        for (var i = 0; i < nVis; ++i)
        {
            var pt = vis[i];
            var bk = Classify(board, pt, side).Item1;

            if (bk == Bucket.Win)
            {
                dst[0] = new Move(pt, side);
                return 1;
            }

            // Only keep forcing moves, exclude Quiet and Tactical
            if (bk == Bucket.Quiet) continue;

            var bucketIdx = (byte)bk;
            if (head[bucketIdx] < maxMoves)
            {
                var pos = bucketIdx * maxMoves + head[bucketIdx];
                store[pos] = new Move(pt, side);
                head[bucketIdx]++;
            }
        }

        for (var bk = Bucket.BlockWin; bk <= Bucket.Tactical; ++bk)
        {
            var n = CopyBucket(bk, head, store, dst, 0, maxMoves);
            if (n > 0) return n;
        }

        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private (Bucket, int) Classify(T board, BoardPoint p, Player side)
    {
        var opp = side.Opponent();

        var bestSelf = ThreatClass.None;
        var bestOpp = ThreatClass.None;
        var dangerThreatCntSelf = 0;
        var dangerThreatCntOpp = 0;
        var value = 0;

        foreach (var dir in PatternTable.Directions)
        {
            var id = encoder.Encode(board, p, dir, side);
            value += PatternTable.Value[id];
            var threat = PatternTable.ClassByPlayer(side)[id];

            if (threat == ThreatClass.Five) return (Bucket.Win, int.MaxValue);

            if (threat >= ThreatClass.OpenThree)
                dangerThreatCntSelf++;

            bestSelf = PatternTable.Max(bestSelf, threat);

            id = encoder.Encode(board, p, dir, opp);
            value += PatternTable.Value[id];
            threat = PatternTable.ClassByPlayer(opp)[id];

            if (threat == ThreatClass.Five) return (Bucket.BlockWin, int.MaxValue / 2);

            if (threat >= ThreatClass.OpenThree)
                dangerThreatCntOpp++;

            bestOpp = PatternTable.Max(bestOpp, threat);
        }

        if (bestSelf == ThreatClass.OpenFour) return (Bucket.Open4, value);
        if (bestOpp == ThreatClass.OpenFour) return (Bucket.BlockOpen4, value);

        if (dangerThreatCntSelf > 1) return (Bucket.DoubleThreat, value);
        if (dangerThreatCntOpp > 1) return (Bucket.BlockDoubleThreat, value);

        if (bestSelf >= ThreatClass.OpenThree) return (Bucket.Tactical, value);

        return (Bucket.Quiet, value);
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