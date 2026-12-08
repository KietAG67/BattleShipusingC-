using System;
using System.Windows.Controls;
using BattleShip.Wpf.ViewModels;

namespace BattleShip.Wpf.Views;

public partial class LoadingView : UserControl
{
    private readonly LoadingViewModel _viewModel = new();

    public event EventHandler? Completed;

    public LoadingView()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.Completed += (_, _) => Completed?.Invoke(this, EventArgs.Empty);
        Loaded += (_, _) => _viewModel.Start();
        Unloaded += (_, _) => _viewModel.Stop();
    }
}
