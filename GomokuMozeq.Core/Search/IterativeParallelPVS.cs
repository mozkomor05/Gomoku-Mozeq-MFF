using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

public sealed class IterativeParallelPvs(IIncrementalEvaluator eval) : IAiEngine
{
    private const int TtSizeMb = 256;

    private readonly TranspositionTable _tt = new(TtSizeMb);

    public async Task<SearchResult> FindBestMoveAsync(BoardState root,
        Player side, SearchParameters parameters,
        IProgress<SearchProgress>? progress = null, CancellationToken token = default)
    {
        return await Task.Run(() =>
        {
            if (root.Ply == 0)
            {
                return new SearchResult(new Move(new BoardPoint(0, 0), side), new SearchStatistics());
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
            cts.CancelAfter(parameters.TimeLimit);

            var ctx = new SearchContext(root, side, parameters, eval, _tt, cts.Token);

            Move? best = null;
            var totalSw = System.Diagnostics.Stopwatch.StartNew();

            for (var depth = 1; depth <= parameters.MaxDepth && !cts.IsCancellationRequested; depth++)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();

                var rootSearcher = new RootSearcher(ctx, depth);
                best = rootSearcher.Search(out var bestScore);

                ctx.Stats.DepthReached = depth;
                ctx.Stats.LastIterMs = sw.Elapsed.TotalMilliseconds;
                ctx.Stats.TotalTimeMs = totalSw.Elapsed.TotalMilliseconds;

                progress?.Report(new SearchProgress(depth,
                    ctx.Stats.LastIterMs,
                    ctx.Stats.Nodes,
                    best));

                if (bestScore >= BoardEvaluation.SufficientWinScore)
                    break;
            }

            ctx.Stats.TotalTimeMs = totalSw.Elapsed.TotalMilliseconds;
            return new SearchResult(best, ctx.Stats);
        }, token).ConfigureAwait(false); // free UI thread
    }

    public void OnMoveApplied(BoardState newState, Move made)
    {
        eval.OnMoveApplied(newState, made);
    }
}