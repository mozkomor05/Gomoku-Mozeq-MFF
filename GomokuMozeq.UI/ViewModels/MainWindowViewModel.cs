using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomokuMozeq.Core;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;
using ReactiveUI;
using System;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Threading.Tasks;

namespace GomokuMozeq.UI.ViewModels;

public partial class MainWindowViewModel : ObservableObject, IAsyncDisposable
{
    [ObservableProperty] private IReadOnlyBoardState _board;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private bool _showCoordinates;
    [ObservableProperty] private BoardPoint? _lastAiMove;
    [ObservableProperty] private SearchStatistics? _lastAiStats;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(HumanMoveCommand))]
    private bool _isHumanTurn = true;

    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private bool _isAiThinking;

    [ObservableProperty] private bool _showEndOverlay;
    [ObservableProperty] private string _endMessage = string.Empty;

    [ObservableProperty] private int _boardOffsetX;
    [ObservableProperty] private int _boardOffsetY;

    [ObservableProperty] private bool _isPlayerXAi;
    [ObservableProperty] private bool _isPlayerOAi = true;

    [ObservableProperty] private AiDifficulty _playerXDifficulty = AiDifficulty.Medium;
    [ObservableProperty] private AiDifficulty _playerODifficulty = AiDifficulty.Medium;

    [ObservableProperty] private bool _isPlayerXActive;
    [ObservableProperty] private bool _isPlayerOActive;

    private Player _nextStartingPlayer = Player.O;

    public ObservableCollection<string> MoveHistory { get; } = new();

    [RelayCommand]
    private void PanLeft() => BoardOffsetX--;

    [RelayCommand]
    private void PanRight() => BoardOffsetX++;

    [RelayCommand]
    private void PanUp() => BoardOffsetY++;

    [RelayCommand]
    private void PanDown() => BoardOffsetY--;

    [RelayCommand]
    private void TogglePlayerX() => IsPlayerXAi = !IsPlayerXAi;

    [RelayCommand]
    private void TogglePlayerO() => IsPlayerOAi = !IsPlayerOAi;

    private readonly IAiEngine<FixedArrayBoard> _aiEngine;
    private readonly GomokuGame<FixedArrayBoard> _game;

    public MainWindowViewModel(IAiEngine<FixedArrayBoard> aiEngine)
    {
        _aiEngine = aiEngine;

        _game = BuildGame();
        _ = _game.StartAsync();

        Board = _game.Board;
        UpdateFlags();
        UpdateStatus();
    }

    private void OnMoveMade(object? _, MoveMadeEventArgs e)
    {
        Ui(() =>
        {
            Board = e.Board;

            LastAiMove = e.IsAi ? e.Move.Point : null;
            LastAiStats = e.IsAi ? e.Stats : null;

            var moveEntry = $"{e.Move.Player.ToChar()} {e.Move.Point}";
            if (e.IsAi && e.Stats != null)
            {
                moveEntry +=
                    $" [{e.Stats.TotalTimeMs:F0}ms, {e.Stats.NodesPerSecond:N0} nps, {e.Stats.Nodes:N0} nodes, depth {e.Stats.DepthReached}, seldepth {e.Stats.SelDepthReached}]";
            }

            MoveHistory.Add(moveEntry);

            UpdateFlags();
            UpdateStatus();
        });
    }

    private void OnGameEnded(object? _, GameEndedEventArgs e)
    {
        Ui(() =>
        {
            IsGameOver = true;
            ShowEndOverlay = true;
            EndMessage = $"Player {e.Winner.ToChar()} wins!";
            UpdateStatus();
        });
    }

    async partial void OnIsPlayerXAiChanged(bool value)
    {
        if (!value) LastAiStats = null;
        await ApplySideChangeAsync(Player.X);
    }

    async partial void OnIsPlayerOAiChanged(bool value)
    {
        if (!value) LastAiStats = null;
        await ApplySideChangeAsync(Player.O);
    }

    async partial void OnPlayerODifficultyChanged(AiDifficulty value)
    {
        await ApplySideChangeAsync(Player.O);
    }

    async partial void OnPlayerXDifficultyChanged(AiDifficulty value)
    {
        await ApplySideChangeAsync(Player.X);
    }

    [RelayCommand(CanExecute = nameof(IsHumanTurn))]
    public void HumanMove(BoardPoint p)
    {
        if (!_game.HumanPlay(p)) return;
        UpdateFlags();
        UpdateStatus();
    }

    [RelayCommand]
    private async Task ResetGame()
    {
        await _game.StopReset(_nextStartingPlayer);
        _nextStartingPlayer = _nextStartingPlayer.Opponent();

        Board = _game.Board;
        MoveHistory.Clear();
        LastAiMove = null;
        LastAiStats = null;
        IsGameOver = ShowEndOverlay = false;

        UpdateFlags();
        UpdateStatus();

        await Task.Delay(200);
        _ = _game.StartAsync();
    }

    private async Task ApplySideChangeAsync(Player side)
    {
        var newPlayer = CreatePlayer(side);

        if (side == Player.X)
            await _game.SwapPlayerXAsync(newPlayer);
        else
            await _game.SwapPlayerOAsync(newPlayer);

        UpdateFlags();
        UpdateStatus();
    }

    private GomokuGame<FixedArrayBoard> BuildGame()
    {
        var g = new GomokuGame<FixedArrayBoard>(CreatePlayer(Player.X), CreatePlayer(Player.O));
        g.MoveMade += OnMoveMade;
        g.GameEnded += OnGameEnded;
        g.AiThinkingChanged += (_, v) => Ui(() =>
        {
            IsAiThinking = v;
            UpdateStatus();
        });
        return g;
    }

    private IPlayer<FixedArrayBoard> CreatePlayer(Player side)
    {
        var useAi = side == Player.X ? IsPlayerXAi : IsPlayerOAi;
        var diff = side == Player.X ? PlayerXDifficulty : PlayerODifficulty;

        return useAi
            ? new AiPlayer<FixedArrayBoard>(side, _aiEngine, diff)
            : new HumanPlayer<FixedArrayBoard>(side, _aiEngine);
    }

    private void UpdateFlags()
    {
        var cp = _game.CurrentPlayer;

        IsPlayerXActive = cp == Player.X;
        IsPlayerOActive = cp == Player.O;

        IsHumanTurn = !_game.IsAiThinking && !IsGameOver &&
                      ((cp == Player.X && !IsPlayerXAi) ||
                       (cp == Player.O && !IsPlayerOAi));
    }

    private void UpdateStatus()
    {
        if (IsGameOver)
        {
            StatusText = "Game finished – press Reset Game to start new one.";
            return;
        }

        if (_game.IsAiThinking)
        {
            var side = _game.CurrentPlayer.ToChar();
            StatusText = $"AI (Player {side}) is thinking…";
        }
        else
        {
            StatusText = $"Player {_game.CurrentPlayer.ToChar()}'s turn.";

            if (LastAiStats != null)
            {
                StatusText +=
                    $"  [{LastAiStats.TotalTimeMs:F0} ms, {LastAiStats.NodesPerSecond:N0} nps, {LastAiStats.Nodes:N0} nodes, depth {LastAiStats.DepthReached}, seldepth {LastAiStats.SelDepthReached}]";
            }
        }
    }

    private static void Ui(Action a) => Dispatcher.UIThread.Post(a);

    public async ValueTask DisposeAsync()
    {
        await _game.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}