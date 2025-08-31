using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class PatternBoardEvaluator() : IIncrementalEvaluator
{
    private readonly BoardEvaluator _boardEvaluator = new();
    private readonly MoveGenerator _moveGenerator = new();

    public double Evaluate(IAiScannableBoard board) => _boardEvaluator.Score;

    public bool IsTerminal(IAiScannableBoard board) => _boardEvaluator.WinDetected;

    public int GenerateMoves(IAiScannableBoard board, Player player, Move? hashMove, Span<Move> dst, int maxMoves)
    {
        return _moveGenerator.GenerateMoves(board, player, hashMove, dst, maxMoves);
    }

    public int GenerateForcingMoves(IAiScannableBoard board, Player player, Span<Move> destination, int maxMoves)
    {
        return _moveGenerator.GenerateForcingMoves(board, player, destination, maxMoves);
    }

    public void OnMoveApplied(IAiScannableBoard board, Move move)
    {
        _boardEvaluator.OnMoveApplied(board, move);
    }

    public void OnMoveUndone(IAiScannableBoard board, Move move)
    {
        _boardEvaluator.OnMoveUndone(board, move);
    }

    public void OnReset(IAiScannableBoard board)
    {
        _boardEvaluator.OnReset(board);
    }
}