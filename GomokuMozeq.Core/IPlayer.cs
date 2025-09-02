using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core;

public interface IPlayer<in TBoard> where TBoard : IReadOnlyBoardState
{
    Player Side { get; }
    Task<Move?> GetMoveAsync(TBoard board, CancellationToken token);
    void OnOpponentMove(TBoard state, Move mv);
    void OnReset(TBoard board);
}