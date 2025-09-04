using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

internal sealed class RootSearcher<TBoard, TEval>(SearchContext<TBoard, TEval> ctx, int totalDepth)
    where TBoard : IAiScannableBoard<TBoard>
    where TEval : IIncrementalEvaluator<TBoard>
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
    private double Pvs(TBoard b, int depth, double alpha, double beta, Player side)
    {
        if (ctx.Cancel.IsCancellationRequested) return double.NegativeInfinity;

        UpdateStats(b);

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
            return Quiescence(b, alpha, beta, side, ctx.Par.QuiescenceDepth);
        }

        Span<Move> moves = stackalloc Move[ctx.Par.Breadth];
        var moveCount = ctx.Eval.GenerateMoves(b, side, hit.Move, moves, ctx.Par.Breadth);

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
                score = -Pvs(b, depth - 1, -beta, -alpha, side.Opponent());
            else
            {
                // zero-width search first
                score = -Pvs(b, depth - 1, -alpha - 1, -alpha, side.Opponent());
                if (score > alpha && score < beta)
                    score = -Pvs(b, depth - 1, -beta, -alpha, side.Opponent());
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

        var flag = bestVal <= alphaOrig ? TTEntryType.UpperBound
            : bestVal >= beta ? TTEntryType.LowerBound
            : TTEntryType.Exact;

        ctx.Tt.Store(b.Hash, depth, bestVal, flag, bestMove);

        return bestVal;
    }

    private double Quiescence(TBoard b, double alpha, double beta, Player side, int qDepth)
    {
        if (ctx.Cancel.IsCancellationRequested) return double.NegativeInfinity;

        UpdateStats(b);

        if (ctx.Tt.TryGet(b.Hash, out var hit))
        {
            switch (hit.Flag)
            {
                case TTEntryType.Exact: return hit.Score;
                case TTEntryType.LowerBound: alpha = Math.Max(alpha, hit.Score); break;
                case TTEntryType.UpperBound: beta = Math.Min(beta, hit.Score); break;
            }

            if (alpha >= beta) return hit.Score;
        }

        var standPat = EvaluateBoard(b, side);

        if (ctx.Eval.IsTerminal(b)) return standPat;
        if (standPat >= beta) return beta;
        if (standPat > alpha) alpha = standPat;

        if (qDepth == 0) return standPat;

        Span<Move> forcingMoves = stackalloc Move[32];
        var moveCount = ctx.Eval.GenerateForcingMoves(b, side, forcingMoves, 32);

        if (moveCount == 0) return standPat;

        var bestVal = standPat;
        var alphaOrig = alpha;
        Move bestMove = default;

        for (var i = 0; i < moveCount; i++)
        {
            var mv = forcingMoves[i];
            b.Move(mv);
            ctx.Eval.OnMoveApplied(b, mv);

            var score = -Quiescence(b, -beta, -alpha, side.Opponent(), qDepth - 1);

            b.Undo();
            ctx.Eval.OnMoveUndone(b, mv);

            if (ctx.Cancel.IsCancellationRequested) return double.NegativeInfinity;

            if (score > bestVal)
            {
                bestVal = score;
                bestMove = mv;
                if (score > alpha)
                {
                    alpha = score;
                    if (alpha >= beta) break;
                }
            }
        }

        var flag = bestVal <= alphaOrig ? TTEntryType.UpperBound
            : bestVal >= beta ? TTEntryType.LowerBound
            : TTEntryType.Exact;

        ctx.Tt.Store(b.Hash, 0, bestVal, flag, bestMove);

        return bestVal;
    }

    private void UpdateStats(TBoard b)
    {
        ctx.Stats.Nodes++;

        var depth = b.Ply - ctx.Root.Ply;
        if (depth > ctx.Stats.SelDepthReached) ctx.Stats.SelDepthReached = depth;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double EvaluateBoard(TBoard b, Player side)
    {
        var eval = ctx.Eval.Evaluate(b) * side.Sign();
        return AdjustMateScore(eval, b.Ply, true);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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