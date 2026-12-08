using System;
using System.Windows;
using System.Windows.Controls;
using BattleShip.Wpf.Services;
using BattleShip.Wpf.ViewModels;

namespace BattleShip.Wpf.Views;

public partial class SettingsView : UserControl
{
    private readonly SettingsViewModel _viewModel = new();

    public event EventHandler? BackRequested;

    public SettingsView()
    {
        SettingsService.ApplyLanguage();
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void Back_Click(object sender, RoutedEventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);

    private void Reset_Click(object sender, RoutedEventArgs e) => _viewModel.Reset();
}
