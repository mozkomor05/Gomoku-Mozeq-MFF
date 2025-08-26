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

    private void OnBoardCellClicked(object? sender, CellClickedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            if (viewModel.HumanMoveCommand.CanExecute(e.Point))
            {
                viewModel.HumanMoveCommand.Execute(e.Point);
            }
        }
    }
}