using GameStore.Scripts.Models;
using Npgsql;

namespace GameStore.Scripts.Data;

/// <summary>Завантаження довідкових значень (id + назва) для списків вибору у фільтрах.</summary>
public static class Lookups
{
    /// <summary>
    /// Виконує запит, що повертає два стовпці: id (int) та назву (текст).
    /// SQL береться лише з коду розділу.
    /// </summary>
    public static async Task<List<FilterOption>> GetOptionsAsync(string sql)
    {
        var options = new List<FilterOption>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            options.Add(new FilterOption(reader.GetInt32(0), reader.GetString(1)));
        }

        return options;
    }

    /// <summary>
    /// Варіанти з одного текстового стовпця (наприклад, SELECT DISTINCT country ...).
    /// Id не використовується (0): значенням є сам текст.
    /// </summary>
    public static async Task<List<FilterOption>> GetTextOptionsAsync(string sql)
    {
        var options = new List<FilterOption>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            options.Add(new FilterOption(0, reader.GetString(0)));
        }

        return options;
    }

    /// <summary>Завантажувач текстових варіантів із БД (для FilterField.LoadOptions).</summary>
    public static Func<Task<List<FilterOption>>> TextOptions(string sql) =>
        () => GetTextOptionsAsync(sql);

    /// <summary>Фіксований перелік текстових варіантів (для FilterField.LoadOptions).</summary>
    public static Func<Task<List<FilterOption>>> Fixed(params string[] values) =>
        () => Task.FromResult(values.Select(v => new FilterOption(0, v)).ToList());
}
