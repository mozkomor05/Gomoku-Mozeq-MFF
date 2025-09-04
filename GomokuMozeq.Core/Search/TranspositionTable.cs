using System.Runtime.CompilerServices;
using System.Threading;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class TranspositionTable
{
    private readonly TTEntry[] _slots;
    private readonly int _mask;

    public TranspositionTable(int mb = 64)
    {
        var size = 1;
        while (size * Unsafe.SizeOf<TTEntry>() < mb * 1024 * 1024)
            size <<= 1;

        _slots = new TTEntry[size];
        _mask = size - 1;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref TTEntry Locate(ulong hash) => ref _slots[(int)hash & _mask];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGet(ulong h, out TTEntry e)
    {
        ref var slot = ref Locate(h);

        var key = Volatile.Read(ref slot.Hash);
        if (key != h)
        {
            e = default;
            return false;
        }

        e = slot;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Store(ulong h, int depth, double score, TTEntryType flag, Move best)
    {
        ref var slot = ref Locate(h);

        if (Volatile.Read(ref slot.Hash) == h && depth < slot.Depth)
            return;

        slot.Depth = depth;
        slot.Score = score;
        slot.Flag = flag;
        slot.Move = best;

        Volatile.Write(ref slot.Hash, h);
    }
}