using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class HumanPlayer(Player side, IAiEngine? ai = null) : IPlayer
{
    private TaskCompletionSource<Move?> _tcs = new();

    public Player Side { get; } = side;

    public bool TryPlay(BoardPoint p, BoardState board)
    {
        if (!board.IsFree(p) || board.Side != Side) return false;
        var move = new Move(p, Side);
        _tcs.TrySetResult(move);
        return true;
    }

    public Task<Move?> GetMoveAsync(BoardState _, CancellationToken token)
    {
        _tcs = new TaskCompletionSource<Move?>();
        token.Register(() => _tcs.TrySetCanceled());
        return _tcs.Task;
    }

    public void OnOpponentMove(BoardState state, Move mv)
    {
        ai?.OnMoveApplied(state, mv);
    }
}