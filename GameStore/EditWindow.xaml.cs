using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GameStore;

public partial class EditWindow : Window
{
    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    private readonly Func<FormData, Task> _save;
    private readonly Func<string, ListSection?>? _getSection;
    private readonly Func<FormData, string?>? _customValidator;
    private readonly List<Editor> _editors = new();
    private readonly Dictionary<string, string> _labels = new();
    private bool _isInitializing = true;

    public EditWindow(string title,
                      IReadOnlyList<FormField> fields,
                      FormData initial,
                      IReadOnlyDictionary<string, List<FilterOption>> options,
                      Func<FormData, Task> save,
                      Func<string, ListSection?>? getSection = null,
                      Func<FormData, string?>? customValidator = null)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        _save = save;
        _getSection = getSection;
        _customValidator = customValidator;

        foreach (FormField field in fields)
        {
            _labels[field.Key] = field.Label;
            initial.TryGetValue(field.Key, out object? value);
            _editors.Add(CreateEditor(field, value, options));
        }

        _isInitializing = false;
        ValidateLive();
    }

    private (bool IsValid, FormData Data, List<string> Errors) CollectAndValidate()
    {
        var data = new FormData();
        var errors = new List<string>();

        foreach (Editor editor in _editors)
        {
            (object? value, string? error) = editor.Read();
            if (error != null)
            {
                errors.Add("«" + editor.Field.Label + "»: " + error);
            }
            else
            {
                data[editor.Field.Key] = value;
            }
        }

        if (errors.Count == 0 && _customValidator != null)
        {
            string? customError = _customValidator(data);
            if (!string.IsNullOrWhiteSpace(customError))
            {
                errors.Add(customError);
            }
        }

        return (errors.Count == 0, data, errors);
    }

    private void ValidateLive()
    {
        if (_isInitializing) return;

        (bool isValid, _, List<string> errors) = CollectAndValidate();
        ErrorText.Text = isValid ? string.Empty : string.Join("\n", errors);
        SaveButton.IsEnabled = isValid;
    }

    // Збереження

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        (bool isValid, FormData data, List<string> errors) = CollectAndValidate();
        if (!isValid)
        {
            ErrorText.Text = string.Join("\n", errors);
            SaveButton.IsEnabled = false;
            return;
        }

        ErrorText.Text = string.Empty;
        SaveButton.IsEnabled = false;

        try
        {
            await _save(data);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = DbErrors.Describe(ex, _labels);
            ValidateLive();
        }
    }

    // Побудова елементів

    private Editor CreateEditor(FormField field, object? initial,
                                IReadOnlyDictionary<string, List<FilterOption>> options)
    {
        switch (field.Kind)
        {
            case FormKind.Bool:
                {
                    var check = new CheckBox
                    {
                        Content = field.Label,
                        Style = (Style)FindResource("ChipCheck"),
                        IsChecked = initial is true,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 0, 0, 18)
                    };
                    check.Click += (_, _) => ValidateLive();
                    FieldsPanel.Children.Add(check);

                    return new Editor(field, () => Ok(check.IsChecked == true));
                }

            case FormKind.Text:
            case FormKind.LongText:
                {
                    AddHeader(field);
                    TextBox box = AddInput(initial as string ?? string.Empty);

                    if (field.Kind == FormKind.LongText)
                    {
                        box.AcceptsReturn = true;
                        box.TextWrapping = TextWrapping.Wrap;
                        box.MinHeight = 92;
                        box.MaxHeight = 220;
                        box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                        box.VerticalContentAlignment = VerticalAlignment.Top;
                    }

                    box.TextChanged += (_, _) => ValidateLive();

                    return new Editor(field, () =>
                    {
                        string text = box.Text.Trim();
                        if (text.Length == 0)
                        {
                            return field.Required ? Fail("обов’язкове поле") : Ok(null);
                        }

                        if (field.Key == "key_code" && !KeyCode.IsValid(text))
                        {
                            string? keyError = KeyCode.Validate(text);
                            if (keyError != null)
                                return Fail(keyError);
                        }

                        return Ok(text);
                    });
                }

            case FormKind.Number:
                {
                    AddHeader(field);
                    TextBox box = AddInput(initial is decimal number
                        ? number.ToString("0.00", CultureInfo.InvariantCulture)
                        : string.Empty);

                    box.TextChanged += (_, _) => ValidateLive();

                    return new Editor(field, () =>
                    {
                        string text = box.Text.Trim();
                        if (text.Length == 0)
                        {
                            return field.Required ? Fail("обов’язкове поле") : Ok(null);
                        }

                        if (!decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number,
                                              CultureInfo.InvariantCulture, out decimal parsed))
                        {
                            return Fail("введіть число, наприклад 599 або 599.50");
                        }

                        if (parsed < 0) return Fail("значення не може бути від’ємним");

                        return Ok(parsed);
                    });
                }

            case FormKind.Date:
                {
                    AddHeader(field);
                    TextBox box = AddInput(initial is DateTime date
                        ? date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
                        : string.Empty);

                    box.TextChanged += (_, _) => ValidateLive();

                    return new Editor(field, () =>
                    {
                        string text = box.Text.Trim();
                        if (text.Length == 0)
                        {
                            return field.Required ? Fail("обов’язкове поле") : Ok(null);
                        }

                        if (!DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture,
                                                    DateTimeStyles.None, out DateTime parsed))
                        {
                            return Fail("введіть дату у форматі дд.мм.рррр");
                        }

                        return Ok(parsed);
                    });
                }

            case FormKind.Lookup:
                {
                    AddHeader(field);
                    List<FilterOption> list = options.TryGetValue(field.Key, out List<FilterOption>? found)
                        ? found
                        : new List<FilterOption>();

                    var combo = new ComboBox
                    {
                        Style = (Style)FindResource("DarkCombo"),
                        ItemsSource = list,
                        DisplayMemberPath = "Text",
                        SelectedValuePath = "Id"
                    };
                    if (initial is int id) combo.SelectedValue = id;
                    combo.SelectionChanged += (_, _) => ValidateLive();

                    if (field.LookupSectionName != null && _getSection != null)
                    {
                        var grid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
                        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        Grid.SetColumn(combo, 0);
                        grid.Children.Add(combo);

                        var addBtn = new Button
                        {
                            Content = "+",
                            ToolTip = "Додати нового...",
                            Style = (Style)FindResource("BtnPrimary"),
                            Margin = new Thickness(6, 0, 0, 0),
                            Padding = new Thickness(12, 0, 12, 0),
                            FontSize = 16,
                            VerticalAlignment = VerticalAlignment.Stretch
                        };
                        Grid.SetColumn(addBtn, 1);
                        addBtn.Click += async (_, _) => await AddRelatedEntityAsync(field, combo);
                        grid.Children.Add(addBtn);

                        FieldsPanel.Children.Add(grid);
                    }
                    else
                    {
                        combo.Margin = new Thickness(0, 0, 0, 18);
                        FieldsPanel.Children.Add(combo);
                    }

                    return new Editor(field, () =>
                    {
                        if (combo.SelectedValue is int selected) return Ok(selected);
                        return field.Required ? Fail("оберіть значення зі списку") : Ok(null);
                    });
                }

            case FormKind.Option:
                {
                    AddHeader(field);
                    var combo = new ComboBox
                    {
                        Style = (Style)FindResource("DarkCombo"),
                        ItemsSource = field.Options ?? Array.Empty<string>(),
                        SelectedItem = initial as string,
                        Margin = new Thickness(0, 0, 0, 18)
                    };
                    combo.SelectionChanged += (_, _) => ValidateLive();
                    FieldsPanel.Children.Add(combo);

                    return new Editor(field, () =>
                    {
                        if (combo.SelectedItem is string selected) return Ok(selected);
                        return field.Required ? Fail("оберіть значення зі списку") : Ok(null);
                    });
                }

            case FormKind.MultiLookup:
                {
                    AddHeader(field);
                    HashSet<int> chosen = initial as HashSet<int> ?? new HashSet<int>();

                    var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
                    var boxes = new List<(CheckBox Box, int Id)>();

                    if (options.TryGetValue(field.Key, out List<FilterOption>? list))
                    {
                        foreach (FilterOption option in list)
                        {
                            var box = new CheckBox
                            {
                                Content = option.Text,
                                Style = (Style)FindResource("ChipCheck"),
                                IsChecked = chosen.Contains(option.Id)
                            };
                            box.Click += (_, _) => ValidateLive();
                            wrap.Children.Add(box);
                            boxes.Add((box, option.Id));
                        }
                    }

                    FieldsPanel.Children.Add(wrap);

                    return new Editor(field, () =>
                    {
                        var ids = new HashSet<int>();
                        foreach ((CheckBox box, int id) in boxes)
                        {
                            if (box.IsChecked == true) ids.Add(id);
                        }

                        if (ids.Count == 0 && field.Required) return Fail("оберіть хоча б одне значення");
                        return Ok(ids);
                    });
                }

            default:
                throw new NotSupportedException("Невідомий тип поля: " + field.Kind);
        }
    }

    private async Task AddRelatedEntityAsync(FormField field, ComboBox combo)
    {
        if (_getSection == null || field.LookupSectionName == null) return;
        ListSection? section = _getSection(field.LookupSectionName);
        if (section == null) return;

        int? newId = null;
        try
        {
            FormData newData = section.NewForm();
            Dictionary<string, List<FilterOption>> newOptions = new();

            foreach (FormField f in section.FormFields)
            {
                if ((f.Kind == FormKind.Lookup || f.Kind == FormKind.MultiLookup) && f.LoadOptions != null)
                {
                    newOptions[f.Key] = await f.LoadOptions();
                }
            }

            var dialog = new EditWindow(section.NewTitle, section.FormFields, newData, newOptions,
                async data => { newId = await section.InsertAsync(data); }, _getSection)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true && newId.HasValue)
            {
                if (field.LoadOptions != null)
                {
                    var updatedOptions = await field.LoadOptions();
                    combo.ItemsSource = updatedOptions;
                    combo.SelectedValue = newId.Value;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(DbErrors.Describe(ex), "Помилка створення", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            ValidateLive();
        }
    }

    private void AddHeader(FormField field)
    {
        var header = new TextBlock
        {
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 6)
        };
        header.Inlines.Add(new Run(field.Label));

        if (field.Required)
        {
            header.Inlines.Add(new Run(" *")
            {
                Foreground = (Brush)Application.Current.FindResource("AccentBrush")
            });
        }

        if (field.Kind == FormKind.Date || field.Hint != null)
        {
            header.Inlines.Add(new Run("   " + (field.Hint ?? "дд.мм.рррр"))
            {
                FontWeight = FontWeights.Normal,
                FontSize = 12,
                Foreground = (Brush)Application.Current.FindResource("MutedBrush")
            });
        }

        FieldsPanel.Children.Add(header);
    }

    private TextBox AddInput(string text)
    {
        var box = new TextBox
        {
            Style = (Style)FindResource("InputBox"),
            Text = text,
            Margin = new Thickness(0, 0, 0, 18)
        };
        FieldsPanel.Children.Add(box);
        return box;
    }

    private static (object? Value, string? Error) Ok(object? value) => (value, null);
    private static (object? Value, string? Error) Fail(string error) => (null, error);

    private sealed class Editor
    {
        public Editor(FormField field, Func<(object? Value, string? Error)> read)
        {
            Field = field;
            Read = read;
        }

        public FormField Field { get; }
        public Func<(object? Value, string? Error)> Read { get; }
    }
}