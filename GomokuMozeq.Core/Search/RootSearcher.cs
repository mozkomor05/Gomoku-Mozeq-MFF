using System.Collections.Concurrent;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class RootSearcher(SearchContext ctx, int totalDepth)
{
    // DEBUG: Set to true to enable root move debug output
    private bool DEBUG_ROOT_MOVES = true;

    public Move? Search(out double bestScore)
    {
        bestScore = double.NegativeInfinity;
        Move? bestMove = null;

        var moves = ctx.Eval.GetSortedMoves(ctx.Root, ctx.RootSide)
            .Take(ctx.Par.Breadth * 2).ToArray();

        if (moves.Length == 0) return null;

        var opp = ctx.RootSide.Opponent();
        DEBUG_ROOT_MOVES = totalDepth == ctx.Par.MaxDepth;

        if (moves.Length == 1 || ctx.Par.MaxThreads <= 1)
        {
            foreach (var mv in moves)
            {
                if (ctx.Cancel.IsCancellationRequested) return null;
                var board = ctx.Root.Clone();
                board.Move(mv);
                ctx.Eval.OnMoveApplied(board, mv);

                var score = -Pvs(board, totalDepth - 1, -BoardEvaluation.WinScore, BoardEvaluation.WinScore, opp);
                board.Undo();

                // if (DEBUG_ROOT_MOVES)
                // {
                //     var c = board.Clone();
                //     // var pvLine = new List<BoardPoint>();
                //     Move? move = mv;
                //     while (move != null)
                //     {
                //         c.Move(move.Value);
                //         ctx.Tt.TryGet(c.Hash, out var hit);
                //         move = hit.Move;
                //     }
                //     Console.WriteLine($"Root move: {mv.Player.ToChar()} {mv.Point} -> Score: {score:F2}");
                //     Console.WriteLine($"  Final position reached:");
                //     Console.WriteLine(c);
                //     Console.WriteLine($"  Leaf evaluation: {ctx.Eval.Evaluate(c)}");
                //     Console.WriteLine();
                // }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = mv;
                }
            }
        }
        else
        {
            var results = new ConcurrentBag<(Move move, double score)>();
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = ctx.Par.MaxThreads,
                CancellationToken = ctx.Cancel
            };

            try
            {
                Parallel.ForEach(moves, options, mv =>
                {
                    var board = ctx.Root.Clone();
                    board.Move(mv);
                    ctx.Eval.OnMoveApplied(board, mv);

                    var score = -Pvs(board, totalDepth - 1, -BoardEvaluation.WinScore,
                        BoardEvaluation.WinScore, opp);
                    board.Undo();
                    results.Add((mv, score));
                });
            }
            catch (OperationCanceledException)
            {
            }

            foreach (var (move, score) in results.OrderBy(r => r.move.Point.ToString()))
            {
                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
            }
        }

        if (DEBUG_ROOT_MOVES && bestMove.HasValue)
        {
            Console.WriteLine(
                $"==> Best move selected: {bestMove.Value.Player.ToChar()} {bestMove.Value.Point} with score: {bestScore:F2}");
            Console.WriteLine();
        }

        return bestMove;
    }

    /* -----------------------------------------------------------------
     *  Recursive αβ  (Principal-variation search, quiescence)
     * ----------------------------------------------------------------*/
    private double Pvs(BoardState b, int depth, double alpha, double beta, Player side, bool inQ = false)
    {
        if (ctx.Cancel.IsCancellationRequested) return 0;

        ctx.Stats.Nodes++;

        /* -------- transposition probe --------------------------------*/
        if (ctx.Tt.TryGet(b.Hash, out var hit) && hit.Depth >= depth)
        {
            switch (hit.Flag)
            {
                case TTEntryType.Exact: return hit.Score;
                case TTEntryType.LowerBound: alpha = Math.Max(alpha, hit.Score); break;
                case TTEntryType.UpperBound: beta = Math.Min(beta, hit.Score); break;
            }

            if (alpha >= beta) return hit.Score;
        }

        if (ctx.Eval.IsTerminal(b))
        {
            var eval = ctx.Eval.Evaluate(b) * side.Sign();
            return AdjustMateScore(eval, b.Ply, true);
        }

        // leaf / quiescence 
        if (depth == 0)
        {
            return inQ ? ctx.Eval.Evaluate(b) * side.Sign() : Quiescence(b, alpha, beta, side);
        }

        // generate ordered or killer moves
        var moveEnum = inQ
            ? ctx.Eval.GetKillerMoves(b, side)
            : ctx.Eval.GetSortedMoves(b, side, hit.Move).Take(ctx.Par.Breadth);

        Move bestMove = default;
        var bestVal = double.NegativeInfinity;
        var alphaOrig = alpha;
        var i = 0;

        foreach (var mv in moveEnum)
        {
            b.Move(mv);
            ctx.Eval.OnMoveApplied(b, mv);

            double score;
            if (i == 0)
                score = -Pvs(b, depth - 1, -beta, -alpha, side.Opponent(), inQ);
            else
            {
                // zero-width search first
                score = -Pvs(b, depth - 1, -alpha - 1, -alpha, side.Opponent(), inQ);
                if (score > alpha && score < beta)
                    score = -Pvs(b, depth - 1, -beta, -alpha, side.Opponent(), inQ);
            }

            i++;

            b.Undo();

            if (ctx.Cancel.IsCancellationRequested) return double.NegativeInfinity;

            if (score > bestVal)
            {
                bestVal = score;
                bestMove = mv;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
        }

        if (i == 0)
        {
            return ctx.Eval.Evaluate(b) * side.Sign();
        }

        // Don't pollute transposition table with quiescence searches
        if (!inQ)
        {
            var flag = bestVal <= alphaOrig ? TTEntryType.UpperBound
                : bestVal >= beta ? TTEntryType.LowerBound
                : TTEntryType.Exact;

            ctx.Tt.Store(b.Hash, depth, bestVal, flag, bestMove);
        }

        return bestVal;
    }

    private double Quiescence(BoardState b, double alpha, double beta, Player side)
    {
        var result = Pvs(b, ctx.Par.QuiescenceDepth, alpha, beta, side, true);
        // The leaf position should be captured in Pvs when depth == 0 or terminal
        return result;
    }

    private static double AdjustMateScore(double score, int ply, bool storing)
    {
        if (score >= BoardEvaluation.SufficientWinScore)
        {
            return storing ? score - ply : score + ply;
        }

        if (score <= -BoardEvaluation.SufficientWinScore)
        {
            return storing ? score + ply : score - ply;
        }

        return score;
    }
}