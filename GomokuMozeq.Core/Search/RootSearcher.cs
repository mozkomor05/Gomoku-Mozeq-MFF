using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class RootSearcher(SearchContext ctx, int totalDepth)
{
    public Move? Search(out double bestScore)
    {
        bestScore = double.NegativeInfinity;

        Move? bestMove = null;

        var moves = ctx.Eval.GetSortedMoves(ctx.Root, ctx.RootSide)
            .Take(ctx.Par.Breadth);
        var opp = ctx.RootSide.Opponent();

        foreach (var mv in moves)
        {
            if (ctx.Cancel.IsCancellationRequested) return bestMove;
            var board = ctx.Root.Clone();
            board.Move(mv);
            ctx.Eval.OnMoveApplied(board, mv);
            var score = -Pvs(board, totalDepth - 1, -BoardEvaluation.WinScore, BoardEvaluation.WinScore, opp);
            board.Undo();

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

        if (ctx.Eval.IsTerminal(b)) return ctx.Eval.Evaluate(b) * side.Sign();

        // leaf / quiescence 
        if (depth == 0)
        {
            return inQ ? ctx.Eval.Evaluate(b) * side.Sign() : Quiescence(b, alpha, beta, side);
        }

        // generate ordered or killer moves
        var moveEnum = inQ
            ? ctx.Eval.GetKillerMoves(b, side)
            : ctx.Eval.GetSortedMoves(b, side, hit.Move).Take(ctx.Par.Breadth);

        var moves = moveEnum.ToArray();

        if (moves.Length == 0)
            return ctx.Eval.Evaluate(b) * side.Sign();

        Move bestMove = default;
        var bestVal = double.NegativeInfinity;

        for (var i = 0; i < moves.Length; i++)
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
                if (score > alpha)
                    score = -Pvs(b, depth - 1, -beta, -alpha, side.Opponent(), inQ);
            }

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

        // Don't pollute transposition table with quiescence searches
        if (!inQ)
        {
            var flag = bestVal <= alpha ? TTEntryType.UpperBound
                : bestVal >= beta ? TTEntryType.LowerBound
                : TTEntryType.Exact;

            ctx.Tt.Store(b.Hash, depth, bestVal, flag, bestMove);
        }

        return bestVal;
    }

    private double Quiescence(BoardState b, double alpha, double beta, Player side)
    {
        return Pvs(b, ctx.Par.QuiescenceDepth, alpha, beta, side, true);
    }
}