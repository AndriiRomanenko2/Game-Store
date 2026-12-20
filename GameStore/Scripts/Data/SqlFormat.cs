namespace GameStore.Scripts.Data;

/// <summary>
/// Готові фрагменти SQL для форматування значень у списках і панелі деталей
/// (дата, дата й час, гроші, текст, що може бути порожнім).
/// </summary>
public static class SqlFormat
{
    /// <summary>Дата у форматі дд.мм.рррр (або «—», якщо значення порожнє).</summary>
    public static string DateText(string column) =>
        $"COALESCE(to_char({column}, 'DD.MM.YYYY'), '—')";

    /// <summary>Дата й час у форматі дд.мм.рррр гг:хх (або «—»).</summary>
    public static string DateTimeText(string column) =>
        $"COALESCE(to_char({column}, 'DD.MM.YYYY HH24:MI'), '—')";

    /// <summary>Сума з двома знаками після коми та знаком гривні.</summary>
    public static string MoneyText(string expression) =>
        $"(to_char({expression}, 'FM999999990.00') || ' ₴')";

    /// <summary>Текст або «—», якщо значення порожнє.</summary>
    public static string TextOrDash(string column) =>
        $"COALESCE({column}::text, '—')";
}
