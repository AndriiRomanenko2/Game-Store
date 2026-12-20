using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>
/// Розділ програми зі списком записів (ігри, ключі, покупці, ...).
/// Описує лише те, що відрізняється між таблицями. Пошук, сортування, фільтр та підсвічування
/// у вікні універсальні й працюють з будь-яким розділом.
/// Щоб додати новий розділ: клас рядка (ListRow), клас розділу (ListSection),
/// два шаблони в XAML і один рядок реєстрації в MainWindow.
/// </summary>
public abstract class ListSection
{
    /// <summary>Назва пункту меню зліва (має збігатися з написом у меню).</summary>
    public abstract string Name { get; }

    /// <summary>Підзаголовок над списком, напр. «Каталог ігор магазину».</summary>
    public abstract string Caption { get; }

    /// <summary>Підказка в полі пошуку.</summary>
    public abstract string SearchHint { get; }

    /// <summary>Ключі шаблонів у MainWindow.xaml: рядок списку та панель деталей.</summary>
    public abstract string RowTemplate { get; }
    public abstract string DetailsTemplate { get; }

    /// <summary>Поля, за якими можна сортувати (білий список).</summary>
    public abstract IReadOnlyList<SortField> SortFields { get; }

    /// <summary>Сортування за замовчуванням: перше поле за зростанням.</summary>
    public SortOption DefaultSort => new(SortFields[0], false);

    /// <summary>
    /// Поля, за якими можна фільтрувати (білий список). Порожній перелік - розділ без фільтра.
    /// Діалог фільтра будується за цим переліком автоматично.
    /// </summary>
    public virtual IReadOnlyList<FilterField> FilterFields => Array.Empty<FilterField>();

    /// <summary>Завантажує рядки розділу з БД у заданому порядку та з накладеним фільтром.</summary>
    public abstract Task<List<ListRow>> LoadAsync(SortOption sort, FilterState filter);

    /// <summary>Повертає id записів, що відповідають тексту пошуку (повний або частковий збіг).</summary>
    public abstract Task<HashSet<int>> SearchIdsAsync(string text);

    // Додавання, редагування, видалення

    /// <summary>true, якщо розділ підтримує кнопки «Додати», «Редагувати», «Видалити».</summary>
    public virtual bool CanEdit => false;

    /// <summary>Заголовки форми, напр. «Нова гра» та «Редагування гри».</summary>
    public virtual string NewTitle => "Новий запис";
    public virtual string EditTitle => "Редагування запису";

    /// <summary>Поля форми (білий список колонок). Форма будується за ними автоматично.</summary>
    public virtual IReadOnlyList<FormField> FormFields => Array.Empty<FormField>();

    /// <summary>
    /// Якщо запис редагувати не можна (наприклад, проданий ключ), повертає пояснення для
    /// користувача; інакше null.
    /// </summary>
    public virtual string? EditBlockedReason(ListRow row) => null;

    /// <summary>Початкові значення форми для нового запису (значення за замовчуванням).</summary>
    public virtual FormData NewForm() => new();

    /// <summary>Читає запис для редагування.</summary>
    public virtual Task<FormData> LoadFormAsync(int id) => throw new NotSupportedException();

    /// <summary>Додає запис і повертає його id.</summary>
    public virtual Task<int> InsertAsync(FormData data) => throw new NotSupportedException();

    /// <summary>Зберігає зміни запису.</summary>
    public virtual Task UpdateAsync(int id, FormData data) => throw new NotSupportedException();

    /// <summary>Видаляє запис (якщо він використовується в інших таблицях, БД відмовить, RESTRICT).</summary>
    public virtual Task DeleteAsync(int id) => throw new NotSupportedException();

    /// <summary> Догружає міні-списки пов'язаних записів для вибраного рядка.
    /// Викликається з MainWindow при зміні виділення (lazy — тільки коли рядок відкрили).
    /// </summary>
    public virtual Task EnsureRelatedLoadedAsync(ListRow row) => Task.CompletedTask;

    /// <summary>
    /// Назва одного запису в однині для повідомлень користувачу
    /// (напр. «гра», «жанр», «ключ»). Використовується в DbErrors.
    /// </summary>
    public virtual string EntityLabel => "запис";
    public virtual Func<FormData, string?>? CustomValidator => null;
}
