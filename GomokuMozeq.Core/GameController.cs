using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class GameController(IAiEngine ai) : IAsyncDisposable
{
    private readonly IAiEngine _ai = ai ?? throw new ArgumentNullException(nameof(ai));
    private Player _aiSide = ai.Side;
    private BoardState _board = new();
    private CancellationTokenSource? _cts;

    public BoardState GetCurrentBoard() => _board.Clone();

    public event EventHandler<MoveMadeEventArgs>? MoveMade;
    public event EventHandler<GameEndedEventArgs>? GameEnded;

    public async Task Reset(Player aiSide)
    {
        if (_cts is not null)
            await _cts.CancelAsync();

        _board = new BoardState();

        _aiSide = aiSide;
        _ai.Side = _aiSide;

        await EnsureFirstAiMove();
    }

    public async Task EnsureFirstAiMove()
    {
        if (_board.Side == _aiSide) await PlayAiMoveAsync();
    }

    public async Task<bool> PlayHumanMoveAsync(BoardPoint p)
    {
        if (_board.Side == _aiSide ||
            !_board.IsFree(p) ||
            _board.GetWinner() != Player.None)
            return false;

        var mv = _board.Move(p);
        _ai.OnMoveApplied(_board, mv);
        RaiseMove(mv);

        if (!CheckForWinner())
            await PlayAiMoveAsync();

        return true;
    }

    private async Task PlayAiMoveAsync()
    {
        _cts?.CancelAsync();
        _cts?.Dispose();

        _cts = new CancellationTokenSource();

        try
        {
            var res = await _ai.FindBestMoveAsync(_board, token: _cts.Token);
            if (res.Best is null) return;

            var mv = res.Best.Value;
            _board.Move(mv);
            _ai.OnMoveApplied(_board, mv);
            RaiseMove(mv, res.Stats);

            CheckForWinner();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void RaiseMove(Move? mv, SearchStatistics? stats = null)
    {
        if (mv is null) return;

        MoveMade?.Invoke(this, new MoveMadeEventArgs
        {
            Board = _board.Clone(),
            Move = mv.Value,
            Side = mv.Value.Player,
            IsAi = mv.Value.Player == _aiSide,
            Stats = stats
        });
    }

    private bool CheckForWinner()
    {
        var w = _board.GetWinner();
        if (w == Player.None) return false;

        GameEnded?.Invoke(this, new GameEndedEventArgs(w));
        return true;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _cts?.CancelAsync()!;
        }
        catch
        {
            // ignored
        }

        _cts?.Dispose();
    }
}

public sealed class MoveMadeEventArgs : EventArgs
{
    public required BoardState Board { get; init; }
    public required Move Move { get; init; }
    public required Player Side { get; init; }
    public required bool IsAi { get; init; }
    public SearchStatistics? Stats { get; init; } // null for human
}

public sealed class GameEndedEventArgs(Player winner) : EventArgs
{
    public Player Winner { get; } = winner;
}