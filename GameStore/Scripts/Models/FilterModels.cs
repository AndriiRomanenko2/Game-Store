namespace GameStore.Scripts.Models;

/// <summary>Тип поля фільтра.</summary>
public enum FilterKind
{
    Choice,        // вибір значень зі списку за id (галочки)
    TextChoice,    // вибір текстових значень (статус, країна, спосіб оплати...)
    NumberRange,   // діапазон чисел (від / до)
    DateRange      // діапазон дат (від / до)
}

/// <summary>Один варіант у списку вибору (наприклад, видавець).</summary>
public record FilterOption(int Id, string Text);

/// <summary>
/// Поле фільтра розділу. Sql завжди береться з коду (білий список), а не від користувача:
///   Choice               - умова з місцем для параметра {p}, напр. "g.publisher_id = ANY({p})"
///   NumberRange/DateRange - вираз колонки, напр. "g.base_price"
/// LoadOptions потрібен лише для Choice: повертає варіанти для галочок.
/// </summary>
public record FilterField(string Key, string Label, FilterKind Kind, string Sql,
                          Func<Task<List<FilterOption>>>? LoadOptions = null);

/// <summary>Значення одного поля фільтра, введені користувачем.</summary>
public class FilterValue
{
    public HashSet<int> Selected { get; } = new();
    public HashSet<string> SelectedText { get; } = new();
    public decimal? NumMin { get; set; }
    public decimal? NumMax { get; set; }
    public DateTime? DateMin { get; set; }
    public DateTime? DateMax { get; set; }

    public bool IsEmpty =>
        Selected.Count == 0 && SelectedText.Count == 0 && NumMin is null && NumMax is null && DateMin is null && DateMax is null;
}

/// <summary>Усі значення фільтра розділу (за ключем поля).</summary>
public class FilterState
{
    private readonly Dictionary<string, FilterValue> _values = new();

    public FilterValue Get(string key)
    {
        if (!_values.TryGetValue(key, out FilterValue? value))
        {
            value = new FilterValue();
            _values[key] = value;
        }

        return value;
    }

    /// <summary>true, якщо жодне поле не заповнено (фільтр не накладено).</summary>
    public bool IsEmpty => _values.Values.All(v => v.IsEmpty);
}
