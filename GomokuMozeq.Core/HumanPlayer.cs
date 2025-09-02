using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class HumanPlayer<TBoard>(Player side, IAiEngine<TBoard>? ai = null)
    : IPlayer<TBoard> where TBoard : IAiScannableBoard<TBoard>
{
    private TaskCompletionSource<Move?> _tcs = new();

    public Player Side { get; } = side;

    public bool TryPlay(BoardPoint p, TBoard board)
    {
        if (!board.IsFree(p) || board.Side != Side) return false;
        var move = new Move(p, Side);
        _tcs.TrySetResult(move);
        return true;
    }

    public Task<Move?> GetMoveAsync(TBoard _, CancellationToken token)
    {
        _tcs = new TaskCompletionSource<Move?>();
        token.Register(() => _tcs.TrySetCanceled());
        return _tcs.Task;
    }

    public void OnOpponentMove(TBoard state, Move mv)
    {
        ai?.OnMoveApplied(state, mv);
    }

    public void OnReset(TBoard board)
    {
        ai?.OnReset(board);
    }
}