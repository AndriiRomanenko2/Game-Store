using System.Globalization;
using System.Windows;
using GameStore.Scripts.Data;

namespace GameStore;

/// <summary>
/// Вікно звітів: чек про продаж, звіт про продажі за період, приймальна накладна поставки.
/// Кожен звіт формується у PDF (ReportService) і відкривається автоматично.
/// </summary>
public partial class ReportsWindow : Window
{
    private static readonly string[] DateFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    public ReportsWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadListsAsync();
    }

    private async Task LoadListsAsync()
    {
        try
        {
            SaleBox.ItemsSource = await Lookups.GetOptionsAsync(@"
                SELECT s.sale_id,
                       '№ ' || s.sale_id || ' · ' || g.title || ' · ' || c.nickname || ' · ' ||
                       to_char(s.sale_date, 'DD.MM.YYYY HH24:MI')
                FROM Sales s
                JOIN Customers c ON c.customer_id = s.customer_id
                JOIN Activation_Keys k ON k.key_id = s.key_id
                JOIN Games g ON g.game_id = k.game_id
                ORDER BY s.sale_date DESC, s.sale_id DESC");

            SupplyBox.ItemsSource = await Lookups.GetOptionsAsync(@"
                SELECT s.supply_id,
                       s.invoice_number || ' · ' || to_char(s.supply_date, 'DD.MM.YYYY') || ' · ' || su.company_name
                FROM Supplies s
                JOIN Suppliers su ON su.supplier_id = s.supplier_id
                ORDER BY s.supply_date DESC, s.supply_id DESC");
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не вдалося завантажити перелік: " + DbErrors.Describe(ex);
        }
    }

    // Кнопки

    private async void Receipt_Click(object sender, RoutedEventArgs e)
    {
        if (SaleBox.SelectedValue is not int saleId)
        {
            StatusText.Text = "Оберіть продаж зі списку.";
            return;
        }

        await RunReportAsync(() => ReportService.CreateReceiptAsync(saleId));
    }

    private async void SalesReport_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseDate(FromBox.Text, out DateTime? dateFrom) || !TryParseDate(ToBox.Text, out DateTime? dateTo))
        {
            StatusText.Text = "Дату вказано некоректно (потрібен формат дд.мм.рррр).";
            return;
        }

        if (dateFrom > dateTo)
        {
            StatusText.Text = "Початкова дата пізніша за кінцеву.";
            return;
        }

        await RunReportAsync(() => ReportService.CreateSalesReportAsync(dateFrom, dateTo));
    }

    private async void Invoice_Click(object sender, RoutedEventArgs e)
    {
        if (SupplyBox.SelectedValue is not int supplyId)
        {
            StatusText.Text = "Оберіть поставку зі списку.";
            return;
        }

        await RunReportAsync(() => ReportService.CreateSupplyInvoiceAsync(supplyId));
    }

    /// <summary>Формує звіт, показує шлях до файлу та відкриває PDF.</summary>
    private async Task RunReportAsync(Func<Task<string>> create)
    {
        try
        {
            StatusText.Text = "Формування PDF…";
            string path = await create();
            StatusText.Text = "Збережено: " + path;
            ReportService.Open(path);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не вдалося сформувати звіт: " + ex.Message;
        }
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
}
