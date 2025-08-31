using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using System.Diagnostics;
using System.Threading;

namespace GomokuMozeq.Core.Search;

public sealed class IterativeParallelPvs(IIncrementalEvaluator eval) : IAiEngine
{
    private const int TtSizeMb = 256;
    private readonly TranspositionTable _tt = new(TtSizeMb);

    public async Task<SearchResult> FindBestMoveAsync(
        IAiScannableBoard root,
        Player side,
        SearchParameters parameters,
        IProgress<SearchProgress>? progress = null,
        CancellationToken token = default)
    {
        return await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();

                if (root.Ply == 0)
                {
                    return new SearchResult(new Move(new BoardPoint(0, 0), side), new SearchStatistics());
                }

                using var timeoutCts = new CancellationTokenSource(parameters.TimeLimit);
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, timeoutCts.Token);

                var ctx = new SearchContext(root, side, parameters, eval, _tt, linkedCts.Token);

                Move? lastCompletedBest = null;
                var totalSw = Stopwatch.StartNew();

                for (var depth = 1; depth <= parameters.MaxDepth && !timeoutCts.IsCancellationRequested; depth++)
                {
                    var iterSw = Stopwatch.StartNew();
                    var rootSearcher = new RootSearcher(ctx, depth);

                    var mv = rootSearcher.Search(out var bestScore);
                    token.ThrowIfCancellationRequested();

                    if (mv != null)
                        lastCompletedBest = mv;

                    ctx.Stats.DepthReached = depth;
                    ctx.Stats.LastIterMs = iterSw.Elapsed.TotalMilliseconds;
                    ctx.Stats.TotalTimeMs = totalSw.Elapsed.TotalMilliseconds;

                    progress?.Report(new SearchProgress(depth,
                        ctx.Stats.LastIterMs,
                        ctx.Stats.Nodes,
                        mv));

                    // Early stop if a winning score is already proven
                    if (bestScore >= BoardEvaluation.SufficientWinScore)
                        break;
                }

                token.ThrowIfCancellationRequested();

                ctx.Stats.TotalTimeMs = totalSw.Elapsed.TotalMilliseconds;

                return new SearchResult(lastCompletedBest, ctx.Stats);
            }, token)
            .ConfigureAwait(false); // don’t resume on UI thread
    }

    public void OnMoveApplied(IAiScannableBoard board, Move move)
    {
        eval.OnMoveApplied(board, move);
    }

    public void OnMoveUndone(IAiScannableBoard board, Move move)
    {
        eval.OnMoveUndone(board, move);
    }

    public void OnReset(IAiScannableBoard board)
    {
        eval.OnReset(board);
    }
}