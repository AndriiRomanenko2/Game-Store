namespace GameStore.Scripts.Models;

/// <summary>Тип поля: від нього залежать підписи напрямків сортування.</summary>
public enum SortKind
{
    Text,
    Number,
    Date
}

/// <summary>
/// Поле, за яким можна сортувати розділ.
/// Sql завжди береться з коду (білий список), а не від користувача:
/// ім'я колонки підставляється в ORDER BY текстом, тому 0 SQL-ін'єкцій.
/// </summary>
public record SortField(string Label, string Sql, SortKind Kind);

/// <summary>Обране поле та напрямок.</summary>
public record SortOption(SortField Field, bool Descending)
{
    public string DirectionText => Field.Kind switch
    {
        SortKind.Text => Descending ? "Я → А" : "А → Я",
        SortKind.Number => Descending ? "за спаданням" : "за зростанням",
        _ => Descending ? "від нових" : "від старих"
    };

    /// <summary>Повний підпис для меню: «Назва: А → Я».</summary>
    public string Label => Field.Label + ": " + DirectionText;

    /// <summary>Короткий підпис для кнопки: «Назва ↑».</summary>
    public string ShortLabel => Field.Label + (Descending ? " ↓" : " ↑");

    /// <summary>Фрагмент ORDER BY (порожні значення завжди в кінці).</summary>
    public string ToOrderBy() => Field.Sql + (Descending ? " DESC" : " ASC") + " NULLS LAST";
}
