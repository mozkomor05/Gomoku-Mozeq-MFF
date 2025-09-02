namespace GomokuMozeq.Core.Models;

public interface IBoardObserver<in T> where T : IBoardState<T>
{
    void OnMoveApplied(T board, Move move);
    void OnMoveUndone(T board, Move move);
    void OnReset(T board);
}