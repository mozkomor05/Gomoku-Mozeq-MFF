namespace GomokuMozeq.Core.Models;

public interface IBoardState<out TSelf> : IReadOnlyBoardState where TSelf : IBoardState<TSelf>
{
    Move Move(BoardPoint p);
    void Move(Move m);
    void Undo();
    void Reset(Player startingSide = Player.X);
    TSelf Clone();
}