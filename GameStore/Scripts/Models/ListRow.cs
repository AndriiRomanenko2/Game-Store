using System.ComponentModel;

namespace GameStore.Scripts.Models;

/// <summary>
/// Базовий клас для будь-якого рядка списку (гра, ключ, покупець, ...).
/// Має ідентифікатор і ознаку «знайдено пошуком» (за нею рядок підсвічується).
/// </summary>
public abstract class ListRow : INotifyPropertyChanged
{
    public abstract int Id { get; }

    /// <summary>Назва запису для повідомлень (наприклад, у підтвердженні видалення).</summary>
    public abstract string DisplayName { get; }

    private bool _isMatch;

    public bool IsMatch
    {
        get => _isMatch;
        set
        {
            if (_isMatch == value) return;
            _isMatch = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMatch)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
