using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class SearchContext<TBoard, TEval>(
    TBoard root,
    Player side,
    SearchParameters par,
    TEval eval,
    TranspositionTable tt,
    CancellationToken tok)
    where TBoard : IAiScannableBoard<TBoard>
    where TEval : IIncrementalEvaluator<TBoard>
{
    public TBoard Root { get; } = root;
    public Player RootSide { get; } = side;
    public SearchParameters Par { get; } = par;
    public TEval Eval { get; } = eval;
    public TranspositionTable Tt { get; } = tt;
    public CancellationToken Cancel { get; } = tok;

    public SearchStatistics Stats { get; } = new();
}