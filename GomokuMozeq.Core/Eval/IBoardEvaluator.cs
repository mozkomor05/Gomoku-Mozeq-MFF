using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IBoardEvaluator<in T> where T : IAiScannableBoard<T>
{
    bool IsTerminal(T board);
    double Evaluate(T board);
    int GenerateMoves(T board, Player player, Move? hashMove, Span<Move> dst, int maxMoves);
    int GenerateForcingMoves(T board, Player player, Span<Move> destination, int maxMoves);
}