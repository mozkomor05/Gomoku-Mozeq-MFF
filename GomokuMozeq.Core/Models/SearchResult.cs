namespace GomokuMozeq.Core.Models;

public sealed record SearchResult(Move? Best, SearchStatistics Stats);

public sealed record SearchProgress(
    int DepthReached,
    int SelDepthReached,
    double IterTimeMs,
    long Nodes,
    Move? CurrentBest);