using System.Globalization;
using System.Windows;

namespace GameStore;

/// <summary>
/// Вікно емульованої оплати. Для картки перевіряє номер (алгоритм Луна), термін дії та CVV,
/// потім викликає PaymentEmulator. Результат - у властивості Result (після успіху DialogResult = true).
/// </summary>
public partial class PaymentWindow : Window
{
    private readonly string _method;
    private readonly decimal _amount;

    public PaymentResult? Result { get; private set; }

    public PaymentWindow(decimal amount, string method)
    {
        InitializeComponent();

        _amount = amount;
        _method = method;

        AmountText.Text = amount.ToString("F2", CultureInfo.InvariantCulture) + " ₴";
        MethodText.Text = "Спосіб оплати: " + method + ". Демо-режим: реальні гроші не списуються.";

        bool isCard = method == "Картка";
        CardPanel.Visibility = isCard ? Visibility.Visible : Visibility.Collapsed;
        WalletText.Visibility = isCard ? Visibility.Collapsed : Visibility.Visible;
        WalletText.Text = "Натисніть «Сплатити», щоб підтвердити платіж через " + method + ".";

        if (isCard)
        {
            // Тестові дані підставлено, щоб демонстрація була швидкою
            CardBox.Text = "4242 4242 4242 4242";
            ExpiryBox.Text = "12/30";
            CvvBox.Text = "123";
        }
    }

    private async void Pay_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        string? card = null;

        if (_method == "Картка")
        {
            string digits = new string(CardBox.Text.Where(char.IsDigit).ToArray());

            if (!PaymentEmulator.PassesLuhn(digits))
            {
                ErrorText.Text = "Невірний номер картки.";
                return;
            }

            if (!TryParseExpiry(ExpiryBox.Text, out DateTime expiry) || expiry < DateTime.Today)
            {
                ErrorText.Text = "Невірний або прострочений термін дії (формат ММ/РР).";
                return;
            }

            string cvv = CvvBox.Text.Trim();
            if (cvv.Length != 3 || !cvv.All(char.IsDigit))
            {
                ErrorText.Text = "CVV має складатися з трьох цифр.";
                return;
            }

            card = digits;
        }

        PayButton.IsEnabled = false;
        CancelButton.IsEnabled = false;
        StatusText.Text = "Обробка платежу…";

        PaymentResult result = await PaymentEmulator.ChargeAsync(_method, _amount, card);

        StatusText.Text = string.Empty;

        if (result.Success)
        {
            Result = result;
            DialogResult = true;
            return;
        }

        ErrorText.Text = result.Message;
        PayButton.IsEnabled = true;
        CancelButton.IsEnabled = true;
    }

    /// <summary>Розбирає «ММ/РР» і повертає останній день місяця дії картки.</summary>
    private static bool TryParseExpiry(string text, out DateTime lastDay)
    {
        lastDay = DateTime.MinValue;

        string[] parts = text.Trim().Split('/');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out int month) || month < 1 || month > 12) return false;
        if (!int.TryParse(parts[1], out int year) || year < 0 || year > 99) return false;

        lastDay = new DateTime(2000 + year, month, 1).AddMonths(1).AddDays(-1);
        return true;
    }
}
