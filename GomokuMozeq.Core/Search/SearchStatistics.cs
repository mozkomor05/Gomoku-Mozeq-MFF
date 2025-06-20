namespace GomokuMozeq.Core.Search;

public sealed class SearchStatistics
{
    public long Nodes { get; internal set; }
    public int DepthReached { get; internal set; }
    public double LastIterMs { get; internal set; }
}