using System.Collections.ObjectModel;

namespace GameStore.Scripts.Models;

/// <summary>Один рядок панелі деталей: підпис і значення.</summary>
public record DetailItem(string Label, string Value, bool IsWarning = false);

/// <summary>
/// Універсальний рядок списку для простих розділів (довідники, ключі, поставки, продажі).
/// Показується шаблоном GenericRowTemplate (список) та GenericDetailsTemplate (деталі).
/// </summary>
public class GenericRow : ListRow
{
    public GenericRow(int id, string title, string subtitle, string extra, string extra2,
                      bool isLocked, List<DetailItem> details, bool hasWarning = false)
    {
        Id = id;
        Title = title;
        Subtitle = subtitle;
        Extra = extra;
        Extra2 = extra2;
        IsLocked = isLocked;
        Details = details;
        HasWarning = hasWarning;
    }

    public override int Id { get; }

    public override string DisplayName => Title;

    public string Title { get; }
    public string Subtitle { get; }
    public bool HasWarning { get; }
    /// <summary>Основний текст праворуч (наприклад, сума) та дрібніший під ним.</summary>
    public string Extra { get; }
    public string Extra2 { get; }

    /// <summary>true - запис редагувати не можна (наприклад, проданий ключ).</summary>
    public bool IsLocked { get; }

    public List<DetailItem> Details { get; }

    public ObservableCollection<RelatedListVm> RelatedLists { get; } = new();
}
