namespace GomokuMozeq.Core.Models;

public interface IBoardObserver
{
    void OnMoveApplied(BoardState newState, Move made);
}