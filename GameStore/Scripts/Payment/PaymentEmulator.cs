namespace GameStore;

/// <summary>Результат спроби оплати.</summary>
public record PaymentResult(bool Success, string TransactionNumber, string Message);

/// <summary>
/// Емуляція платіжної системи (демо-режим): гроші не списуються.
/// Тестові картки: 4242 4242 4242 4242 - успіх, 4000 0000 0000 0002 - відмова банку,
/// 4000 0000 0000 9995 - недостатньо коштів. Інші способи оплати (гаманці) завжди успішні.
/// Підключення справжнього сервісу замінить лише метод ChargeAsync.
/// </summary>
public static class PaymentEmulator
{
    private const string DeclinedCard = "4000000000000002";
    private const string NoFundsCard = "4000000000009995";

    public static async Task<PaymentResult> ChargeAsync(string method, decimal amount, string? cardNumber)
    {
        // Імітація обробки платежу банком
        await Task.Delay(1500);

        if (amount <= 0)
        {
            return new PaymentResult(false, string.Empty, "Сума платежу має бути більшою за нуль.");
        }

        if (method == "Картка")
        {
            string digits = new string((cardNumber ?? string.Empty).Where(char.IsDigit).ToArray());

            if (digits == DeclinedCard)
                return new PaymentResult(false, string.Empty, "Банк відхилив платіж (картку заблоковано).");

            if (digits == NoFundsCard)
                return new PaymentResult(false, string.Empty, "Недостатньо коштів на картці.");
        }

        return new PaymentResult(true, NewTransactionNumber(), "Оплату прийнято.");
    }

    /// <summary>Перевірка номера картки за алгоритмом Луна.</summary>
    public static bool PassesLuhn(string digits)
    {
        if (digits.Length < 13 || digits.Length > 19 || !digits.All(char.IsDigit)) return false;

        int sum = 0;
        bool doubleIt = false;

        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int digit = digits[i] - '0';
            if (doubleIt)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }

            sum += digit;
            doubleIt = !doubleIt;
        }

        return sum % 10 == 0;
    }

    private static string NewTransactionNumber() =>
        "PAY-" + DateTime.Now.ToString("yyMMdd") + "-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}
