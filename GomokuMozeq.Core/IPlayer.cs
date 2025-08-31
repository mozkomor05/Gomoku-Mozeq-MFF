using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core;

public interface IPlayer
{
    Player Side { get; }
    Task<Move?> GetMoveAsync(IReadOnlyBoardState board, CancellationToken token);
    void OnOpponentMove(IReadOnlyBoardState state, Move mv);
    void OnReset(IReadOnlyBoardState board);
}