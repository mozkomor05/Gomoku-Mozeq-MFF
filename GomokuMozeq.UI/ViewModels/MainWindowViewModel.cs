using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Reactive;
using System.Threading.Tasks;
using GomokuMozeq.Core;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;
using ReactiveUI;

namespace GomokuMozeq.UI.ViewModels;

public partial class MainWindowViewModel : ObservableObject, IAsyncDisposable
{
    private readonly GameController _gameController;
    private Player _aiSide = Player.O;

    [ObservableProperty] private BoardState _board;

    [ObservableProperty] private string _statusText = string.Empty;

    [ObservableProperty] private bool _showCoordinates;

    [ObservableProperty] private BoardPoint? _lastAiMove;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(HumanMoveCommand))]
    private bool _isHumanTurn = true;

    [ObservableProperty] private bool _isGameOver = false;

    [ObservableProperty] private bool _isAiThinking;

    [ObservableProperty] private bool _showEndOverlay;
    [ObservableProperty] private string _endMessage = string.Empty;

    [ObservableProperty] private int _boardOffsetX;
    [ObservableProperty] private int _boardOffsetY;

    public ReactiveCommand<Unit, Unit> PanLeftCommand { get; }
    public ReactiveCommand<Unit, Unit> PanRightCommand { get; }
    public ReactiveCommand<Unit, Unit> PanUpCommand { get; }
    public ReactiveCommand<Unit, Unit> PanDownCommand { get; }

    public MainWindowViewModel(IAiEngine aiEngine) // Pass in the AI engine
    {
        PanLeftCommand = ReactiveCommand.Create(() => { BoardOffsetX -= 1; });
        PanRightCommand = ReactiveCommand.Create(() => { BoardOffsetX += 1; });
        PanUpCommand = ReactiveCommand.Create(() => { BoardOffsetY += 1; });
        PanDownCommand = ReactiveCommand.Create(() => { BoardOffsetY -= 1; });

        _gameController = new GameController(aiEngine);
        _gameController.MoveMade += OnMoveMade;
        _gameController.GameEnded += OnGameEnded;
        Board = new BoardState();
        SetInitialStatusText();
    }

    private void SetInitialStatusText()
    {
        StatusText = "New game started. ";
        StatusText += IsHumanTurn ? "Your turn (Player X)." : "AI is thinking...";
    }

    [RelayCommand]
    private async Task ResetGame()
    {
        IsGameOver = false;
        ShowEndOverlay = false;
        EndMessage = string.Empty;
        LastAiMove = null;

        Board = new BoardState();
        _aiSide = _aiSide.Opponent();
        IsHumanTurn = _aiSide != Board.Side;
        IsAiThinking = !IsHumanTurn;

        SetInitialStatusText();

        await _gameController.Reset(_aiSide);

        await Task.Delay(100);
    }

    // This command is invoked from the View's code-behind
    [RelayCommand(CanExecute = nameof(IsHumanTurn))]
    public async Task HumanMove(BoardPoint point)
    {
        if (IsGameOver || !IsHumanTurn || !Board.IsFree(point)) return;

        IsAiThinking = true;
        IsHumanTurn = false;
        StatusText = "AI is thinking...";

        var movePlayed = await _gameController.PlayHumanMoveAsync(point);
        if (!movePlayed) // e.g., clicked on occupied cell
        {
            IsHumanTurn = true; // Give turn back
            IsAiThinking = false;
        }
    }

    private void OnMoveMade(object? sender, MoveMadeEventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            Board = e.Board;
            OnPropertyChanged(nameof(Board));

            if (e.IsAi)
            {
                IsAiThinking = false; // AI finished
                LastAiMove = e.Move.Point;
                IsHumanTurn = true;
                StatusText = "Your turn (Player X).";

                var stats = e.Stats;

                if (stats != null)
                {
                    StatusText +=
                        $" AI took {stats.LastIterMs:F2} ms, evaluated {stats.Nodes:N0} nodes, reached depth {stats.DepthReached}, {stats.NodesPerSecond:N0} nodes/sec.";
                }
            }
        });
    }

    private void OnGameEnded(object? sender, GameEndedEventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged(nameof(Board));
            IsGameOver = true;
            IsHumanTurn = false;
            IsAiThinking = false;
            EndMessage = e.Winner == _aiSide ? "AI wins. Better luck next time!" : "Congratulations – YOU win!";
            ShowEndOverlay = true;
            StatusText = "Game finished – press Play Again to start a new one.";
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _gameController.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}