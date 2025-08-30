namespace GomokuMozeq.Core.Models;

public interface IScanningBoardState : IBoardState<IScanningBoardState>
{
    int GenerateVisibleMoves(Span<BoardPoint> dst);
}