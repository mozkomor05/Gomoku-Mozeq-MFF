using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class GomokuGame<TBoard>(IPlayer<TBoard> playerX, IPlayer<TBoard> playerO)
    : IAsyncDisposable where TBoard : IAiScannableBoard<TBoard>, new()
{
    private IPlayer<TBoard> PlayerX { get; set; } = playerX ?? throw new ArgumentNullException(nameof(playerX));
    private IPlayer<TBoard> PlayerO { get; set; } = playerO ?? throw new ArgumentNullException(nameof(playerO));

    private TBoard _board = new();
    private CancellationTokenSource? _cts;
    private readonly SemaphoreSlim _loopLock = new(1, 1);

    public IReadOnlyBoardState Board => _board.Clone();
    public Player CurrentPlayer => _board.Side;
    public bool IsAiThinking { get; private set; }

    public event EventHandler<MoveMadeEventArgs>? MoveMade;
    public event EventHandler<GameEndedEventArgs>? GameEnded;
    public event EventHandler<bool>? AiThinkingChanged;

    public async Task StartAsync()
    {
        if (!await _loopLock.WaitAsync(0))
            return;

        _cts = new CancellationTokenSource();

        try
        {
            while (!_cts.IsCancellationRequested && _board.GetWinner() == Player.None)
            {
                var current = GetCurrentPlayer();

                SetThinking(current is AiPlayer<TBoard>, true);
                Move? mv;
                try
                {
                    mv = await current.GetMoveAsync(_board, _cts.Token);
                }
                finally
                {
                    SetThinking(current is AiPlayer<TBoard>, false);
                }

                if (_cts.IsCancellationRequested) break;

                var stats = (current as AiPlayer<TBoard>)?.LastSearchStats;

                if (mv == null || !_board.IsFree(mv.Value.Point))
                    throw new InvalidOperationException("Player returned an invalid move.");

                Apply(mv.Value, stats);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            _loopLock.Release();
        }
    }

    public bool HumanPlay(BoardPoint p)
    {
        var human = GetCurrentPlayer() as HumanPlayer<TBoard>;
        return human?.TryPlay(p, _board) ?? false;
    }

    public async Task SwapPlayerXAsync(IPlayer<TBoard> newPlayer)
    {
        ArgumentNullException.ThrowIfNull(newPlayer);
        await StopAsync();
        PlayerX = newPlayer;
        _ = StartAsync();
    }

    public async Task SwapPlayerOAsync(IPlayer<TBoard> newPlayer)
    {
        ArgumentNullException.ThrowIfNull(newPlayer);
        await StopAsync();
        PlayerO = newPlayer;
        _ = StartAsync();
    }

    public async Task StopReset(Player startingPlayer = Player.X)
    {
        await StopAsync();
        _board.Reset(startingPlayer);
        PlayerX.OnReset(_board);
        PlayerO.OnReset(_board);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _cts?.Dispose();
        _loopLock.Dispose();
    }

    private IPlayer<TBoard> GetCurrentPlayer() => _board.Side == Player.X ? PlayerX : PlayerO;
    private IPlayer<TBoard> GetOpponentPlayer() => _board.Side == Player.X ? PlayerO : PlayerX;

    private void Apply(Move mv, SearchStatistics? stats)
    {
        var player = GetCurrentPlayer();
        var opponent = GetOpponentPlayer();

        _board.Move(mv);
        opponent.OnOpponentMove(_board, mv);

        MoveMade?.Invoke(this, new MoveMadeEventArgs
        {
            Board = _board.Clone(),
            Move = mv,
            Side = mv.Player,
            IsAi = player is AiPlayer<TBoard>,
            Stats = stats
        });

        var winner = _board.GetWinner();
        if (winner != Player.None)
            GameEnded?.Invoke(this, new GameEndedEventArgs(winner));
    }

    private void SetThinking(bool aiPlayer, bool value)
    {
        if (!aiPlayer || IsAiThinking == value) return;
        IsAiThinking = value;
        AiThinkingChanged?.Invoke(this, value);
    }

    private async Task StopAsync()
    {
        if (_cts != null)
        {
            await _cts.CancelAsync();
        }

        try
        {
            await _loopLock.WaitAsync();
        }
        finally
        {
            _loopLock.Release();
        }
    }
}

public sealed class MoveMadeEventArgs : EventArgs
{
    public required IReadOnlyBoardState Board { get; init; }
    public required Move Move { get; init; }
    public required Player Side { get; init; }
    public required bool IsAi { get; init; }
    public SearchStatistics? Stats { get; init; }
}

public sealed class GameEndedEventArgs(Player winner) : EventArgs
{
    public Player Winner { get; } = winner;
}