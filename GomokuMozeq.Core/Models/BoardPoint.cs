using System.Runtime.CompilerServices;

namespace GomokuMozeq.Core.Models;

public readonly record struct BoardPoint(int X, int Y)
{
    public override string ToString() => $"({X},{Y})";

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BoardPoint Add(int dx, int dy, int times = 1) => new(X + times * dx, Y + times * dy);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long Pack() => ((long)X << 32) ^ (uint)Y;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BoardPoint Unpack(long key) => new((int)(key >> 32), (int)key);
}