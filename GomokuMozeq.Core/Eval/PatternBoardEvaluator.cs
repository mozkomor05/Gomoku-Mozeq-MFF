using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class PatternBoardEvaluator<TBoard> : IIncrementalEvaluator<TBoard>,
    IParallelEvaluator<PatternBoardEvaluator<TBoard>, TBoard>
    where TBoard : IAiScannableBoard<TBoard>
{
    private readonly PatternEncoder<TBoard> _encoder = new();
    private readonly BoardEvaluator<TBoard> _boardEvaluator;
    private readonly MoveGenerator<TBoard> _moveGenerator;

    public PatternBoardEvaluator()
    {
        _boardEvaluator = new BoardEvaluator<TBoard>(_encoder);
        _moveGenerator = new MoveGenerator<TBoard>(_encoder);
    }

    private PatternBoardEvaluator(PatternEncoder<TBoard> encoder, double startScore)
    {
        _encoder = encoder;
        _boardEvaluator = new BoardEvaluator<TBoard>(_encoder, startScore);
        _moveGenerator = new MoveGenerator<TBoard>(_encoder);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Evaluate(TBoard board) => _boardEvaluator.Score;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTerminal(TBoard board) => _boardEvaluator.WinDetected;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateMoves(TBoard board, Player player, Move? hashMove, Span<Move> dst, int maxMoves)
    {
        return _moveGenerator.GenerateMoves(board, player, hashMove, dst, maxMoves);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateForcingMoves(TBoard board, Player player, Span<Move> destination, int maxMoves)
    {
        return _moveGenerator.GenerateForcingMoves(board, player, destination, maxMoves);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveApplied(TBoard board, Move move)
    {
        _encoder.OnMoveApplied(board, move);
        _boardEvaluator.OnMoveApplied(board, move);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveUndone(TBoard board, Move move)
    {
        _encoder.OnMoveUndone(board, move);
        _boardEvaluator.OnMoveUndone(board, move);
    }

    public void OnReset(TBoard board)
    {
        _encoder.OnReset(board);
        _boardEvaluator.OnReset(board);
    }

    public PatternBoardEvaluator<TBoard> Clone()
    {
        return new PatternBoardEvaluator<TBoard>(_encoder.Clone(), _boardEvaluator.Score);
    }
}