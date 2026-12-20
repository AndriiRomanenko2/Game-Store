using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace GameStore;

/// <summary>
/// Оформлення продажу: покупець, гра, платформа, знижка, спосіб оплати.
/// Кнопка «Оплатити» відкриває вікно оплати (емуляція); після успіху продаж зберігається
/// в БД однією транзакцією, а ключ стає проданим. Id продажу - у властивості SaleId.
/// </summary>
public partial class SaleWindow : Window
{
    private List<SaleGame> _games = new();
    private List<FilterOption> _allCustomers = new();
    public int SaleId { get; private set; }
    private int? _initialCustomerId;
    private int? _initialGameId;

    private readonly Func<string, ListSection?>? _getSection;

    public SaleWindow(int? initialCustomerId = null, int? initialGameId = null,
                      Func<string, ListSection?>? getSection = null)
    {
        InitializeComponent();

        _initialCustomerId = initialCustomerId;
        _initialGameId = initialGameId;
        _getSection = getSection;

        MethodBox.ItemsSource = new[] { "Картка", "Google Pay", "Apple Pay", "PayPal" };
        MethodBox.SelectedIndex = 0;

        Loaded += async (_, _) => await LoadDataAsync();
        GameBox.SelectionChanged += async (_, _) => await OnGameChangedAsync();
        PlatformBox.SelectionChanged += (_, _) => UpdateSummary();
        CustomerBox.SelectionChanged += (_, _) => UpdateSummary();
        DiscountBox.TextChanged += (_, _) => UpdateSummary();
    }

    // Завантаження

    private async Task LoadDataAsync()
    {
        try
        {
            _allCustomers = await Lookups.GetOptionsAsync(
                "SELECT customer_id, nickname || ' · ' || email FROM Customers ORDER BY nickname");
            CustomerBox.ItemsSource = _allCustomers;

            _games = await SaleRepository.GetSellableGamesAsync();
            GameBox.ItemsSource = _games;

            if (_games.Count == 0)
            {
                ErrorText.Text = "Немає ігор з доступними ключами. Спочатку прийміть поставку.";
            }

            //auto customer select
            if (_initialCustomerId.HasValue)
            {
                CustomerBox.SelectedValue = _initialCustomerId.Value;
                // update search text so it is easier to understand who is selected
                var cust = _allCustomers.FirstOrDefault(c => c.Id == _initialCustomerId.Value);
                if (cust != null) CustomerSearchBox.Text = cust.Text;
            }

            //auto game select
            if (_initialGameId.HasValue)
            {
                GameBox.SelectedValue = _initialGameId.Value;
                var game = _games.FirstOrDefault(g => g.Id == _initialGameId.Value);
                if (game != null) GameSearchBox.Text = game.Display;
            }
        }
        catch (Exception ex)
        {
            ErrorText.Text = DbErrors.Describe(ex);
        }
    }

    private async Task OnGameChangedAsync()
    {
        if (GameBox.SelectedItem is not SaleGame game)
        {
            PlatformBox.ItemsSource = null;
            UpdateSummary();
            return;
        }

        int targetGameId = game.Id; // remember for which game is the search

        try
        {
            List<SalePlatform> platforms = await SaleRepository.GetPlatformsAsync(targetGameId);

            // check if the user changed the game whil DB was answering
            if (GameBox.SelectedItem is SaleGame currentGame && currentGame.Id == targetGameId)
            {
                PlatformBox.ItemsSource = platforms;
                PlatformBox.SelectedIndex = platforms.Count > 0 ? 0 : -1;
            }
        }
        catch (Exception ex)
        {
            ErrorText.Text = DbErrors.Describe(ex);
        }

        UpdateSummary();
    }

    // Підсумок

