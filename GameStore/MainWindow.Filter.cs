using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;

namespace GameStore;

// Фільтр: універсальний. Розділ лише оголошує поля (ListSection.FilterFields),
// діалог (FilterWindow) будується за ними автоматично, а умови WHERE формує FilterSql.
// Для кожного розділу фільтр запам'ятовується окремо.
public partial class MainWindow
{
    private readonly Dictionary<string, FilterState> _filters = new();

    /// <summary>Фільтр поточного розділу (створюється порожнім, якщо ще не було).</summary>
    private FilterState CurrentFilter()
    {
        string key = _section?.Name ?? string.Empty;

        if (!_filters.TryGetValue(key, out FilterState? filter))
        {
            filter = new FilterState();
            _filters[key] = filter;
        }

        return filter;
    }

    /// <summary>«Накласти фільтр» доступний, якщо в розділу є поля фільтра; «Зняти фільтр» - коли фільтр накладено.</summary>
    private void UpdateFilterButtons()
    {
        FilterButton.IsEnabled = _section != null && _section.FilterFields.Count > 0;
        ResetFilterButton.IsEnabled = _section != null && !CurrentFilter().IsEmpty;
    }

    private async void FilterButton_Click(object sender, RoutedEventArgs e)
    {
        ListSection? section = _section;
        if (section is null) return;

        try
        {
            // Варіанти для списків вибору (жанри, видавці, ...) завантажуємо щоразу, щоб вони були актуальні
            var options = new Dictionary<string, List<FilterOption>>();
            foreach (FilterField field in section.FilterFields)
            {
                if (field.Kind != FilterKind.Choice && field.Kind != FilterKind.TextChoice) continue;

                options[field.Key] = field.LoadOptions is null
                    ? new List<FilterOption>()
                    : await field.LoadOptions();
            }

            // Діалог відкривається зі збереженими значеннями (при першому відкритті все порожнє)
            var dialog = new FilterWindow(section.Name, section.FilterFields, CurrentFilter(), options)
            {
                Owner = this
            };

            if (dialog.ShowDialog() != true) return;

            _filters[section.Name] = dialog.Result;
            UpdateFilterButtons();
            await LoadRowsAsync((ItemsList.SelectedItem as ListRow)?.Id);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void ResetFilterButton_Click(object sender, RoutedEventArgs e)
    {
        if (_section is null || CurrentFilter().IsEmpty) return;

        // Нова порожня копія: у діалозі теж усе буде скинуто
        _filters[_section.Name] = new FilterState();
        UpdateFilterButtons();
        await LoadRowsAsync((ItemsList.SelectedItem as ListRow)?.Id);
    }
}
