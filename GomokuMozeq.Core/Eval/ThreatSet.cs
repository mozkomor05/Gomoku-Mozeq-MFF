using System.Runtime.CompilerServices;

namespace GomokuMozeq.Core.Eval;

/// <summary> Value-type container: counts + running score </summary>
public struct ThreatSet
{
    private unsafe fixed int _counts[(int)ThreatType.ThreatCount];
    private double _score;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(ThreatType t)
    {
        unsafe
        {
            _counts[(int)t]++;
        }

        _score += t.Score();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Remove(ThreatType t)
    {
        unsafe
        {
            _counts[(int)t]--;
        }

        _score -= t.Score();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool Has(ThreatType t)
    {
        unsafe
        {
            return _counts[(int)t] > 0;
        }
    }

    public double Score => _score;

    public readonly bool HasOrBetter(ThreatType threat)
        => _score >= threat.Score();

    public readonly bool HasOrBetter(ThreatType t1, ThreatType t2)
        => _score >= t1.Score() + t2.Score();

    public readonly bool IsWinning()
        => HasOrBetter(ThreatType.OpenThree, ThreatType.OpenThree) ||
           Has(ThreatType.BlockedFour);
}