using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class PatternBoardEvaluator<T> : IIncrementalEvaluator<T> where T : IAiScannableBoard<T>
{
    private readonly PatternEncoder<T> _encoder = new();
    private readonly BoardEvaluator<T> _boardEvaluator;
    private readonly MoveGenerator<T> _moveGenerator;

    public PatternBoardEvaluator()
    {
        _boardEvaluator = new BoardEvaluator<T>(_encoder);
        _moveGenerator = new MoveGenerator<T>(_encoder);
    }

    private PatternBoardEvaluator(PatternEncoder<T> encoder, double startScore)
    {
        _encoder = encoder;
        _boardEvaluator = new BoardEvaluator<T>(_encoder, startScore);
        _moveGenerator = new MoveGenerator<T>(_encoder);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Evaluate(T board) => _boardEvaluator.Score;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTerminal(T board) => _boardEvaluator.WinDetected;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateMoves(T board, Player player, Move? hashMove, Span<Move> dst, int maxMoves)
    {
        return _moveGenerator.GenerateMoves(board, player, hashMove, dst, maxMoves);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateForcingMoves(T board, Player player, Span<Move> destination, int maxMoves)
    {
        return _moveGenerator.GenerateForcingMoves(board, player, destination, maxMoves);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveApplied(T board, Move move)
    {
        _encoder.OnMoveApplied(board, move);
        _boardEvaluator.OnMoveApplied(board, move);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveUndone(T board, Move move)
    {
        _encoder.OnMoveUndone(board, move);
        _boardEvaluator.OnMoveUndone(board, move);
    }

    public void OnReset(T board)
    {
        _encoder.OnReset(board);
        _boardEvaluator.OnReset(board);
    }

    public IIncrementalEvaluator<T> Clone()
    {
        return new PatternBoardEvaluator<T>(_encoder.Clone(), _boardEvaluator.Score);
    }
}