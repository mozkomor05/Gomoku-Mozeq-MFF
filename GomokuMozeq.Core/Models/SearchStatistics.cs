namespace GomokuMozeq.Core.Models;

public sealed class SearchStatistics
{
    public long Nodes { get; internal set; }
    public int DepthReached { get; internal set; }
    public int SelDepthReached { get; internal set; }
    public double LastIterMs { get; internal set; }
    public double TotalTimeMs { get; internal set; }
    public long NodesPerSecond => TotalTimeMs > 0 ? (long)(Nodes * 1000 / TotalTimeMs) : 0;
}