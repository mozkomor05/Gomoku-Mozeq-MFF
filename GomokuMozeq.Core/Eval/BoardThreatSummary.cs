using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

internal sealed class BoardThreatSummary
{
    private ThreatSet[] Sets { get; } = { new(), new() };

    // -1 => 1 a 0 => 0
    public ref ThreatSet this[Player p] => ref Sets[(p.Sign() + 1) / 2];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Evaluate()
    {
        if (this[Player.X].Has(ThreatType.Five)) return BoardEvaluation.WinScore;
        if (this[Player.O].Has(ThreatType.Five)) return -BoardEvaluation.WinScore;

        return this[Player.X].Score - this[Player.O].Score;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public BoardThreatSummary Clone()
    {
        var c = new BoardThreatSummary();
        Sets.CopyTo(c.Sets, 0);
        return c;
    }
}