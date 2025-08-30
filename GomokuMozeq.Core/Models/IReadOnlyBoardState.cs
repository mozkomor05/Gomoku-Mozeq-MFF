namespace GomokuMozeq.Core.Models;

public interface IReadOnlyBoardState
{
    Player Side { get; }
    Player NextSide { get; }
    int Ply { get; }
    ulong Hash { get; }
    ulong? LastHash { get; }
    Move? LastMove { get; }
    
    Player this[BoardPoint p] { get; }
    Player this[int x, int y] { get; }
    
    bool IsFree(BoardPoint p);
    Player GetWinner();
    Player GetWinner(out HashSet<BoardPoint> winCells);
}