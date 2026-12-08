using System;
using System.ComponentModel;
using System.Windows.Threading;

namespace BattleShip.Wpf.ViewModels;

public class LoadingViewModel : INotifyPropertyChanged
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(30) };

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? Completed;

    public int Progress { get; private set; }

    public LoadingViewModel() => _timer.Tick += OnTick;

    public void Start()
    {
        if (Progress < 100) _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void OnTick(object? sender, EventArgs e)
    {
        Progress++;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));

        if (Progress < 100) return;
        _timer.Stop();
        Completed?.Invoke(this, EventArgs.Empty);
    }
}