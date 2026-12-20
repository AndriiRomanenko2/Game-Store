using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using GameStore.Scripts.Data;

namespace GameStore;

/// <summary>
/// Екран статистик: зліва перелік (див. StatisticsRepository), справа результат у таблиці.
/// Для статистик, що залежать від дат продажу, доступний необов'язковий період.
/// </summary>
public partial class StatisticsWindow : Window
{
    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };
    private bool _isInitializing = true;

    public StatisticsWindow()
    {
        InitializeComponent();

        CriterionCombo.ItemsSource = StatisticsRepository.TopBuyerCriteria;
        CriterionCombo.SelectedValue = TopBuyerCriterion.PurchaseCount;

        StatList.ItemsSource = StatisticsRepository.All;
        StatList.SelectionChanged += async (_, _) => await RunSelectedAsync();

        _isInitializing = false;
        StatList.SelectedIndex = 0;
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RunSelectedAsync();

    private async void CriterionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        await RunSelectedAsync();
    }

    private async Task RunSelectedAsync()
    {
        if (StatList.SelectedItem is not StatisticDef definition) return;

        TitleText.Text = definition.Title;
        DescText.Text = definition.Description;
        AggText.Text = "Агрегатні функції: " + definition.Aggregates;

        bool usesPeriod = definition.UsesPeriod;
        FromBox.IsEnabled = usesPeriod;
        ToBox.IsEnabled = usesPeriod;
        RefreshButton.IsEnabled = usesPeriod;
        PeriodHint.Text = usesPeriod
            ? "формат дд.мм.рррр; порожнє поле — без обмеження"
            : "ця статистика не залежить від періоду";

        bool usesTopCriteria = definition.UsesTopCriteria;
        CriterionPanel.Visibility = usesTopCriteria ? Visibility.Visible : Visibility.Collapsed;
        CriterionCombo.IsEnabled = usesTopCriteria;

        ErrorText.Text = string.Empty;

        if (!TryParseDate(FromBox.Text, out DateTime? dateFrom) || !TryParseDate(ToBox.Text, out DateTime? to))
        {
            ErrorText.Text = "Дату вказано некоректно (потрібен формат дд.мм.рррр).";
            return;
        }

        if (dateFrom.HasValue && to.HasValue && dateFrom.Value.Date > to.Value.Date)
        {
            ErrorText.Text = "Дата «з» не може бути пізнішою за дату «по».";
            return;
        }

        TopBuyerCriterion criterion = CriterionCombo.SelectedValue is TopBuyerCriterion selectedCriterion
            ? selectedCriterion
            : TopBuyerCriterion.PurchaseCount;

        try
        {
            DataTable table = await StatisticsRepository.RunAsync(definition, dateFrom, to, criterion);
            ResultGrid.ItemsSource = table.DefaultView;
            RowsText.Text = "Рядків: " + table.Rows.Count;
        }
        catch (Exception ex)
        {
            ResultGrid.ItemsSource = null;
            RowsText.Text = string.Empty;
            ErrorText.Text = DbErrors.Describe(ex);
        }
    }

    /// <summary>Порожній рядок - дати немає (true, value = null); некоректна дата - false.</summary>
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

    /// <summary>Числа вирівнюємо праворуч; дробові показуємо з двома знаками.</summary>
    private void ResultGrid_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is not DataGridTextColumn column) return;

        bool isFraction = e.PropertyType == typeof(decimal) || e.PropertyType == typeof(double);
        bool isNumber = isFraction || e.PropertyType == typeof(long) || e.PropertyType == typeof(int);
        if (!isNumber) return;

        if (isFraction && column.Binding is Binding binding)
        {
            binding.StringFormat = "N2";
        }

        var right = new Style(typeof(TextBlock));
        right.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right));
        column.ElementStyle = right;
    }
}