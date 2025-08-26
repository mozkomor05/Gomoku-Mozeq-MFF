namespace GomokuMozeq.Core.Search;

public sealed class SearchParameters
{
    public int MaxDepth { get; init; } = 7;
    public int Breadth { get; init; } = 10;
    public int QuiescenceDepth { get; init; } = 0;
    public int MaxThreads { get; init; } = 1;
    public int TtSizeMb { get; init; } = 256;
}