using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Eval;

namespace GomokuMozeq.Core.Models;

public readonly record struct Move(BoardPoint Point, Player Player);

public readonly record struct ScoredMove(Move Move, double Score) : IComparable<ScoredMove>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(ScoredMove other) => other.Score.CompareTo(Score);
}

public readonly record struct ThreatMove(Move Move, ThreatSet ThreatSet) : IComparable<ThreatMove>
{
    public double Score => ThreatSet.Score;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(ThreatMove other) => other.Score.CompareTo(Score);
}