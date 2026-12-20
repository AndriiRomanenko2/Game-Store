using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GameStore;

public partial class MainWindow
{
    private void InitEdit()
    {
        ItemsList.SelectionChanged += ItemsList_SelectionChanged;
        ItemsList.MouseDoubleClick += ItemsList_MouseDoubleClick;

        // Ловим подвійний клік у панелі деталей (там, де міні-списки пов'язаних записів)
        DetailsHost.AddHandler(UIElement.MouseLeftButtonDownEvent,
            new MouseButtonEventHandler(DetailsHost_MouseLeftButtonDown), handledEventsToo: true);

        UpdateEditButtons();
    }

    /// <summary>Оновлює кнопки та підгружає міні-списки пов'язаних записів.</summary>
    private async void ItemsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateEditButtons();
        UpdateContextActions();

        if (ItemsList.SelectedItem is ListRow row && _section is not null)
        {
            try { await _section.EnsureRelatedLoadedAsync(row); }
            catch (Exception ex) { ShowError(ex); }
        }
    }

    private void UpdateEditButtons()
    {
        bool canEdit = _section is { CanEdit: true };
        bool hasSelection = ItemsList.SelectedItem is ListRow;

        AddButton.IsEnabled = canEdit;
        EditButton.IsEnabled = canEdit && hasSelection;
        DeleteButton.IsEnabled = canEdit && hasSelection;
    }

    private void UpdateContextActions()
    {
        ContextActionButton.Visibility = Visibility.Collapsed;
        ContextActionButton.Tag = null; // тут зберінаємо Id запису

        if (_section is null || ItemsList.SelectedItem is not ListRow row) return;

        switch (_section.Name)
        {
            case "Покупці":
                ContextActionButton.Content = "Оформити продаж цьому покупцю";
                ContextActionButton.Tag = new Tuple<string, int>("Customer", row.Id);
                ContextActionButton.Visibility = Visibility.Visible;
                break;

            case "Ігри":
                ContextActionButton.Content = "Продати ключ цієї гри";
                ContextActionButton.Tag = new Tuple<string, int>("Game", row.Id);
                ContextActionButton.Visibility = Visibility.Visible;
                break;

            case "Продажі":
                ContextActionButton.Content = "Надрукувати чек";
                ContextActionButton.Tag = new Tuple<string, int>("Sale", row.Id);
                ContextActionButton.Visibility = Visibility.Visible;
                break;

            case "Поставки":
                ContextActionButton.Content = "Надрукувати накладну";
                ContextActionButton.Tag = new Tuple<string, int>("Supply", row.Id);
                ContextActionButton.Visibility = Visibility.Visible;
                break;
        }
    }

    private async void ContextActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (ContextActionButton.Tag is not Tuple<string, int> ctx) return;
        (string action, int id) = ctx;

        if (action == "Customer")
        {
            await OpenSaleAsync(customerId: id);
        }
        else if (action == "Game")
        {
            await SellGameAsync(id);
        }
        else if (action == "Sale")
        {
            try
            {
                string path = await ReportService.CreateReceiptAsync(id);
                ReportService.Open(path);
            }
            catch (Exception ex) { ShowError(ex); }
        }
        else if (action == "Supply")
        {
            try
            {
                string path = await ReportService.CreateSupplyInvoiceAsync(id);
                ReportService.Open(path);
            }
            catch (Exception ex) { ShowError(ex); }
        }
    }

    private void ItemsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!EditButton.IsEnabled) return;
        if (e.OriginalSource is not DependencyObject source) return;
        if (ItemsControl.ContainerFromElement(ItemsList, source) is not ListBoxItem) return;

        EditButton_Click(sender, e);
    }

    // Навігація з міні-списку

    private async void DetailsHost_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;

        RelatedItem? item = FindRelatedItem(e.OriginalSource as DependencyObject);
        if (item is null || string.IsNullOrEmpty(item.TargetSection)) return;

        e.Handled = true;
        await NavigateToRelatedAsync(item);
    }

    /// <summary>Іде вгору по візуальному дереву й шукає FrameworkElement із Tag = RelatedItem.</summary>
    private static RelatedItem? FindRelatedItem(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is FrameworkElement fe && fe.Tag is RelatedItem item) return item;
            source = VisualTreeHelper.GetParent(source);
        }
        return null;
    }

    /// <summary>
    /// Перемикає розділ на TargetSection, чекає завантаження і виділяє рядок з потрібним Id.
    /// </summary>
    private async Task NavigateToRelatedAsync(RelatedItem item)
    {
        ListBoxItem? target = NavList.Items
            .OfType<ListBoxItem>()
            .FirstOrDefault(i => i.Content?.ToString() == item.TargetSection);

        if (target is null) return;

        if (CurrentMenuName() != item.TargetSection)
        {
            NavList.SelectedItem = target;
            try { await _activeLoad; } catch { return; }
        }

        ListRow? row = _rows.FirstOrDefault(r => r.Id == item.Id);
        if (row != null)
        {
            ItemsList.SelectedItem = row;
            ItemsList.ScrollIntoView(row);
        }
    }

    // Додати

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        ListSection? section = _section;
        if (section is null || !section.CanEdit) return;

        int? newId = null;
        bool saved = await ShowEditDialogAsync(section, section.NewTitle, section.NewForm(),
            async data => { newId = await section.InsertAsync(data); });

        if (saved) await LoadRowsAsync(newId);
    }

    // Редагувати

    private async void EditButton_Click(object sender, RoutedEventArgs e)
    {
        ListSection? section = _section;
        if (section is null || !section.CanEdit || ItemsList.SelectedItem is not ListRow row) return;

        try
        {
            FormData current = await section.LoadFormAsync(row.Id);
            bool saved = await ShowEditDialogAsync(section, section.EditTitle, current,
                data => section.UpdateAsync(row.Id, data));

            if (saved) await LoadRowsAsync(row.Id);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    // Видалити

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        ListSection? section = _section;
        if (section is null || !section.CanEdit || ItemsList.SelectedItem is not ListRow row) return;

        MessageBoxResult answer = MessageBox.Show(
            "Видалити «" + row.DisplayName + "»?\nЦю дію не можна скасувати.",
            "Підтвердження видалення",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);

        if (answer != MessageBoxResult.Yes) return;

        try
        {
            await section.DeleteAsync(row.Id);
        }
        catch (Exception ex)
        {
            string message = DbErrors.Describe(ex,
                labels: null,
                deleting: true,
                entityLabel: section.EntityLabel,
                entityName: row.DisplayName);

            MessageBox.Show(message, "Видалення неможливе",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int index = ItemsList.SelectedIndex;
        await LoadRowsAsync(null);
        if (ItemsList.Items.Count > 0)
        {
            ItemsList.SelectedIndex = Math.Min(Math.Max(index, 0), ItemsList.Items.Count - 1);
        }
    }

    // Допоміжне

    private async Task<bool> ShowEditDialogAsync(ListSection section, string title, FormData initial,
                                                 Func<FormData, Task> save)
    {
        try
        {
            Dictionary<string, List<FilterOption>> options = await LoadFormOptionsAsync(section.FormFields);

            var dialog = new EditWindow(title, section.FormFields, initial, options, save,
            // Передаеємо функцію поіску секції по імені
            name => _sections.TryGetValue(name, out ListSection? s) ? s : null,
            section.CustomValidator)
            {
                Owner = this
            };

            return dialog.ShowDialog() == true;
        }
        catch (Exception ex)
        {
            ShowError(ex);
            return false;
        }
    }

    private static async Task<Dictionary<string, List<FilterOption>>> LoadFormOptionsAsync(
        IReadOnlyList<FormField> fields)
    {
        var options = new Dictionary<string, List<FilterOption>>();

        foreach (FormField field in fields)
        {
            bool needsOptions = field.Kind == FormKind.Lookup || field.Kind == FormKind.MultiLookup;
            if (needsOptions && field.LoadOptions != null)
            {
                options[field.Key] = await field.LoadOptions();
            }
        }

        return options;
    }
}