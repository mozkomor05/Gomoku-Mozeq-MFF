namespace GomokuMozeq.Core.Models;

public interface IBoardObserver
{
    void OnMoveApplied(IAiScannableBoard board, Move move);
    void OnMoveUndone(IAiScannableBoard board, Move move);
    void OnReset(IAiScannableBoard board);
}