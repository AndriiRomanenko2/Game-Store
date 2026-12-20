using Npgsql;

namespace GameStore.Scripts.Data;

/// <summary>
/// Перетворює помилки PostgreSQL на зрозумілі повідомлення для користувача.
/// Спирається на код помилки, назву таблиці та обмеження (а не на текст повідомлення сервера),
/// тому працює незалежно від мови сервера.
/// </summary>
public static class DbErrors
{
    private static readonly Dictionary<string, string> TableTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["activation_keys"] = "Ключі активації",
        ["games"] = "Ігри",
        ["game_genres"] = "Ігри",           // з боку користувача — «жанр використовується в іграх»
        ["publishers"] = "Видавці",
        ["developers"] = "Розробники",
        ["genres"] = "Жанри",
        ["platforms"] = "Платформи",
        ["suppliers"] = "Постачальники",
        ["supplies"] = "Поставки",
        ["customers"] = "Покупці",
        ["sales"] = "Продажі"
    };

    /// <summary>
    /// Повідомлення для користувача. labels - підписи полів за іменем колонки (необов'язково),
    /// deleting - true, якщо помилка виникла під час видалення;
    /// entityLabel - назва одного запису в однині («жанр», «гра»), entityName - назва запису.
    /// </summary>
    public static string Describe(Exception ex,
                                  IReadOnlyDictionary<string, string>? labels = null,
                                  bool deleting = false,
                                  string? entityLabel = null,
                                  string? entityName = null)
    {
        if (ex is not PostgresException pg) return ex.Message;

        switch (pg.SqlState)
        {
            case PostgresErrorCodes.ForeignKeyViolation:
            case PostgresErrorCodes.RestrictViolation:
                if (deleting)
                {
                    string where = pg.TableName != null
                        ? "в розділі «" + TableTitle(pg.TableName) + "»"
                        : "в інших розділах";

                    // Конкретна суть: «Неможливо видалити жанр «Action»: …»
                    if (!string.IsNullOrEmpty(entityLabel) && !string.IsNullOrEmpty(entityName))
                    {
                        return $"Неможливо видалити {entityLabel} «{entityName}»: " +
                               $"цей запис використовується {where}.\n" +
                               "Спочатку видаліть або змініть пов'язані записи.";
                    }

                    // Fallback, якщо викликали без контексту
                    return "Неможливо видалити цей запис: його використовують дані " + where +
                           ". Спочатку видаліть або змініть пов'язані записи.";
                }
                return "Вказано пов'язане значення, якого не існує.";

            case PostgresErrorCodes.UniqueViolation:
                {
                    string? column = ConstraintColumn(pg, "_key");
                    return column != null
                        ? "Значення в полі «" + LabelOf(column, labels) + "» уже існує. Вкажіть інше."
                        : "Такий запис уже існує.";
                }

            case PostgresErrorCodes.CheckViolation:
                {
                    string? column = ConstraintColumn(pg, "_check");
                    return column != null
                        ? "Значення в полі «" + LabelOf(column, labels) + "» не відповідає обмеженням бази даних."
                        : "Одне зі значень не відповідає обмеженням бази даних.";
                }

            case PostgresErrorCodes.NotNullViolation:
                return "Не заповнене обов'язкове поле «" + LabelOf(pg.ColumnName, labels) + "».";

            case PostgresErrorCodes.StringDataRightTruncation:
                return "Одне зі значень задовге для свого поля.";

            default:
                return ex.Message;
        }
    }

    private static string TableTitle(string table) =>
        TableTitles.TryGetValue(table, out string? title) ? title : table;

    private static string LabelOf(string? column, IReadOnlyDictionary<string, string>? labels)
    {
        if (column is null) return "?";
        return labels != null && labels.TryGetValue(column, out string? label) ? label : column;
    }

    /// <summary>
    /// PostgreSQL називає обмеження «таблиця_колонка_суфікс» (_key, _check). Дістаємо з назви колонку.
    /// </summary>
    private static string? ConstraintColumn(PostgresException pg, string suffix)
    {
        string? name = pg.ConstraintName;
        string? table = pg.TableName;
        if (name is null || table is null) return null;

        string prefix = table + "_";
        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
            !name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
            name.Length <= prefix.Length + suffix.Length)
        {
            return null;
        }

        return name.Substring(prefix.Length, name.Length - prefix.Length - suffix.Length);
    }
}