    private bool TryGetDiscount(out decimal discount)
    {
        string text = DiscountBox.Text.Trim().Replace(',', '.');
        if (text.Length == 0) text = "0";

        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out discount)
               && discount >= 0 && discount <= 100;
    }

    private static decimal Total(decimal price, decimal discount) =>
        Math.Round(price * (1 - discount / 100m), 2, MidpointRounding.AwayFromZero);

    private static string Money(decimal value) =>
        value.ToString("F2", CultureInfo.InvariantCulture) + " ₴";

    /// <summary>Перераховує суму до сплати та вмикає кнопку «Оплатити», коли все заповнено.</summary>
    private void UpdateSummary()
    {
        bool discountOk = TryGetDiscount(out decimal discount);
        bool hasCustomer = CustomerBox.SelectedValue is int;
        bool hasGame = GameBox.SelectedItem is SaleGame;
        bool hasPlatform = PlatformBox.SelectedItem is SalePlatform;

        if (GameBox.SelectedItem is SaleGame game)
        {
            PriceText.Text = Money(game.Price);
            DiscountText.Text = discountOk ? discount.ToString("0.##", CultureInfo.InvariantCulture) + " %" : "—";
            TotalText.Text = discountOk ? Money(Total(game.Price, discount)) : "—";
        }
        else
        {
            PriceText.Text = "—";
            DiscountText.Text = "—";
            TotalText.Text = "—";
        }

        if (!discountOk)
            ErrorText.Text = "Знижка має бути числом від 0 до 100.";
        else if (!hasCustomer)
            ErrorText.Text = "Оберіть покупця.";
        else if (!hasGame)
            ErrorText.Text = "Оберіть гру.";
        else if (!hasPlatform)
            ErrorText.Text = _games.Count == 0
                ? "Немає ігор з доступними ключами. Спочатку прийміть поставку."
                : "Оберіть платформу.";
        else
            ErrorText.Text = string.Empty;

        PayButton.IsEnabled = discountOk && hasCustomer && hasGame && hasPlatform;
    }

    // Оплата й збереження

    private async void Pay_Click(object sender, RoutedEventArgs e)
    {
        if (CustomerBox.SelectedValue is not int customerId ||
            GameBox.SelectedItem is not SaleGame game ||
            PlatformBox.SelectedItem is not SalePlatform platform ||
            !TryGetDiscount(out decimal discount))
        {
            return;
        }

        string method = MethodBox.SelectedItem as string ?? "Картка";
        decimal total = Total(game.Price, discount);

        var payment = new PaymentWindow(total, method) { Owner = this };
        if (payment.ShowDialog() != true || payment.Result is null) return;

        PayButton.IsEnabled = false;
        ErrorText.Text = string.Empty;

        try
        {
            SaleId = await SaleRepository.CompleteSaleAsync(
                customerId, game.Id, platform.Id, discount, method, payment.Result.TransactionNumber);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Продаж не збережено: " + DbErrors.Describe(ex);
            PayButton.IsEnabled = true;
        }
    }

    private void CustomerSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string query = CustomerSearchBox.Text.Trim();

        if (string.IsNullOrEmpty(query))
        {
            CustomerBox.ItemsSource = _allCustomers;
            return;
        }

        var filtered = _allCustomers
            .Where(c => c.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        CustomerBox.ItemsSource = filtered;

        // Take the first element that suits the current search
        CustomerBox.SelectedIndex = filtered.Count > 0 ? 0 : -1;
    }

    private void GameSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string query = GameSearchBox.Text.Trim();

        if (string.IsNullOrEmpty(query))
        {
            GameBox.ItemsSource = _games;
            return;
        }

        var filtered = _games
            .Where(g => g.Display.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        GameBox.ItemsSource = filtered;

        GameBox.SelectedIndex = filtered.Count > 0 ? 0 : -1;
    }

    // кнопока "+"

    /// <summary>Відкриває форму додавання для розділу. Повертає Id створеного запису або null.</summary>
    private async Task<int?> CreateRecordAsync(string sectionName, Action<FormData>? prefill = null)
    {
        if (_getSection == null) return null;
        ListSection? section = _getSection(sectionName);
        if (section == null) return null;

        FormData newData = section.NewForm();
        prefill?.Invoke(newData);

        var options = await LoadFormOptionsAsync(section.FormFields);
        int? newId = null;

        var dialog = new EditWindow(section.NewTitle, section.FormFields, newData, options,
            async data => { newId = await section.InsertAsync(data); }, _getSection)
        { Owner = this };

        return dialog.ShowDialog() == true ? newId : null;
    }

    private async void AddCustomer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int? newId = await CreateRecordAsync("Покупці");
            if (newId is null) return;

            _allCustomers = await Lookups.GetOptionsAsync(
                "SELECT customer_id, nickname || ' · ' || email FROM Customers ORDER BY nickname");
            CustomerBox.ItemsSource = _allCustomers;
            CustomerBox.SelectedValue = newId.Value;

            var cust = _allCustomers.FirstOrDefault(c => c.Id == newId.Value);
            if (cust != null) CustomerSearchBox.Text = cust.Text;
        }
        catch (Exception ex) { ErrorText.Text = DbErrors.Describe(ex); }
    }

    private async void AddGame_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int? gameId = await CreateRecordAsync("Ігри");
            if (gameId is null) return;

            // Нова гра ще без ключів, тому в списку продажу її не буде: пропонуємо одразу додати ключ
            MessageBoxResult answer = MessageBox.Show(this,
                "Гру додано, але в неї ще немає ключів, тому для продажу вона поки недоступна.\n\nДодати ключ зараз?",
                "Гру додано", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes);

            if (answer == MessageBoxResult.Yes)
            {
                // Форма ключа відкривається з уже вибраною грою
                await CreateRecordAsync("Ключі активації", form => form["game_id"] = gameId.Value);
            }

            await SelectGameAsync(gameId.Value);
        }
        catch (Exception ex) { ErrorText.Text = DbErrors.Describe(ex); }
    }

    /// <summary>Перечитує список ігор і вибирає потрібну. Якщо її немає в списку, пояснює чому.</summary>
    private async Task SelectGameAsync(int gameId)
    {
        _games = await SaleRepository.GetSellableGamesAsync();
        GameSearchBox.Text = string.Empty;
        GameBox.ItemsSource = _games;

        SaleGame? game = _games.FirstOrDefault(g => g.Id == gameId);
        if (game == null)
        {
            ErrorText.Text = "Гру додано, але для продажу вона недоступна: гра ще не вийшла, " +
                             "неактивна або немає доступного ключа.";
            return;
        }

        GameSearchBox.Text = game.Display;   // звужує список до цієї гри
        GameBox.SelectedValue = gameId;      // платформи підвантажуються через SelectionChanged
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