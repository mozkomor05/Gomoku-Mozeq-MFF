using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IBoardEvaluator
{
    bool IsTerminal(IAiScannableBoard board);
    double Evaluate(IAiScannableBoard board);
    int GenerateMoves(IAiScannableBoard board, Player player, Move? hashMove, Span<Move> dst, int maxMoves);
    int GenerateForcingMoves(IAiScannableBoard board, Player player, Span<Move> destination, int maxMoves);
}