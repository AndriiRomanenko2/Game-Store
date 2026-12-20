using System.Collections.ObjectModel;
using System.ComponentModel;

namespace GameStore.Scripts.Models;

/// <summary>
/// Один елемент міні-списку пов'язаних записів (напр. гра у каталозі розробника).
/// </summary>
public class RelatedItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>
    /// Розділ, у який переходити при подвійному кліку (напр. «Ігри»).
    /// Порожній рядок — перехід вимкнено.
    /// </summary>
    public string TargetSection { get; init; } = string.Empty;
}

/// <summary>
/// Міні-список пов'язаних записів із пошуком на клієнті.
/// Лежить у GenericRow.RelatedLists і рендериться у GenericDetailsTemplate.
/// </summary>
public class RelatedListVm : INotifyPropertyChanged
{
    private readonly List<RelatedItem> _all;
    private string _filter = string.Empty;

    public string Label { get; }

    /// <summary>Відфільтровані елементи — те, що бачить користувач.</summary>
    public ObservableCollection<RelatedItem> Visible { get; } = new();

    public RelatedListVm(string label, IEnumerable<RelatedItem> items)
    {
        Label = label;
        _all = items.ToList();
        Refresh();
    }

    public string Filter
    {
        get => _filter;
        set
        {
            if (_filter == value) return;
            _filter = value ?? string.Empty;
            Refresh();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Filter)));
        }
    }

    private void Refresh()
    {
        Visible.Clear();
        foreach (RelatedItem item in _all)
        {
            if (_filter.Length == 0
                || item.Title.Contains(_filter, StringComparison.OrdinalIgnoreCase)
                || item.Subtitle.Contains(_filter, StringComparison.OrdinalIgnoreCase))
            {
                Visible.Add(item);
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}