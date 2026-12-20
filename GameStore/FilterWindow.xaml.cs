using GameStore.Scripts.Models;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GameStore;

/// <summary>
/// Універсальне вікно фільтра. Поля будуються автоматично за списком FilterField розділу:
/// галочки для Choice та два поля «від / до» для діапазонів.
/// Вікно відкривається із раніше введеними значеннями; результат - у властивості Result.
/// </summary>
public partial class FilterWindow : Window
{
    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    private readonly List<FieldControls> _controls = new();

    /// <summary>Нові значення фільтра (діє після закриття вікна кнопкою OK).</summary>
    public FilterState Result { get; private set; }

    public FilterWindow(string sectionName,
                        IReadOnlyList<FilterField> fields,
                        FilterState current,
                        IReadOnlyDictionary<string, List<FilterOption>> options)
    {
        InitializeComponent();
        TitleText.Text = "Фільтр · " + sectionName;
        Result = current;

        foreach (FilterField field in fields)
        {
            FilterValue value = current.Get(field.Key);
            var controls = new FieldControls(field);
            _controls.Add(controls);

            if (field.Kind == FilterKind.Choice || field.Kind == FilterKind.TextChoice)
            {
                FieldsPanel.Children.Add(CreateHeader(field.Label, null));

                var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
                if (options.TryGetValue(field.Key, out List<FilterOption>? list))
                {
                    foreach (FilterOption option in list)
                    {
                        var box = new CheckBox
                        {
                            Content = option.Text,
                            Style = (Style)FindResource("ChipCheck"),
                            IsChecked = field.Kind == FilterKind.TextChoice
                                ? value.SelectedText.Contains(option.Text)
                                : value.Selected.Contains(option.Id)
                        };
                        wrap.Children.Add(box);
                        controls.Boxes.Add((box, option.Id));
                    }
                }

                FieldsPanel.Children.Add(wrap);
            }
            else
            {
                bool isDate = field.Kind == FilterKind.DateRange;
                FieldsPanel.Children.Add(CreateHeader(field.Label, isDate ? "дд.мм.рррр" : null));

                (TextBox min, TextBox max, Grid row) = CreateRangeRow();
                controls.Min = min;
                controls.Max = max;

                if (isDate)
                {
                    min.Text = value.DateMin?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
                    max.Text = value.DateMax?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
                }
                else
                {
                    min.Text = value.NumMin?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
                    max.Text = value.NumMax?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
                }

                FieldsPanel.Children.Add(row);
            }
        }
    }

    // Кнопки

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var state = new FilterState();

        foreach (FieldControls controls in _controls)
        {
            FilterField field = controls.Field;
            FilterValue value = state.Get(field.Key);

            if (field.Kind == FilterKind.Choice || field.Kind == FilterKind.TextChoice)
            {
                foreach ((CheckBox box, int id) in controls.Boxes)
                {
                    if (box.IsChecked != true) continue;

                    if (field.Kind == FilterKind.TextChoice)
                        value.SelectedText.Add(box.Content?.ToString() ?? string.Empty);
                    else
                        value.Selected.Add(id);
                }
            }
            else if (field.Kind == FilterKind.NumberRange)
            {
                if (!TryParseNumber(controls.Min!.Text, out decimal? min) ||
                    !TryParseNumber(controls.Max!.Text, out decimal? max))
                {
                    ErrorText.Text = $"Поле «{field.Label}»: введіть число (наприклад, 599 або 599.50).";
                    return;
                }

                if (min < 0 || max < 0)
                {
                    ErrorText.Text = $"Поле «{field.Label}»: значення не може бути від’ємним.";
                    return;
                }

                if (min > max)
                {
                    ErrorText.Text = $"Поле «{field.Label}»: нижня межа більша за верхню.";
                    return;
                }

                value.NumMin = min;
                value.NumMax = max;
            }
            else
            {
                if (!TryParseDate(controls.Min!.Text, out DateTime? min) ||
                    !TryParseDate(controls.Max!.Text, out DateTime? max))
                {
                    ErrorText.Text = $"Поле «{field.Label}»: введіть дату у форматі дд.мм.рррр.";
                    return;
                }

                if (min > max)
                {
                    ErrorText.Text = $"Поле «{field.Label}»: початкова дата пізніша за кінцеву.";
                    return;
                }

                value.DateMin = min;
                value.DateMax = max;
            }
        }

        Result = state;
        DialogResult = true;
    }

    /// <summary>Очищає поля у вікні (сам фільтр у списку знімається кнопкою «Зняти фільтр»).</summary>
    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        foreach (FieldControls controls in _controls)
        {
            foreach ((CheckBox box, _) in controls.Boxes)
            {
                box.IsChecked = false;
            }

            if (controls.Min != null) controls.Min.Text = string.Empty;
            if (controls.Max != null) controls.Max.Text = string.Empty;
        }

        ErrorText.Text = string.Empty;
    }

    // Побудова елементів

    private static TextBlock CreateHeader(string label, string? hint)
    {
        var header = new TextBlock
        {
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8)
        };
        header.Inlines.Add(new Run(label));

        if (hint != null)
        {
            header.Inlines.Add(new Run("   " + hint)
            {
                FontWeight = FontWeights.Normal,
                FontSize = 12,
                Foreground = (Brush)Application.Current.FindResource("MutedBrush")
            });
        }

        return header;
    }

    private (TextBox Min, TextBox Max, Grid Row) CreateRangeRow()
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 20) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        row.Children.Add(CreateRangeLabel("від", 0, new Thickness(0, 0, 8, 0)));
        TextBox min = CreateInput(1);
        row.Children.Add(min);

        row.Children.Add(CreateRangeLabel("до", 2, new Thickness(14, 0, 8, 0)));
        TextBox max = CreateInput(3);
        row.Children.Add(max);

        return (min, max, row);
    }

    private static TextBlock CreateRangeLabel(string text, int column, Thickness margin)
    {
        var label = new TextBlock
        {
            Text = text,
            Margin = margin,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (Brush)Application.Current.FindResource("MutedBrush")
        };
        Grid.SetColumn(label, column);
        return label;
    }

    private TextBox CreateInput(int column)
    {
        var box = new TextBox { Style = (Style)FindResource("InputBox") };
        Grid.SetColumn(box, column);
        return box;
    }

    // Розбір введеного

    /// <summary>Порожній рядок - межі немає (true, value = null); некоректне число - false.</summary>
    private static bool TryParseNumber(string text, out decimal? value)
    {
        value = null;
        text = text.Trim();
        if (text.Length == 0) return true;

        if (!decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number,
                              CultureInfo.InvariantCulture, out decimal number))
        {
            return false;
        }

        value = number;
        return true;
    }

    private static bool TryParseDate(string text, out DateTime? value)
    {
        value = null;
        text = text.Trim();
        if (text.Length == 0) return true;

        if (!DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out DateTime date))
        {
            return false;
        }

        value = date;
        return true;
    }

    /// <summary>Елементи керування одного поля фільтра.</summary>
    private sealed class FieldControls
    {
        public FieldControls(FilterField field)
        {
            Field = field;
        }

        public FilterField Field { get; }
        public List<(CheckBox Box, int Id)> Boxes { get; } = new();
        public TextBox? Min { get; set; }
        public TextBox? Max { get; set; }
    }
}
