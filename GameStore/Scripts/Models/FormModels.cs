namespace GameStore.Scripts.Models;

/// <summary>Тип поля форми додавання / редагування.</summary>
public enum FormKind
{
    Text,          // однорядковий текст
    LongText,      // багаторядковий текст
    Number,        // число (десяткове, не менше нуля)
    Date,          // дата дд.мм.рррр
    Bool,          // галочка
    Lookup,        // вибір одного значення зі списку (зовнішній ключ, випадаючий список)
    MultiLookup,   // вибір кількох значень (зв'язок «багато до багатьох»), обробляє сам розділ
    Option         // вибір зі списку фіксованих текстових значень
}

/// <summary>
/// Поле форми. Key - це ім'я колонки в таблиці (беремо з коду, а не від користувача);
/// для MultiLookup це просто ім'я поля, його зберігає сам розділ.
/// LoadOptions потрібен для Lookup / MultiLookup, Options - для Option.
/// </summary>
public record FormField(string Key, string Label, FormKind Kind,
                        bool Required = false,
                        string? Hint = null,
                        Func<Task<List<FilterOption>>>? LoadOptions = null,
                        string[]? Options = null,
                        string? LookupSectionName = null);

/// <summary>
/// Значення полів форми за ключем поля. Типи значень:
/// Text/LongText/Option - string, Number - decimal, Date - DateTime, Bool - bool,
/// Lookup - int, MultiLookup - HashSet&lt;int&gt;. Порожнє необов'язкове значення - null.
/// </summary>
public class FormData : Dictionary<string, object?>
{
}
