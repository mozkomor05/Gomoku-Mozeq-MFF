using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

public sealed class IterativeParallelPvs : IAiEngine
{
    public Player Side { get; set; }

    public IterativeParallelPvs(Player side, IIncrementalEvaluator eval, SearchParameters? parameters = null)
    {
        if (side == Player.None)
            throw new ArgumentException("Side cannot be None", nameof(side));

        Side = side;
        _eval = eval;
        _par = parameters ?? new();
        _tt = new TranspositionTable(_par.TtSizeMb);
    }

    private readonly IIncrementalEvaluator _eval;
    private readonly SearchParameters _par;
    private readonly TranspositionTable _tt;

    public async Task<SearchResult> FindBestMoveAsync(BoardState root, TimeSpan? timeLimit = null,
        IProgress<SearchProgress>? progress = null, CancellationToken token = default)
    {
        // run the heavy search on a pool thread
        return await Task.Run(() =>
        {
            if (root.Ply == 0)
            {
                return new SearchResult(new Move(new BoardPoint(0, 0), Side), new SearchStatistics());
            }
            
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);

            if (timeLimit.HasValue) cts.CancelAfter(timeLimit.Value);

            var ctx = new SearchContext(root, Side, _par, _eval, _tt, cts.Token);

            Move? best = null;
            var totalSw = System.Diagnostics.Stopwatch.StartNew();

            for (var depth = 1; depth <= _par.MaxDepth && !cts.IsCancellationRequested; depth++)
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
        _eval.OnMoveApplied(newState, made);
    }
}