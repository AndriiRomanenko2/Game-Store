using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GameStore;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, ListSection> _sections =
        SectionRegistry.CreateAll().ToDictionary(s => s.Name);

    private ListSection? _section;
    private SortOption? _sort;
    private List<ListRow> _rows = new();
    private string _baseSubtitle = string.Empty;

    /// <summary>Задача поточної загрузки раздела. Используется для навигации «клик по связанному».</summary>
    private Task _activeLoad = Task.CompletedTask;

    public MainWindow()
    {
        InitializeComponent();

        Resources.MergedDictionaries.Add(
            new ResourceDictionary { Source = new Uri("GenericTemplates.xaml", UriKind.Relative) });

        NavList.SelectionChanged += NavList_SelectionChanged;
        InitSearch();
        InitSort();
        InitEdit();

        Loaded += async (_, _) => await OpenSectionAsync(CurrentMenuName());
    }

    private string CurrentMenuName() =>
        (NavList.SelectedItem as ListBoxItem)?.Content?.ToString() ?? string.Empty;

    private async void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavList.SelectedItem is not ListBoxItem item) return;
        _activeLoad = OpenSectionAsync(item.Content?.ToString() ?? string.Empty);
        await _activeLoad;
    }

    private async Task OpenSectionAsync(string name)
    {
        PageTitle.Text = name;
        SearchBox.Text = string.Empty;
        ClearMatches();

        if (!_sections.TryGetValue(name, out ListSection? section))
        {
            _section = null;
            _sort = null;
            _rows = new List<ListRow>();
            ItemsList.ItemsSource = null;
            ItemsList.ItemTemplate = null;
            DetailsHost.ContentTemplate = null;
            SearchPlaceholder.Text = "Пошук…";
            SortButton.IsEnabled = false;
            SortButton.Content = "Сортування";
            UpdateFilterButtons();
            UpdateEditButtons();
            //_baseSubtitle = "Цей розділ буде реалізовано на наступних кроках";
            RefreshSubtitle();
            return;
        }

        _section = section;
        _sort = section.DefaultSort;

        ItemsList.ItemTemplate = (DataTemplate)FindResource(section.RowTemplate);
        DetailsHost.ContentTemplate = (DataTemplate)FindResource(section.DetailsTemplate);
        SearchPlaceholder.Text = section.SearchHint;
        SortButton.IsEnabled = true;
        BuildSortMenu(section);
        UpdateFilterButtons();
        UpdateEditButtons();

        await LoadRowsAsync();
    }

    /// <summary>
    /// Шаблон «перезавнтажити екран», один для всіх розділів.
    /// Просто каже конекретному обраному розділу "Піди і візьми необхідні для тебе дані"
    /// </summary>
    private async Task LoadRowsAsync(int? keepSelectedId = null)
    {
        ListSection? section = _section; //current section
        SortOption? sort = _sort; //current sort option
        if (section is null || sort is null) return;

        try
        {
            List<ListRow> rows = await section.LoadAsync(sort, CurrentFilter()); //ask section to get the data by it's own

            if (!ReferenceEquals(section, _section)) return; //if while waiting sectuin changed than abort the resylt

            //fill section's rows
            _rows = rows;
            ItemsList.ItemsSource = _rows;

            //find the saved selected id and select it as current selection again
            ListRow? selected = keepSelectedId.HasValue
                ? _rows.FirstOrDefault(r => r.Id == keepSelectedId.Value)
                : null;
            selected ??= _rows.FirstOrDefault(); //if not found than default is first element

            ItemsList.SelectedItem = selected; //make it as selected
            if (selected != null) ItemsList.ScrollIntoView(selected); //scroll the list to the selected element

            //update string about amount
            _baseSubtitle = section.Caption + " · " + RecordsText(_rows.Count)
                            + (CurrentFilter().IsEmpty ? string.Empty : " · фільтр застосовано");
            ClearMatches();
            RefreshSubtitle();
            SetStatus(true, "● PostgreSQL · game_store_db · підключено");

            await ApplySearchAsync(false); //if something in search - update rows again
        }
        catch (Exception ex)
        {
            ItemsList.ItemsSource = null;
            _baseSubtitle = "Не вдалося завантажити дані";
            RefreshSubtitle();
            ShowError(ex);
        }
    }

    private void RefreshSubtitle()
    {
        string text = _baseSubtitle;

        if (_section != null && SearchBox.Text.Trim().Length > 0)
        {
            text += _matches.Count > 0
                ? " · знайдено: " + _matches.Count
                : " · нічого не знайдено";
        }

        PageSubtitle.Text = text;
    }

    private void ShowError(Exception ex)
    {
        SetStatus(false, "● Помилка роботи з БД");
        MessageBox.Show(ex.Message, "Помилка роботи з базою даних",
                        MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void SetStatus(bool ok, string text)
    {
        StatusText.Text = text;
        StatusText.Foreground = (Brush)FindResource(ok ? "SuccessBrush" : "DangerBrush");
    }

    private static string RecordsText(int n)
    {
        int last = n % 10;
        int lastTwo = n % 100;

        if (lastTwo is >= 11 and <= 14) return n + " записів";

        return last switch
        {
            1 => n + " запис",
            2 or 3 or 4 => n + " записи",
            _ => n + " записів"
        };
    }

    private async void OpenSaleButton_Click(object sender, RoutedEventArgs e)
    => await OpenSaleAsync();
}