using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class SearchContext<T>(
    T root,
    Player side,
    SearchParameters par,
    IIncrementalEvaluator<T> eval,
    TranspositionTable tt,
    CancellationToken tok) where T : IAiScannableBoard<T>
{
    public T Root { get; } = root;
    public Player RootSide { get; } = side;
    public SearchParameters Par { get; } = par;
    public IIncrementalEvaluator<T> Eval { get; } = eval;
    public TranspositionTable Tt { get; } = tt;
    public CancellationToken Cancel { get; } = tok;

    public SearchStatistics Stats { get; } = new();
}