using System.Runtime.CompilerServices;

namespace GomokuMozeq.Core.Eval;

public enum ThreatType : byte
{
    BlockedPokedTwo,
    BlockedTwo,
    PokedTwo,
    OpenTwo,
    BlockedPokedThree,
    BlockedThree,
    OpenThree,
    PokedThree,
    BlockedPokedFour,
    BlockedFour,
    PokedFour,
    OpenFour,
    Five,
    ThreatCount // sentinel
}

public static class ThreatTypeExtension
{
    private static readonly double[] DefaultScores =
    {
        1, 1, 7, 6, 15,
        15, 300, 300, 300,
        300, 200, 1e5, BoardEvaluation.WinScore
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Score(this ThreatType t) => DefaultScores[(int)t];

    // maps length/blocking/poked → ThreatType (fast inline)
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreatType From(int len, bool blocked, bool poked)
        => (len, blocked, poked) switch
        {
            (>= 5, _, false) => ThreatType.Five,
            (>= 5, _, true) => ThreatType.PokedFour,
            (4, true, true) => ThreatType.BlockedPokedFour,
            (4, true, false) => ThreatType.BlockedFour,
            (4, false, true) => ThreatType.PokedFour,
            (4, false, false) => ThreatType.OpenFour,
            (3, true, true) => ThreatType.BlockedPokedThree,
            (3, true, false) => ThreatType.BlockedThree,
            (3, false, true) => ThreatType.PokedThree,
            (3, false, false) => ThreatType.OpenThree,
            (2, true, true) => ThreatType.BlockedPokedTwo,
            (2, true, false) => ThreatType.BlockedTwo,
            (2, false, true) => ThreatType.PokedTwo,
            (2, false, false) => ThreatType.OpenTwo,
            _ => throw new ArgumentOutOfRangeException()
        };
}