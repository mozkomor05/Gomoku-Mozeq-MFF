using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class TranspositionTable
{
    private readonly TTEntry[] _slots;
    private readonly int _mask;

    public TranspositionTable(int mb = 64)
    {
        var size = 1;
        unsafe
        {
            while (size * sizeof(TTEntry) < mb * 1024 * 1024) size <<= 1;
        }

        _slots = new TTEntry[size];
        _mask = size - 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ref TTEntry Locate(ulong hash) => ref _slots[(int)hash & _mask];

    public bool TryGet(ulong h, out TTEntry e)
    {
        e = Locate(h);
        return e.Hash == h;
    }

    public void Store(ulong h, int depth, double score, TTEntryType flag, Move best)
    {
        ref var slot = ref Locate(h);
        // overwrite only if deeper or empty
        if (slot.Hash == h && depth < slot.Depth) return;

        slot.Hash = h;
        slot.Depth = depth;
        slot.Score = score;
        slot.Flag = flag;
        slot.Move = best;
    }
}