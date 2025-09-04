using System.Runtime.InteropServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct TTEntry
{
    public ulong Hash;
    public int Depth;
    public double Score;
    public TTEntryType Flag;
    public Move Move;
}