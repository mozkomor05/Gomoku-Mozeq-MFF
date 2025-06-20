using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Hashing;

public static class Zobrist
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong HashPiece(long packed, Player player)
    {
        unchecked
        {
            // pack everything into an unsigned 64-bit seed
            var seed = (ulong)packed + (byte)((sbyte)player + 1) * 0x9E3779B9;
            return SplitMix64(seed);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ulong Merge(ulong current, long packed, Player player) =>
        current ^ HashPiece(packed, player);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong SplitMix64(ulong z)
    {
        unchecked
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}