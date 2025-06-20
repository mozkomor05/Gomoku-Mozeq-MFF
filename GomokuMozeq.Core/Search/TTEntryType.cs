namespace GomokuMozeq.Core.Search;

public enum TTEntryType : byte
{
    Exact, // The stored value is the exact evaluation
    LowerBound, // The stored value is a lower bound (alpha)
    UpperBound // The stored value is an upper bound (beta)
}