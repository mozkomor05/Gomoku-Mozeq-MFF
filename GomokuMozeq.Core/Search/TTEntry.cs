using System.Runtime.InteropServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

[StructLayout(LayoutKind.Auto)]
internal record struct TTEntry(ulong Hash, double Score, Move? Move, int Depth, TTEntryType Flag);