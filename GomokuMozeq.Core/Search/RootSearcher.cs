using System.Collections.Concurrent;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class RootSearcher(SearchContext ctx, int totalDepth)
{
    public Move? Search(out double bestScore)
    {
        bestScore = double.NegativeInfinity;
        Move? bestMove = null;

        var moves = new Move[ctx.Par.Breadth * 2];
        var moveCount = ctx.Eval.GenerateMoves(ctx.Root, ctx.RootSide, null, moves, ctx.Par.Breadth * 2);

        if (moveCount == 0) return null;

        var opp = ctx.RootSide.Opponent();

        for (var i = 0; i < moveCount; i++)
        {
            var mv = moves[i];
            if (ctx.Cancel.IsCancellationRequested) return null;
            var board = ctx.Root.Clone();
            board.Move(mv);
            ctx.Eval.OnMoveApplied(board, mv);

            var score = -Pvs(board, totalDepth - 1, -BoardEvaluation.WinScore, BoardEvaluation.WinScore, opp);
            board.Undo();
            ctx.Eval.OnMoveUndone(board, mv);

            if (score > bestScore)
            {
                bestScore = score;
                bestMove = mv;
            }
        }

        return bestMove;
    }

    /* -----------------------------------------------------------------
     *  Recursive αβ  (Principal-variation search, quiescence)
     * ----------------------------------------------------------------*/
    private double Pvs(IAiScannableBoard b, int depth, double alpha, double beta, Player side, bool inQ = false)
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

        if (ctx.Eval.IsTerminal(b)) return EvaluateBoard(b, side);

        // leaf / quiescence 
        if (depth == 0)
        {
            return inQ ? Quiescence(b, alpha, beta, side) : EvaluateBoard(b, side);
        }

        // generate ordered or killer moves
        Span<Move> moves = stackalloc Move[inQ ? 32 : ctx.Par.Breadth];
        var moveCount = inQ
            ? ctx.Eval.GenerateForcingMoves(b, side, moves, 32)
            : ctx.Eval.GenerateMoves(b, side, hit.Move, moves, ctx.Par.Breadth);

        if (moveCount == 0) return EvaluateBoard(b, side);

        Move bestMove = default;
        var bestVal = double.NegativeInfinity;
        var alphaOrig = alpha;

        for (var i = 0; i < moveCount; i++)
        {
            var mv = moves[i];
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

            b.Undo();
            ctx.Eval.OnMoveUndone(b, mv);

            if (ctx.Cancel.IsCancellationRequested) return double.NegativeInfinity;

            if (score > bestVal)
            {
                bestVal = score;
                bestMove = mv;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break;
            }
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

    private double Quiescence(IAiScannableBoard b, double alpha, double beta, Player side)
    {
        return Pvs(b, ctx.Par.QuiescenceDepth, alpha, beta, side, true);
    }

    private double EvaluateBoard(IAiScannableBoard b, Player side)
    {
        var eval = ctx.Eval.Evaluate(b) * side.Sign();
        return AdjustMateScore(eval, b.Ply, true);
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