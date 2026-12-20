using GameStore.Scripts.Models;
using Npgsql;
using NpgsqlTypes;

namespace GameStore.Scripts.Data;

/// <summary>
/// Доступ до даних про ігри (чистий SQL через Npgsql).
/// </summary>
public static class GameRepository
{
    // Гра + видавець + розробник + жанри (рядком) + кількість ключів за статусами.
    // Запит збирається з частин: SELECT/FROM, необов'язковий WHERE (фільтр), GROUP BY, ORDER BY.
    private const string SelectFromSql = @"
        SELECT g.game_id,
               g.title,
               g.description,
               g.release_date,
               g.base_price,
               g.system_requirements,
               g.age_rating,
               g.is_active,
               p.name AS publisher,
               d.name AS developer,
               COALESCE((SELECT string_agg(gn.name, ', ' ORDER BY gn.name)
                         FROM Game_Genres gg
                         JOIN Genres gn ON gn.genre_id = gg.genre_id
                         WHERE gg.game_id = g.game_id), '') AS genres,
               COUNT(k.key_id) FILTER (WHERE k.status = 'Доступний')   AS keys_available,
               COUNT(k.key_id) FILTER (WHERE k.status = 'Проданий')    AS keys_sold,
               COUNT(k.key_id) FILTER (WHERE k.status = 'Блокований')  AS keys_blocked
        FROM Games g
        JOIN Publishers p ON p.publisher_id = g.publisher_id
        JOIN Developers d ON d.developer_id = g.developer_id
        LEFT JOIN Activation_Keys k ON k.game_id = g.game_id";

    private const string GroupBySql = " GROUP BY g.game_id, p.name, d.name";

    // Пошук за повним або частковим збігом (без урахування регістру):
    // назва гри, видавець, розробник.
    private const string SearchSql = @"
        SELECT g.game_id
        FROM Games g
        JOIN Publishers p ON p.publisher_id = g.publisher_id
        JOIN Developers d ON d.developer_id = g.developer_id
        WHERE g.title ILIKE @pattern
           OR p.name  ILIKE @pattern
           OR d.name  ILIKE @pattern;";

    public static async Task<List<GameItem>> GetAllAsync(
        SortOption sort, IReadOnlyList<FilterField> filterFields, FilterState filter)
    {
        var result = new List<GameItem>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand { Connection = conn };

        // Умови фільтра (WHERE) разом з параметрами; значення користувача йдуть лише параметрами
        string where = FilterSql.BuildWhere(filterFields, filter, cmd);

        // Поле сортування береться з білого списку (SortField), додатково впорядковуємо за назвою
        cmd.CommandText = SelectFromSql
                          + (where.Length > 0 ? " WHERE " + where : string.Empty)
                          + GroupBySql
                          + " ORDER BY " + sort.ToOrderBy() + ", g.title ASC;";

        await using var reader = await cmd.ExecuteReaderAsync();

        int oId = reader.GetOrdinal("game_id");
        int oTitle = reader.GetOrdinal("title");
        int oDescription = reader.GetOrdinal("description");
        int oRelease = reader.GetOrdinal("release_date");
        int oPrice = reader.GetOrdinal("base_price");
        int oSysReq = reader.GetOrdinal("system_requirements");
        int oAge = reader.GetOrdinal("age_rating");
        int oActive = reader.GetOrdinal("is_active");
        int oPublisher = reader.GetOrdinal("publisher");
        int oDeveloper = reader.GetOrdinal("developer");
        int oGenres = reader.GetOrdinal("genres");
        int oAvailable = reader.GetOrdinal("keys_available");
        int oSold = reader.GetOrdinal("keys_sold");
        int oBlocked = reader.GetOrdinal("keys_blocked");

        while (await reader.ReadAsync())
        {
            string genres = reader.GetString(oGenres);

            result.Add(new GameItem
            {
                GameId = reader.GetInt32(oId),
                Title = reader.GetString(oTitle),
                Description = reader.IsDBNull(oDescription) ? string.Empty : reader.GetString(oDescription),
                ReleaseDate = reader.IsDBNull(oRelease) ? null : reader.GetDateTime(oRelease),
                BasePrice = reader.GetDecimal(oPrice),
                SystemRequirements = reader.IsDBNull(oSysReq) ? string.Empty : reader.GetString(oSysReq),
                AgeRating = reader.GetString(oAge),
                IsActive = reader.GetBoolean(oActive),
                Publisher = reader.GetString(oPublisher),
                Developer = reader.GetString(oDeveloper),
                Genres = genres.Length == 0 ? Array.Empty<string>() : genres.Split(", "),
                KeysAvailable = (int)reader.GetInt64(oAvailable),
                KeysSold = (int)reader.GetInt64(oSold),
                KeysBlocked = (int)reader.GetInt64(oBlocked)
            });
        }

        return result;
    }

    /// <summary>
    /// Повертає id ігор, у яких назва, видавець або розробник містять введений текст.
    /// </summary>
    public static async Task<HashSet<int>> SearchIdsAsync(string text)
    {
        var ids = new HashSet<int>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(SearchSql, conn);
        cmd.Parameters.AddWithValue("pattern", "%" + EscapeLike(text) + "%");

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetInt32(0));
        }

        return ids;
    }

    /// <summary>Id жанрів гри (для форми редагування).</summary>
    public static async Task<HashSet<int>> GetGenreIdsAsync(int gameId)
    {
        var ids = new HashSet<int>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand("SELECT genre_id FROM Game_Genres WHERE game_id = @id;", conn);
        cmd.Parameters.AddWithValue("id", gameId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetInt32(0));
        }

        return ids;
    }

    /// <summary>
    /// Зберігає жанри гри: старі зв'язки видаляються, обрані додаються (у межах переданої транзакції).
    /// </summary>
    public static async Task SaveGenresAsync(NpgsqlConnection conn, NpgsqlTransaction tx,
                                             int gameId, HashSet<int> genreIds)
    {
        await using (var delete = new NpgsqlCommand("DELETE FROM Game_Genres WHERE game_id = @id;", conn, tx))
        {
            delete.Parameters.AddWithValue("id", gameId);
            await delete.ExecuteNonQueryAsync();
        }

        if (genreIds.Count == 0) return;

        await using var insert = new NpgsqlCommand(
            "INSERT INTO Game_Genres (game_id, genre_id) SELECT @id, g FROM unnest(@genres) AS g;", conn, tx);
        insert.Parameters.AddWithValue("id", gameId);
        insert.Parameters.Add(new NpgsqlParameter("genres", NpgsqlDbType.Array | NpgsqlDbType.Integer)
        {
            Value = genreIds.ToArray()
        });
        await insert.ExecuteNonQueryAsync();
    }

    /// <summary>Екранує службові символи LIKE (\ % _), щоб вони шукалися як звичайний текст.</summary>
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
