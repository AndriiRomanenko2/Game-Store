using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;
using System.Windows.Controls;

namespace GameStore;

// Операції: «Оформити продаж», «Прийняти поставку» та екрани «Статистика» і «Звіти».
// Цей файл підключається сам (через OnInitialized), тож інші файли вікна змінювати не потрібно.
//   - кнопки в лівій панелі знаходяться за підписом: якщо змінити напис кнопки, змініть його і тут;
//   - пункти меню «Статистика» та «Звіти» відкривають окремі вікна, після закриття
//     підсвічування меню повертається на попередній розділ.
public partial class MainWindow
{
    private const string SaleCaption = "Оформити продаж";
    private const string SupplyCaption = "Прийняти поставку";

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        NavList.SelectionChanged += NavList_ToolsSelectionChanged;

        foreach (Button button in FindLogicalChildren<Button>(this))
        {
            string? caption = button.Content as string;
            if (caption == SupplyCaption) button.Click += SupplyButton_Click;
        }
    }

    // Продаж

    private async Task OpenSaleAsync(int? customerId = null, int? gameId = null)
    {
        Func<string, ListSection?> getSection = name =>
            _sections.TryGetValue(name, out var s) ? s : null;

        var window = new SaleWindow(customerId, gameId, getSection) { Owner = this };
        if (window.ShowDialog() != true) return;

        // Чек одразу формується й відкривається
        try
        {
            string path = await ReportService.CreateReceiptAsync(window.SaleId);
            ReportService.Open(path);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Продаж збережено, але чек сформувати не вдалося:\n" + ex.Message,
                            "Чек", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        await LoadRowsAsync((ItemsList.SelectedItem as ListRow)?.Id);
    }

    /// <summary>Продаж ключа вибраної гри. Якщо доступних ключів немає, пропонує спершу додати ключ.</summary>
    private async Task SellGameAsync(int gameId)
    {
        try
        {
            var state = await SaleRepository.GetGameAvailabilityAsync(gameId);
            if (state is null) return;

            if (!state.Value.IsReleased)
            {
                MessageBox.Show(this, "Продаж гри, яка ще не вийшла, неможливий.",
                                "Продаж неможливий", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!state.Value.IsActive)
            {
                MessageBox.Show(this, "Ця гра неактивна, тому її не можна продати.",
                                "Продаж неможливий", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (state.Value.Available == 0)
            {
                MessageBoxResult answer = MessageBox.Show(this,
                    "Для цієї гри немає доступних ключів.\n\nДодати ключ?",
                    "Немає ключів", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes);

                if (answer != MessageBoxResult.Yes) return;

                if (!_sections.TryGetValue("Ключі активації", out ListSection? keys) || !keys.CanEdit) return;

                FormData form = keys.NewForm();
                form["game_id"] = gameId;   // гра вже вибрана у формі ключа

                bool saved = await ShowEditDialogAsync(keys, keys.NewTitle, form,
                    data => keys.InsertAsync(data));
                if (!saved) return;

                // Кількість ключів у деталях гри змінилась
                await LoadRowsAsync(gameId);

                // Ключ міг бути заблокованим або простроченим: тоді продавати все одно нічого
                state = await SaleRepository.GetGameAvailabilityAsync(gameId);
                if ((state?.Available ?? 0) == 0)
                {
                    MessageBox.Show(this,
                        "Ключ додано, але він недоступний для продажу (заблокований або термін дії минув).",
                        "Немає доступних ключів", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            await OpenSaleAsync(gameId: gameId);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    // Поставка

    private async void SupplyButton_Click(object sender, RoutedEventArgs e)
    {
        var window = new SupplyWindow(name => _sections.TryGetValue(name, out var s) ? s : null) { Owner = this };
        if (window.ShowDialog() != true) return;

        MessageBoxResult answer = MessageBox.Show(
            "Поставку прийнято. Ключів додано: " + window.KeysAdded + ".\nСформувати приймальну накладну (PDF)?",
            "Поставку збережено", MessageBoxButton.YesNo, MessageBoxImage.Information);

        if (answer == MessageBoxResult.Yes)
        {
            try
            {
                string path = await ReportService.CreateSupplyInvoiceAsync(window.SupplyId);
                ReportService.Open(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Накладну сформувати не вдалося:\n" + ex.Message,
                                "Накладна", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        await LoadRowsAsync((ItemsList.SelectedItem as ListRow)?.Id);
    }

    // Статистика та звіти

    private bool _toolsReverting;

    private void NavList_ToolsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_toolsReverting) return;
        if (NavList.SelectedItem is not ListBoxItem item) return;

        string name = item.Content?.ToString() ?? string.Empty;
        if (name != "Статистика" && name != "Звіти") return;

        ListBoxItem? previous = e.RemovedItems.OfType<ListBoxItem>().FirstOrDefault();

        if (name == "Статистика")
        {
            new StatisticsWindow { Owner = this }.ShowDialog();
        }
        else
        {
            new ReportsWindow { Owner = this }.ShowDialog();
        }

        // Повертаємо підсвічування на попередній розділ (або на перший пункт меню)
        _toolsReverting = true;
        try
        {
            NavList.SelectedItem = previous ?? NavList.Items[0];
        }
        finally
        {
            _toolsReverting = false;
        }
    }

    // Допоміжне

    /// <summary>Усі елементи заданого типу в логічному дереві (для пошуку кнопок за підписом).</summary>
    private static IEnumerable<T> FindLogicalChildren<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is not DependencyObject element) continue;

            if (element is T match) yield return match;

            foreach (T inner in FindLogicalChildren<T>(element))
            {
                yield return inner;
            }
        }
    }
}
