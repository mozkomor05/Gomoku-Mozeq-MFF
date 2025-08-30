namespace GomokuMozeq.Core.Models;

public interface IBoardObserver
{
    void OnMoveApplied(IScanningBoardState newState, Move made);
}