namespace GomokuMozeq.Core.Models;

public sealed record SearchResult(Move? Best, SearchStatistics Stats);

public sealed record SearchProgress(int DepthReached, double IterTimeMs, long Nodes, Move? CurrentBest);