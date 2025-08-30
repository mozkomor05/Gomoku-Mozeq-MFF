using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IBoardEvaluator
{
    bool IsTerminal(IScanningBoardState board);
    double Evaluate(IScanningBoardState board);
    IEnumerable<Move> GetSortedMoves(IScanningBoardState board, Player player, Move? hashMove = null);
    IEnumerable<Move> GetKillerMoves(IScanningBoardState board, Player player);
}