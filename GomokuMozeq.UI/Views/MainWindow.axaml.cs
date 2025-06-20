using Avalonia;
using Avalonia.Controls;
using GomokuMozeq.UI.Controls;
using GomokuMozeq.UI.ViewModels;
using System;
using Avalonia.Input;

namespace GomokuMozeq.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnBoardCellClicked(object? sender, CellClickedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            if (viewModel.HumanMoveCommand.CanExecute(e.Point))
            {
                await viewModel.HumanMoveCommand.ExecuteAsync(e.Point);
            }
        }
    }
}