using System.Diagnostics;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class SearchThread<TBoard, TEval>(
    int threadId,
    TBoard root,
    Player side,
    SearchParameters parameters,
    TEval eval,
    TranspositionTable tt)
    where TBoard : IAiScannableBoard<TBoard>
    where TEval : IIncrementalEvaluator<TBoard>
{
    public Move? BestMove { get; private set; }
    public double BestScore { get; private set; }
    public SearchStatistics Statistics { get; } = new();

    private CancellationToken _cancellationToken;

    public void RunSearch(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        BestMove = null;
        BestScore = double.NegativeInfinity;

        var startDepth = 1;
        if (threadId > 0)
        {
            // Helper threads start at slightly different depths for diversity
            startDepth = 1 + (threadId % 3);
        }

        for (var depth = startDepth;
             depth <= parameters.MaxDepth && !_cancellationToken.IsCancellationRequested;
             depth++)
        {
            var iterSw = Stopwatch.StartNew();
            var ctx = new SearchContext<TBoard, TEval>(root, side, parameters, eval, tt, _cancellationToken);

            // Copy statistics from previous iteration
            ctx.Stats.Nodes = Statistics.Nodes;
            ctx.Stats.SelDepthReached = Statistics.SelDepthReached;

            var rootSearcher = new RootSearcher<TBoard, TEval>(ctx, depth);
            var move = rootSearcher.Search(out var score);

            if (_cancellationToken.IsCancellationRequested)
                break;

            if (move != null)
            {
                BestMove = move;
                BestScore = score;

                Statistics.Nodes = ctx.Stats.Nodes;
                Statistics.DepthReached = depth;
                Statistics.LastIterMs = iterSw.Elapsed.TotalMilliseconds;
                Statistics.SelDepthReached = ctx.Stats.SelDepthReached;
            }

            // Early stop if winning score
            if (score >= BoardEvaluation.SufficientWinScore)
                break;
        }
    }
}