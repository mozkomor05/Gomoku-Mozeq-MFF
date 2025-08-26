using System.Runtime.InteropServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal record struct TTEntry(ulong Hash, double Score, Move? Move, int Depth, TTEntryType Flag);