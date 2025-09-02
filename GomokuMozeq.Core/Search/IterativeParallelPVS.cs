using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using System.Diagnostics;
using System.Threading;

namespace GomokuMozeq.Core.Search;

public sealed class IterativeParallelPvs<TBoard>(IIncrementalEvaluator<TBoard> eval)
    : IAiEngine<TBoard> where TBoard : IAiScannableBoard<TBoard>
{
    private const int TtSizeMb = 256;
    private readonly TranspositionTable _tt = new(TtSizeMb);
    private readonly Random _random = new();

    public async Task<SearchResult> FindBestMoveAsync(
        TBoard root,
        Player side,
        SearchParameters parameters,
        IProgress<SearchProgress>? progress = null,
        CancellationToken token = default)
    {
        return await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();

                var openingMove = GetOpeningMove(root, side);
                if (openingMove != null)
                {
                    return new SearchResult(openingMove, new SearchStatistics());
                }

                using var timeoutCts = new CancellationTokenSource(parameters.TimeLimit);
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, timeoutCts.Token);

                var ctx = new SearchContext<TBoard>(root, side, parameters, eval, _tt, linkedCts.Token);

                Move? lastCompletedBest = null;
                var totalSw = Stopwatch.StartNew();

                for (var depth = 1; depth <= parameters.MaxDepth && !timeoutCts.IsCancellationRequested; depth++)
                {
                    var iterSw = Stopwatch.StartNew();
                    var rootSearcher = new RootSearcher<TBoard>(ctx, depth);

                    var mv = rootSearcher.Search(out var bestScore);
                    token.ThrowIfCancellationRequested();

                    if (mv != null)
                    {
                        lastCompletedBest = mv;

                        ctx.Stats.DepthReached = depth;
                        ctx.Stats.LastIterMs = iterSw.Elapsed.TotalMilliseconds;
                    }

                    progress?.Report(new SearchProgress(depth,
                        ctx.Stats.SelDepthReached,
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

    public void OnMoveApplied(TBoard board, Move move)
    {
        eval.OnMoveApplied(board, move);
    }

    public void OnMoveUndone(TBoard board, Move move)
    {
        eval.OnMoveUndone(board, move);
    }

    public void OnReset(TBoard board)
    {
        eval.OnReset(board);
    }

    private Move? GetOpeningMove(TBoard board, Player side)
    {
        if (board.Ply == 0)
        {
            return new Move(new BoardPoint(0, 0), side);
        }

        if (board.Ply == 1)
        {
            var lastMove = board.LastMove;
            if (lastMove == null) return null;

            var center = lastMove.Value.Point;
            var diagonalMoves = new[]
            {
                new BoardPoint(center.X - 1, center.Y - 1),
                new BoardPoint(center.X + 1, center.Y - 1),
                new BoardPoint(center.X - 1, center.Y + 1),
                new BoardPoint(center.X + 1, center.Y + 1)
            };

            var chosenPoint = diagonalMoves[_random.Next(diagonalMoves.Length)];
            return new Move(chosenPoint, side);
        }

        return null;
    }
}