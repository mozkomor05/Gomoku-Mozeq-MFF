namespace GomokuMozeq.Core.Search;

public sealed class SearchParameters
{
    public int MaxDepth { get; init; } = 5;
    public int Breadth { get; init; } = 10;
    public int QuiescenceDepth { get; init; } = 15;
    public int MaxThreads { get; init; } = Environment.ProcessorCount;
    public int TtSizeMb { get; init; } = 256;
}