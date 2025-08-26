using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core;

public interface IPlayer
{
    Player Side { get; }
    Task<Move?> GetMoveAsync(BoardState board, CancellationToken token);
    void OnOpponentMove(BoardState state, Move mv);
}