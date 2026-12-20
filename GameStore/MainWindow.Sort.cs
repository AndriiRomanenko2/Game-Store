using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;
using System.Windows.Controls;

namespace GameStore;

// Сортування: меню будується автоматично з ListSection.SortFields
// (кожне поле у двох напрямках), тож працює з будь-яким розділом.
public partial class MainWindow
{
    private bool _buildingSortMenu;   // true, поки меню перебудовується (щоб не реагувати на зміну вибору)

    private void InitSort()
    {
        SortList.SelectionChanged += SortList_SelectionChanged;
    }

    /// <summary>Будує меню сортування для розділу: кожне поле у двох напрямках.</summary>
    private void BuildSortMenu(ListSection section)
    {
        _buildingSortMenu = true;

        SortList.Items.Clear();
        foreach (SortField field in section.SortFields)
        {
            foreach (bool descending in new[] { false, true })
            {
                var option = new SortOption(field, descending);
                SortList.Items.Add(new ListBoxItem { Content = option.Label, Tag = option });
            }
        }

        // Перший пункт = сортування за замовчуванням
        SortList.SelectedIndex = 0;
        SortButton.Content = "Сортування: " + section.DefaultSort.ShortLabel;

        _buildingSortMenu = false;
    }

    private void SortButton_Click(object sender, RoutedEventArgs e)
    {
        SortPopup.IsOpen = true;
    }

    private async void SortList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_buildingSortMenu) return;
        if (SortList.SelectedItem is not ListBoxItem { Tag: SortOption option }) return;

        _sort = option;
        SortButton.Content = "Сортування: " + option.ShortLabel;
        SortPopup.IsOpen = false;

        // Перезавантажуємо список у новому порядку, залишаючи вибраний запис
        await LoadRowsAsync((ItemsList.SelectedItem as ListRow)?.Id);
    }
}
