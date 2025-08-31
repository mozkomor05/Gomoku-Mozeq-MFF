namespace GomokuMozeq.Core.Models;

public interface IAiScannableBoard : IBoardState<IAiScannableBoard>
{
    int GenerateVisibleMoves(Span<BoardPoint> dst);
}