using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IBoardEvaluator
{
    bool IsTerminal(BoardState board);
    double Evaluate(BoardState board);
    IEnumerable<Move> GetSortedMoves(BoardState board, Player player, Move? hashMove = null);
    IEnumerable<Move> GetKillerMoves(BoardState board, Player player);
}