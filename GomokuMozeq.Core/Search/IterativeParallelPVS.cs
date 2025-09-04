using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using System.Diagnostics;

namespace GomokuMozeq.Core.Search;

public sealed class IterativeParallelPvs<TBoard, TEval>(TEval eval) : IAiEngine<TBoard>
    where TBoard : IAiScannableBoard<TBoard>
    where TEval : IParallelEvaluator<TEval, TBoard>, IIncrementalEvaluator<TBoard>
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

                var threadCount = Math.Max(1, Math.Min(parameters.MaxThreads, Environment.ProcessorCount));

                return RunParallelSearch(root, side, parameters, linkedCts.Token, progress, threadCount);
            }, token)
            .ConfigureAwait(false); // don't resume on UI thread
    }

    private SearchResult RunParallelSearch(
        TBoard root,
        Player side,
        SearchParameters parameters,
        CancellationToken cancellationToken,
        IProgress<SearchProgress>? progress,
        int threadCount)
    {
        var totalSw = Stopwatch.StartNew();
        var threads = new SearchThread<TBoard, TEval>[threadCount];
        var tasks = new Task[threadCount];

        for (var i = 0; i < threadCount; i++)
        {
            var threadEval = i == 0 ? eval : eval.Clone();
            threads[i] = new SearchThread<TBoard, TEval>(i, root, side, parameters, threadEval, _tt);
        }

        if (progress != null)
        {
            Task.Run(async () =>
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(100, cancellationToken);

                    var mainThread = threads[0];
                    if (mainThread.BestMove != null)
                    {
                        progress.Report(new SearchProgress(
                            mainThread.Statistics.DepthReached,
                            mainThread.Statistics.SelDepthReached,
                            mainThread.Statistics.LastIterMs,
                            mainThread.Statistics.Nodes,
                            mainThread.BestMove));
                    }
                }
            }, cancellationToken);
        }

        // Start helper threads in background
        for (var i = 1; i < threadCount; i++)
        {
            var thread = threads[i];
            tasks[i] = Task.Run(() => thread.RunSearch(cancellationToken), cancellationToken);
        }

        // Main thread search
        threads[0].RunSearch(cancellationToken);
        tasks[0] = Task.CompletedTask;

        // Wait for all threads to complete or be cancelled
        try
        {
            Task.WaitAll(tasks, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }

        var validThreads = threads.Where(t => t.BestMove != null).ToList();

        if (validThreads.Count == 0)
            return new SearchResult(null, new SearchStatistics());

        var minScore = validThreads.Min(t => t.BestScore);
        var maxScore = validThreads.Max(t => t.BestScore);
        var scoreMargin = (maxScore - minScore) * 0.1; // 10% margin for voting

        var moveVotes = new Dictionary<Move, int>();
        var moveDepths = new Dictionary<Move, int>();
        var moveScores = new Dictionary<Move, double>();

        foreach (var thread in validThreads)
        {
            var move = thread.BestMove!.Value;
            var score = thread.BestScore;
            var depth = thread.Statistics.DepthReached;

            if (score >= maxScore - scoreMargin)
            {
                if (moveVotes.TryAdd(move, 0))
                {
                    moveDepths[move] = 0;
                    moveScores[move] = double.NegativeInfinity;
                }

                moveVotes[move]++;
                moveDepths[move] = Math.Max(moveDepths[move], depth);
                moveScores[move] = Math.Max(moveScores[move], score);
            }
        }

        var winner = moveVotes
            .OrderByDescending(kv => kv.Value)
            .ThenByDescending(kv => moveDepths[kv.Key])
            .ThenByDescending(kv => moveScores[kv.Key])
            .First()
            .Key;

        // Aggregate statistics
        var combinedStats = new SearchStatistics();
        foreach (var thread in threads)
        {
            combinedStats.Nodes += thread.Statistics.Nodes;
            combinedStats.DepthReached = Math.Max(combinedStats.DepthReached, thread.Statistics.DepthReached);
            combinedStats.SelDepthReached = Math.Max(combinedStats.SelDepthReached, thread.Statistics.SelDepthReached);
        }

        combinedStats.TotalTimeMs = totalSw.Elapsed.TotalMilliseconds;
        combinedStats.LastIterMs = threads[0].Statistics.LastIterMs;

        return new SearchResult(winner, combinedStats);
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