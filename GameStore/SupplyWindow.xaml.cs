using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GameStore;

/// <summary>
/// Приймання поставки: накладна (постачальник, номер, дата, оплата) і одна або кілька
/// партій ключів (гра, платформа, регіон, ціна, коди ключів по одному в рядку).
/// Збереження виконується однією транзакцією (SupplyRepository).
/// </summary>
public partial class SupplyWindow : Window
{
    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["invoice_number"] = "Номер накладної",
        ["key_code"] = "Код ключа"
    };

    private readonly List<BatchEditor> _batches = new();
    private List<FilterOption> _games = new();
    private List<FilterOption> _platforms = new();

    public int SupplyId { get; private set; }
    public int KeysAdded { get; private set; }
    private readonly Func<string, ListSection?>? _getSection;

    public SupplyWindow(Func<string, ListSection?>? getSection = null)
    {
        InitializeComponent();
        _getSection = getSection;
        AddSupplierButton.IsEnabled = getSection != null;

        PaymentBox.ItemsSource = new[] { "Не оплачено", "Частково", "Оплачено" };
        PaymentBox.SelectedIndex = 0;

        DateBox.Text = DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        InvoiceBox.Text = "INV-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);

        SupplierBox.SelectionChanged += (_, _) => ValidateLive();
        PaymentBox.SelectionChanged += (_, _) => ValidateLive();
        InvoiceBox.TextChanged += (_, _) => ValidateLive();
        DateBox.TextChanged += (_, _) => ValidateLive();

        Loaded += async (_, _) => await LoadDataAsync();
    }

    // Завантаження

    private async Task LoadDataAsync()
    {
        try
        {
            SupplierBox.ItemsSource = await Lookups.GetOptionsAsync(
                "SELECT supplier_id, company_name FROM Suppliers ORDER BY company_name");
            _games = await Lookups.GetOptionsAsync("SELECT game_id, title FROM Games ORDER BY title");
            _platforms = await Lookups.GetOptionsAsync("SELECT platform_id, name FROM Platforms ORDER BY name");

            AddBatch();
            ValidateLive();
        }
        catch (Exception ex)
        {
            SetError(new SupplyError("", null, DbErrors.Describe(ex)));
        }
    }

    private void ValidateLive()
    {
        (bool isValid, _, _, SupplyError? error) = ValidateForm();
        SetError(error);
        SaveButton.IsEnabled = isValid;
    }

    private (bool IsValid, List<KeyBatch>? Batches, HashSet<string>? UniqueCodes, SupplyError? Error) ValidateForm()
    {
        if (SupplierBox.SelectedValue is not int)
        {
            return (false, null, null, new SupplyError("", null, "Оберіть постачальника."));
        }

        string invoice = InvoiceBox.Text.Trim();
        if (invoice.Length == 0)
        {
            return (false, null, null, new SupplyError("", null, "Вкажіть номер накладної."));
        }

        if (!DateTime.TryParseExact(DateBox.Text.Trim(), DateFormats, CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out _))
        {
            return (false, null, null, new SupplyError("", null, "Дата поставки має бути у форматі дд.мм.рррр."));
        }

        var batches = new List<KeyBatch>();
        for (int i = 0; i < _batches.Count; i++)
        {
            (KeyBatch? batch, SupplyError? error) = _batches[i].Read(i + 1);
            if (error != null || batch is null)
            {
                return (false, null, null, error ?? new SupplyError("", null, "Некоректна партія."));
            }

            batches.Add(batch);
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int bIdx = 0; bIdx < _batches.Count; bIdx++)
        {
            foreach (BatchEditor.CodeEntry entry in _batches[bIdx].ParseCodeEntries())
            {
                if (!seen.Add(entry.Code))
                {
                    int batchNum = bIdx + 1;
                    BatchEditor targetBatch = _batches[bIdx];
                    return (false, null, null, new SupplyError(
                        "Партія " + batchNum + ": код «",
                        entry.Code,
                        "» повторюється у списку ключів.",
                        () => targetBatch.FocusCode(entry)));
                }
            }
        }

        return (true, batches, seen, null);
    }

    private async void AddSupplier_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int? newId = await QuickAdd.CreateAsync(this, _getSection, "Постачальники");
            if (newId is null) return;

            SupplierBox.ItemsSource = await Lookups.GetOptionsAsync(
                "SELECT supplier_id, company_name FROM Suppliers ORDER BY company_name");
            SupplierBox.SelectedValue = newId.Value;
        }
        catch (Exception ex) { ErrorText.Text = DbErrors.Describe(ex); }
    }

    /// <summary>Додає гру й оновлює списки ігор в усіх партіях; у партії, де натиснули «+», нова гра вибирається.</summary>
    private async Task AddGameAsync(BatchEditor target)
    {
        try
        {
            int? newId = await QuickAdd.CreateAsync(this, _getSection, "Ігри");
            if (newId is null) return;

            _games = await Lookups.GetOptionsAsync("SELECT game_id, title FROM Games ORDER BY title");
            foreach (BatchEditor batch in _batches) batch.SetGames(_games);
            target.SelectGame(newId.Value);
        }
        catch (Exception ex) { ErrorText.Text = DbErrors.Describe(ex); }
    }

    private async Task AddPlatformAsync(BatchEditor target)
    {
        try
        {
            int? newId = await QuickAdd.CreateAsync(this, _getSection, "Платформи");
            if (newId is null) return;

            _platforms = await Lookups.GetOptionsAsync("SELECT platform_id, name FROM Platforms ORDER BY name");
            foreach (BatchEditor batch in _batches) batch.SetPlatforms(_platforms);
            target.SelectPlatform(newId.Value);
        }
        catch (Exception ex) { ErrorText.Text = DbErrors.Describe(ex); }
    }

    // Партії

    private void AddBatch_Click(object sender, RoutedEventArgs e) => AddBatch();

    private void AddBatch()
    {
        var batch = new BatchEditor(this, _games, _platforms);

        batch.RemoveButton.Click += (_, _) =>
        {
            if (_batches.Count <= 1)
            {
                SetError(new SupplyError("", null, "У поставці має бути хоча б одна партія."));
                return;
            }

            _batches.Remove(batch);
            BatchesPanel.Children.Remove(batch.Root);
            ValidateLive();
            UpdateTotal();
        };

        _batches.Add(batch);
        BatchesPanel.Children.Add(batch.Root);
        ValidateLive();
        UpdateTotal();
    }

    private void UpdateTotal()
    {
        TotalText.Text = "Усього ключів: " + _batches.Sum(b => b.CodeCount);
    }

    // Збереження

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        SetError(null);

        if (SupplierBox.SelectedValue is not int supplierId)
        {
            SetError(new SupplyError("", null, "Оберіть постачальника."));
            return;
        }

        string invoice = InvoiceBox.Text.Trim();
        if (invoice.Length == 0)
        {
            SetError(new SupplyError("", null, "Вкажіть номер накладної."));
            return;
        }

        if (!DateTime.TryParseExact(DateBox.Text.Trim(), DateFormats, CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out DateTime date))
        {
            SetError(new SupplyError("", null, "Дата поставки має бути у форматі дд.мм.рррр."));
            return;
        }

        string payment = PaymentBox.SelectedItem as string ?? "Не оплачено";

        var batches = new List<KeyBatch>();
        for (int i = 0; i < _batches.Count; i++)
        {
            (KeyBatch? batch, SupplyError? error) = _batches[i].Read(i + 1);
            if (error != null || batch is null)
            {
                SetError(error ?? new SupplyError("", null, "Некоректна партія."));
                return;
            }

            batches.Add(batch);
        }

        // Той самий код не може повторюватися ні в одній партії
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int bIdx = 0; bIdx < _batches.Count; bIdx++)
        {
            foreach (BatchEditor.CodeEntry entry in _batches[bIdx].ParseCodeEntries())
            {
                if (!seen.Add(entry.Code))
                {
                    int batchNum = bIdx + 1;
                    BatchEditor targetBatch = _batches[bIdx];
                    SetError(new SupplyError(
                        "Партія " + batchNum + ": код «",
                        entry.Code,
                        "» повторюється у списку ключів.",
                        () => targetBatch.FocusCode(entry)));
                    return;
                }
            }
        }

        SaveButton.IsEnabled = false;

        try
        {
            string? comment = CommentBox.Text.Trim();
            var header = new SupplyHeader(supplierId, invoice, date, payment, comment.Length == 0 ? null : comment);

            SupplyId = await SupplyRepository.CreateSupplyAsync(header, batches);
            KeysAdded = seen.Count;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            SetError(new SupplyError("", null, DbErrors.Describe(ex, Labels)));
            ValidateLive();
        }
    }

    private sealed record SupplyError(
    string Prefix,
    string? Code,
    string Suffix,
    Action? OnCodeClick = null);

    private void SetError(SupplyError? error)
    {
        ErrorText.Inlines.Clear();
        if (error is null) return;

        if (!string.IsNullOrEmpty(error.Prefix))
            ErrorText.Inlines.Add(new Run(error.Prefix));

        if (!string.IsNullOrEmpty(error.Code) && error.OnCodeClick != null)
        {
            var link = new Hyperlink(new Run(error.Code))
            {
                Foreground = (Brush)FindResource("DangerBrush"),
                TextDecorations = TextDecorations.Underline
            };
            link.Click += (_, _) => error.OnCodeClick();
            ErrorText.Inlines.Add(link);
        }
        else if (!string.IsNullOrEmpty(error.Code))
        {
            ErrorText.Inlines.Add(new Run(error.Code));
        }

        if (!string.IsNullOrEmpty(error.Suffix))
            ErrorText.Inlines.Add(new Run(error.Suffix));
    }

    // Одна партія ключів

    /// <summary>Елементи керування однієї партії ключів та їх зчитування.</summary>
    private sealed class BatchEditor
    {
        private readonly ComboBox _game;
        private readonly ComboBox _platform;
        private readonly TextBox _region;
        private readonly TextBox _price;
        private readonly TextBox _expiry;
        private readonly TextBox _codes;
        private readonly TextBlock _count;

        public Border Root { get; }
        public Button RemoveButton { get; }

        public BatchEditor(SupplyWindow owner, List<FilterOption> games, List<FilterOption> platforms)
        {
            Style input = (Style)owner.FindResource("InputBox");
            Style combo = (Style)owner.FindResource("DarkCombo");

            _game = new ComboBox { Style = combo, ItemsSource = games, DisplayMemberPath = "Text", SelectedValuePath = "Id" };
            _platform = new ComboBox { Style = combo, ItemsSource = platforms, DisplayMemberPath = "Text", SelectedValuePath = "Id" };
            _region = new TextBox { Style = input, Text = "Global" };
            _price = new TextBox { Style = input };
            _expiry = new TextBox { Style = input };
            _codes = new TextBox
            {
                Style = input,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 90,
                MaxHeight = 180,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalContentAlignment = VerticalAlignment.Top
            };
            _count = new TextBlock
            {
                Text = "Ключів: 0",
                FontSize = 12,
                Foreground = (Brush)owner.FindResource("MutedBrush"),
                Margin = new Thickness(0, 6, 0, 0)
            };
            RemoveButton = new Button
            {
                Content = "Видалити партію",
                Style = (Style)owner.FindResource("BtnDanger"),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };

            _game.SelectionChanged += (_, _) => owner.ValidateLive();
            _platform.SelectionChanged += (_, _) => owner.ValidateLive();
            _region.TextChanged += (_, _) => owner.ValidateLive();
            _price.TextChanged += (_, _) => owner.ValidateLive();
            _expiry.TextChanged += (_, _) => owner.ValidateLive();

            _codes.TextChanged += (_, _) =>
            {
                _count.Text = "Ключів: " + CodeCount;
                owner.UpdateTotal();
                owner.ValidateLive();
            };

            // Сітка 2 стовпці x 2 рядки
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            AddField(grid, owner, "Гра *",
                WithPlus(owner, _game, "Додати нову гру", () => owner.AddGameAsync(this)), 0, 0);
            AddField(grid, owner, "Платформа *",
                WithPlus(owner, _platform, "Додати нову платформу", () => owner.AddPlatformAsync(this)), 0, 2);
            AddField(grid, owner, "Регіон *", _region, 1, 0);
            AddField(grid, owner, "Ціна закупівлі за ключ, ₴ *", _price, 1, 2);
            AddField(grid, owner, "Термін дії (дд.мм.рррр, необов’язково)", _expiry, 2, 0);

            var stack = new StackPanel();
            stack.Children.Add(grid);
            stack.Children.Add(new TextBlock
            {
                Text = "Коди ключів * (по одному в рядку)",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 6)
            });
            stack.Children.Add(_codes);
            stack.Children.Add(_count);
            stack.Children.Add(RemoveButton);

            Root = new Border
            {
                Background = (Brush)owner.FindResource("CardBrush"),
                BorderBrush = (Brush)owner.FindResource("LineBrush"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 14),
                Child = stack
            };
        }

        internal sealed record CodeEntry(string Code, int StartIndex, int Length);

        public int CodeCount => ParseCodeEntries().Count;

        internal List<CodeEntry> ParseCodeEntries()
        {
            var result = new List<CodeEntry>();
            string text = _codes.Text;
            int lineStart = 0;

            while (lineStart <= text.Length)
            {
                int newlineIdx = text.IndexOf('\n', lineStart);
                int lineEnd = newlineIdx >= 0 ? newlineIdx : text.Length;

                int rawStart = lineStart;
                int rawEnd = lineEnd;
                if (rawEnd > rawStart && text[rawEnd - 1] == '\r')
                    rawEnd--;

                // Обрізаємо пробіли/таби зліва і справа, зберігаючи реальну позицію в _codes.Text
                int trimmedStart = rawStart;
                while (trimmedStart < rawEnd && char.IsWhiteSpace(text[trimmedStart]))
                    trimmedStart++;

                int trimmedEnd = rawEnd;
                while (trimmedEnd > trimmedStart && char.IsWhiteSpace(text[trimmedEnd - 1]))
                    trimmedEnd--;

                if (trimmedEnd > trimmedStart)
                {
                    result.Add(new CodeEntry(
                        text[trimmedStart..trimmedEnd],
                        trimmedStart,
                        trimmedEnd - trimmedStart));
                }

                if (newlineIdx < 0) break;
                lineStart = newlineIdx + 1;
            }

            return result;
        }

        internal void FocusCode(CodeEntry entry)
        {
            int maxLen = _codes.Text.Length;
            int start = Math.Clamp(entry.StartIndex, 0, maxLen);
            int len = Math.Clamp(entry.Length, 0, maxLen - start);

            _codes.Focus();
            _codes.Select(start, len);

            int lineIndex = _codes.GetLineIndexFromCharacterIndex(start);
            if (lineIndex >= 0)
                _codes.ScrollToLine(lineIndex);
        }

        /// <summary>Читає й перевіряє партію; при помилці повертає опис помилки з номером партії.</summary>
        public (KeyBatch? Batch, SupplyError? Error) Read(int number)
        {
            string prefix = "Партія " + number + ": ";

            if (_game.SelectedValue is not int gameId)
                return (null, new SupplyError("", null, prefix + "оберіть гру."));
            if (_platform.SelectedValue is not int platformId)
                return (null, new SupplyError("", null, prefix + "оберіть платформу."));

            string region = _region.Text.Trim();
            if (region.Length == 0)
                return (null, new SupplyError("", null, prefix + "вкажіть регіон."));

            if (!decimal.TryParse(_price.Text.Trim().Replace(',', '.'), NumberStyles.Number,
                                  CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                return (null, new SupplyError("", null, prefix + "вкажіть ціну закупівлі (число не менше нуля)."));
            }

            DateTime? expiry = null;
            string expiryText = _expiry.Text.Trim();
            if (expiryText.Length > 0)
            {
                if (!DateTime.TryParseExact(expiryText, DateFormats, CultureInfo.InvariantCulture,
                                            DateTimeStyles.None, out DateTime parsed))
                {
                    return (null, new SupplyError("", null, prefix + "термін дії має бути у форматі дд.мм.рррр."));
                }

                expiry = parsed;
            }

            List<CodeEntry> entries = ParseCodeEntries();
            if (entries.Count == 0)
                return (null, new SupplyError("", null, prefix + "додайте хоча б один код ключа."));

            foreach (CodeEntry entry in entries)
            {
                string? keyError = KeyCode.Validate(entry.Code);
                if (keyError != null)
                {
                    return (null, new SupplyError(
                        prefix + "код «",
                        entry.Code,
                        "»: " + keyError + ".",
                        () => FocusCode(entry)));
                }
            }

            List<string> codes = entries.Select(e => e.Code).ToList();
            return (new KeyBatch(gameId, platformId, region, price, expiry, codes), null);
        }

        private static void AddField(Grid grid, SupplyWindow owner, string label, UIElement control, int row, int column)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            panel.Children.Add(new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            panel.Children.Add(control);

            Grid.SetRow(panel, row);
            Grid.SetColumn(panel, column);
            grid.Children.Add(panel);
        }

        public void SetGames(List<FilterOption> games)
        {
            object? keep = _game.SelectedValue;
            _game.ItemsSource = games;
            _game.SelectedValue = keep;
        }

        public void SetPlatforms(List<FilterOption> platforms)
        {
            object? keep = _platform.SelectedValue;
            _platform.ItemsSource = platforms;
            _platform.SelectedValue = keep;
        }

        public void SelectGame(int id) => _game.SelectedValue = id;
        public void SelectPlatform(int id) => _platform.SelectedValue = id;

        /// <summary>Випадаючий список із кнопкою «+» праворуч (як у вікні продажу).</summary>
        private static Grid WithPlus(SupplyWindow owner, ComboBox combo, string tooltip, Func<Task> add)
        {
            var plus = new Button
            {
                Content = "+",
                ToolTip = tooltip,
                Style = (Style)owner.FindResource("BtnPrimary"),
                Margin = new Thickness(6, 0, 0, 0),
                Padding = new Thickness(12, 0, 12, 0),
                FontSize = 18,
                IsEnabled = owner._getSection != null
            };
            plus.Click += async (_, _) => await add();

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(combo, 0);
            Grid.SetColumn(plus, 1);
            grid.Children.Add(combo);
            grid.Children.Add(plus);
            return grid;
        }
    }
}
