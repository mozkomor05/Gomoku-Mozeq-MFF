using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class HumanPlayer(Player side, IAiEngine? ai = null) : IPlayer
{
    private TaskCompletionSource<Move?> _tcs = new();

    public Player Side { get; } = side;

    public bool TryPlay(BoardPoint p, IReadOnlyBoardState board)
    {
        if (!board.IsFree(p) || board.Side != Side) return false;
        var move = new Move(p, Side);
        _tcs.TrySetResult(move);
        return true;
    }

    public Task<Move?> GetMoveAsync(IReadOnlyBoardState _, CancellationToken token)
    {
        _tcs = new TaskCompletionSource<Move?>();
        token.Register(() => _tcs.TrySetCanceled());
        return _tcs.Task;
    }

    public void OnOpponentMove(IReadOnlyBoardState state, Move mv)
    {
        if (ai != null && state is IAiScannableBoard aiState)
            ai.OnMoveApplied(aiState, mv);
    }

    public void OnReset(IReadOnlyBoardState board)
    {
        if (ai != null && board is IAiScannableBoard aiState)
            ai.OnReset(aiState);
    }
}