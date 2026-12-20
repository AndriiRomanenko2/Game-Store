using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace GameStore;

// Пошук: працює з будь-яким розділом через ListSection.SearchIdsAsync.
// Знайдені рядки підсвічуються (IsMatch) і піднімаються нагору списку.
// Решта рядків нікуди не зникають: вони йдуть нижче в тому ж порядку, що й раніше.
public partial class MainWindow
{
    private readonly List<ListRow> _matches = new();   // рядки, знайдені пошуком (у порядку списку)
    private int _matchPos = -1;                        // позиція поточного збігу

    // Пошук запускається через 300 мс після останнього натискання клавіші
    private readonly DispatcherTimer _searchTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };

    private void InitSearch()
    {
        SearchBox.TextChanged += SearchBox_TextChanged;
        SearchBox.KeyDown += SearchBox_KeyDown;
        _searchTimer.Tick += async (_, _) =>
        {
            _searchTimer.Stop();
            await ApplySearchAsync(true);
        };
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        // Enter: перейти до наступного знайденого рядка
        if (e.Key != Key.Enter || _matches.Count == 0) return;

        _matchPos = (_matchPos + 1) % _matches.Count;
        SelectCurrentMatch();
        e.Handled = true;
    }

    private async Task ApplySearchAsync(bool selectFirstMatch)
    {
        string text = SearchBox.Text.Trim();
        ListSection? section = _section;

        // Порожній пошук: знімаємо підсвічування та повертаємо звичайний порядок
        if (section is null || text.Length == 0)
        {
            ClearMatches();
            ShowRows();
            RefreshSubtitle();
            return;
        }

        List<ListRow> rowsAtStart = _rows;

        try
        {
            HashSet<int> ids = await section.SearchIdsAsync(text);

            // Поки виконувався запит, текст, розділ або список могли змінитися
            if (SearchBox.Text.Trim() != text || !ReferenceEquals(rowsAtStart, _rows)) return;

            // Старе підсвічування знімаємо лише тепер, коли є нова відповідь
            ClearMatches();

            foreach (ListRow row in _rows)
            {
                if (ids.Contains(row.Id))
                {
                    row.IsMatch = true;
                    _matches.Add(row);
                }
            }

            ShowRows();

            if (selectFirstMatch && _matches.Count > 0)
            {
                _matchPos = 0;
                SelectCurrentMatch();
            }

            RefreshSubtitle();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    /// <summary>
    /// Показує рядки: якщо є збіги, вони йдуть першими; інакше звичайний порядок.
    /// OrderByDescending стабільний, тому порядок усередині кожної групи не змінюється.
    /// </summary>
    private void ShowRows()
    {
        ListRow? selected = ItemsList.SelectedItem as ListRow;

        //якщо не потрібно рухати співпадіння на гору, тоді замінити на ItemsList.ItemsSource = _rows
        ItemsList.ItemsSource = _matches.Count > 0
            ? _rows.OrderByDescending(r => r.IsMatch).ToList()
            : _rows; 

        ItemsList.SelectedItem = selected;
        if (selected != null) ItemsList.ScrollIntoView(selected);
    }

    private void ClearMatches()
    {
        foreach (ListRow row in _rows)
        {
            row.IsMatch = false;
        }

        _matches.Clear();
        _matchPos = -1;
    }

    private void SelectCurrentMatch()
    {
        ListRow row = _matches[_matchPos];
        ItemsList.SelectedItem = row;
        ItemsList.ScrollIntoView(row);
    }
}