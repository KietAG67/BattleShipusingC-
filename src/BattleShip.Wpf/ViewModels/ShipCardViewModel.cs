namespace BattleShip.Wpf.ViewModels
{
<<<<<<< HEAD
<<<<<<< HEAD
    /// <summary>Một thẻ trong bảng "Available Ships" của ảnh nền (mỗi thẻ ứng với một tàu trong Fleet.Default).</summary>
=======
=======
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    /// <summary>
    /// Một thẻ trong bảng "Available Ships" của ảnh nền. Ảnh chỉ có 4 thẻ nhưng hạm đội có 5 tàu
    /// (Fleet.Default), nên thẻ Cruiser đại diện cho 2 tàu 3 ô (Cruiser + Submarine) và hiện "x2".
    /// </summary>
<<<<<<< HEAD
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    public sealed class ShipCardViewModel : ViewModelBase
    {
        private int _placedCount;
        private bool _isSelected;

        public ShipCardViewModel(string title, params int[] fleetIndices)
        {
            Title = title;
            FleetIndices = fleetIndices;
        }

        public string Title { get; }

        /// <summary>Chỉ số các tàu trong Fleet.Default mà thẻ này đại diện.</summary>
        public int[] FleetIndices { get; }

        public int Total => FleetIndices.Length;

        public int PlacedCount
        {
            get => _placedCount;
            set
            {
                if (SetField(ref _placedCount, value))
                {
                    OnPropertyChanged(nameof(IsDone));
                    OnPropertyChanged(nameof(BadgeText));
                    OnPropertyChanged(nameof(HasBadge));
                }
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetField(ref _isSelected, value);
        }

        public bool IsDone => _placedCount >= Total;

        public string BadgeText => IsDone ? "✓" : (Total > 1 ? $"x{Total - _placedCount}" : string.Empty);

        public bool HasBadge => BadgeText.Length > 0;
    }
}
