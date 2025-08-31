using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class SearchContext(
    IAiScannableBoard root,
    Player side,
    SearchParameters par,
    IIncrementalEvaluator eval,
    TranspositionTable tt,
    CancellationToken tok)
{
    public IAiScannableBoard Root { get; } = root;
    public Player RootSide { get; } = side;
    public SearchParameters Par { get; } = par;
    public IIncrementalEvaluator Eval { get; } = eval;
    public TranspositionTable Tt { get; } = tt;
    public CancellationToken Cancel { get; } = tok;

    public SearchStatistics Stats { get; } = new();
}