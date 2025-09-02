namespace GomokuMozeq.Core.Models;

public interface IBoardState<out T> : IReadOnlyBoardState where T : IBoardState<T>
{
    Move Move(BoardPoint p);
    void Move(Move m);
    void Undo();
    void Reset(Player startingSide = Player.X);
    T Clone();
}