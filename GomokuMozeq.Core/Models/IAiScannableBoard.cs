namespace GomokuMozeq.Core.Models;

public interface IAiScannableBoard<out T> : IBoardState<T> where T : IAiScannableBoard<T>
{
    int GenerateVisibleMoves(Span<BoardPoint> dst);
}