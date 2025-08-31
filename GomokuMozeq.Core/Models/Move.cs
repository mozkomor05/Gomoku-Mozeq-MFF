using System.Runtime.CompilerServices;

namespace GomokuMozeq.Core.Models;

public readonly record struct Move(BoardPoint Point, Player Player);

public readonly record struct ScoredMove(Move Move, double Score) : IComparable<ScoredMove>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(ScoredMove other) => other.Score.CompareTo(Score);
}