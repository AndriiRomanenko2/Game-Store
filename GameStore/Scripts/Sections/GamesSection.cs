using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>Розділ «Ігри».</summary>
public class GamesSection : ListSection
{
    private const string Table = "Games";
    private const string Pk = "game_id";
    private static readonly DateTime MinReleaseDate = new(1950, 1, 1);
    public override Func<FormData, string?>? CustomValidator => ValidateReleaseDate;

    public override string Name => "Ігри";
    public override string Caption => "Каталог ігор магазину";
    public override string SearchHint => "Пошук за назвою, видавцем, розробником…";

    public override string RowTemplate => "GameRowTemplate";
    public override string DetailsTemplate => "GameDetailsTemplate";

    // Варіанти для списків (використовуються і у фільтрі, і у формі)
    private static Task<List<FilterOption>> PublisherOptions() =>
        Lookups.GetOptionsAsync("SELECT publisher_id, name FROM Publishers ORDER BY name");

    private static Task<List<FilterOption>> DeveloperOptions() =>
        Lookups.GetOptionsAsync("SELECT developer_id, name FROM Developers ORDER BY name");

    private static Task<List<FilterOption>> GenreOptions() =>
        Lookups.GetOptionsAsync("SELECT genre_id, name FROM Genres ORDER BY name");

    // Сортування

    public override IReadOnlyList<SortField> SortFields { get; } = new[]
    {
        new SortField("Назва", "g.title", SortKind.Text),
        new SortField("Ціна", "g.base_price", SortKind.Number),
        new SortField("Дата виходу", "g.release_date", SortKind.Date)
    };

    // Фільтр
    // {p} - місце для параметра запиту

    public override IReadOnlyList<FilterField> FilterFields { get; } = new[]
    {
        new FilterField("genre", "Жанр", FilterKind.Choice,
            "EXISTS (SELECT 1 FROM Game_Genres fg WHERE fg.game_id = g.game_id AND fg.genre_id = ANY({p}))",
            GenreOptions),

        new FilterField("publisher", "Видавець", FilterKind.Choice,
            "g.publisher_id = ANY({p})", PublisherOptions),

        new FilterField("developer", "Розробник", FilterKind.Choice,
            "g.developer_id = ANY({p})", DeveloperOptions),

        new FilterField("price", "Ціна, ₴", FilterKind.NumberRange, "g.base_price"),

        new FilterField("release", "Дата виходу", FilterKind.DateRange, "g.release_date")
    };

    // Форма додавання / редагування
    // Key = ім'я колонки в таблиці Games (поле «genres» зберігається окремо, у Game_Genres)

    public override bool CanEdit => true;
    public override string NewTitle => "Нова гра";
    public override string EditTitle => "Редагування гри";
    public override string EntityLabel => "гра";

    public override IReadOnlyList<FormField> FormFields { get; } = new[]
    {
        new FormField("title", "Назва", FormKind.Text, Required: true),

        new FormField("publisher_id", "Видавець", FormKind.Lookup, 
            Required: true, LoadOptions: PublisherOptions, LookupSectionName: "Видавці"),

        new FormField("developer_id", "Розробник", FormKind.Lookup, 
            Required: true, LoadOptions: DeveloperOptions, LookupSectionName: "Розробники"),

        new FormField("release_date", "Дата виходу", FormKind.Date),
        new FormField("base_price", "Базова ціна, ₴", FormKind.Number, Required: true),
        new FormField("age_rating", "Вікові обмеження", FormKind.Option, Required: true,
                      Options: new[] { "3+", "7+", "12+", "16+", "18+" }),

        new FormField("genres", "Жанри", FormKind.MultiLookup, LoadOptions: GenreOptions, LookupSectionName: "Жанри"),
        new FormField("description", "Опис", FormKind.LongText),
        new FormField("system_requirements", "Системні вимоги", FormKind.LongText),
        new FormField("is_active", "Гра доступна для продажу", FormKind.Bool)
    };

    public override FormData NewForm() => new()
    {
        ["age_rating"] = "12+",
        ["is_active"] = true
    };

    public override async Task<FormData> LoadFormAsync(int id)
    {
        FormData data = await TableCrud.LoadAsync(Table, Pk, FormFields, id);
        data["genres"] = await GameRepository.GetGenreIdsAsync(id);
        return data;
    }

    public override async Task<int> InsertAsync(FormData data)
    {
        string? releaseError = ValidateReleaseDate(data);
        if (releaseError != null)
            throw new InvalidOperationException(releaseError);

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        int id = await TableCrud.InsertAsync(conn, tx, Table, Pk, FormFields, data);
        await GameRepository.SaveGenresAsync(conn, tx, id, GenresOf(data));

        await tx.CommitAsync();
        return id;
    }

    public override async Task UpdateAsync(int id, FormData data)
    {
        string? releaseError = ValidateReleaseDate(data);
        if (releaseError != null)
            throw new InvalidOperationException(releaseError);

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await TableCrud.UpdateAsync(conn, tx, Table, Pk, FormFields, id, data);
        await GameRepository.SaveGenresAsync(conn, tx, id, GenresOf(data));

        await tx.CommitAsync();
    }

    // Видалення гри, у якої є ключі, забороняє БД (RESTRICT); зв'язки з жанрами видаляються каскадно
    public override Task DeleteAsync(int id) => TableCrud.DeleteAsync(Table, Pk, id);

    private static HashSet<int> GenresOf(FormData data) =>
        data.TryGetValue("genres", out object? value) && value is HashSet<int> set
            ? set
            : new HashSet<int>();

    // Завантаження та пошук

    public override async Task<List<ListRow>> LoadAsync(SortOption sort, FilterState filter)
    {
        List<GameItem> games = await GameRepository.GetAllAsync(sort, FilterFields, filter);
        return games.Cast<ListRow>().ToList();
    }

    public override Task<HashSet<int>> SearchIdsAsync(string text) =>
        GameRepository.SearchIdsAsync(text);

    private static string? ValidateReleaseDate(FormData data)
    {
        if (!data.TryGetValue("release_date", out object? raw) || raw is null)
            return null;

        DateTime? releaseDate = raw switch
        {
            DateTime dt => dt.Date,
            DateOnly d => d.ToDateTime(TimeOnly.MinValue),
            string s when DateTime.TryParse(s, out DateTime parsed) => parsed.Date,
            _ => null
        };

        if (releaseDate.HasValue && releaseDate.Value < MinReleaseDate)
            return $"Дата виходу не може бути раніше {MinReleaseDate:dd.MM.yyyy}.";

        return null;
    }
}
