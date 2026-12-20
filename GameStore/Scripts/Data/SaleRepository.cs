using Npgsql;
using GameStore.Scripts.Data;

namespace GameStore;

/// <summary>
/// Доступ до даних для оформлення продажу. Сам продаж виконується однією транзакцією:
/// вибір вільного ключа, зміна його статусу на «Проданий» і запис у таблицю продажів.
/// </summary>
public static class SaleRepository
{
    // Ключ можна продати: він доступний і термін дії не минув
    private const string AvailableKey =
        "k.status = 'Доступний' AND (k.expiry_date IS NULL OR k.expiry_date >= CURRENT_DATE)";
    private const string ReleasedGame =
    "g.release_date IS NOT NULL AND g.release_date <= CURRENT_DATE";

    /// <summary>Активні ігри, для яких є хоча б один доступний ключ.</summary>
    public static async Task<List<SaleGame>> GetSellableGamesAsync()
    {
        var games = new List<SaleGame>();

        string sql = $@"
            SELECT g.game_id, g.title, g.base_price, COUNT(*) AS available
            FROM Games g
            JOIN Activation_Keys k ON k.game_id = g.game_id
            WHERE g.is_active AND {ReleasedGame} AND {AvailableKey}
            GROUP BY g.game_id, g.title, g.base_price
            ORDER BY g.title;";

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            games.Add(new SaleGame(reader.GetInt32(0), reader.GetString(1),
                                   reader.GetDecimal(2), (int)reader.GetInt64(3)));
        }

        return games;
    }

    /// <summary>Платформи, для яких у гри є доступні ключі (з кількістю).</summary>
    public static async Task<List<SalePlatform>> GetPlatformsAsync(int gameId)
    {
        var platforms = new List<SalePlatform>();

        string sql = $@"
            SELECT p.platform_id, p.name, COUNT(*) AS available
            FROM Activation_Keys k
            JOIN Platforms p ON p.platform_id = k.platform_id
            WHERE k.game_id = @game AND {AvailableKey}
            GROUP BY p.platform_id, p.name
            ORDER BY p.name;";

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("game", gameId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            platforms.Add(new SalePlatform(reader.GetInt32(0), reader.GetString(1), (int)reader.GetInt64(2)));
        }

        return platforms;
    }

    /// <summary>
    /// Оформлює продаж і повертає id продажу. Береться ключ, що спливає першим
    /// (FOR UPDATE SKIP LOCKED не дає продати один ключ двом покупцям одночасно).
    /// Ціна без знижки фіксується на момент продажу (base_price гри).
    /// </summary>
    public static async Task<int> CompleteSaleAsync(int customerId, int gameId, int platformId,
        decimal discountPercent, string paymentMethod, string transactionNumber)
    {
        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        // Перевірка, чи гра вже вийшла
        await using (var checkRelease = new NpgsqlCommand($@"
            SELECT ({ReleasedGame})
            FROM Games g
            WHERE g.game_id = @game;", conn, tx))
        {
            checkRelease.Parameters.AddWithValue("game", gameId);
            object? releasedObj = await checkRelease.ExecuteScalarAsync();
            if (releasedObj is not true)
            {
                throw new InvalidOperationException(
                    "Неможливо продати ключ: гра ще не вийшла.");
            }
        }

        // Вільний ключ: спочатку той, що спливає раніше
        int keyId;

        string pickSql = $@"
            SELECT k.key_id
            FROM Activation_Keys k
            WHERE k.game_id = @game AND k.platform_id = @platform AND {AvailableKey}
            ORDER BY k.expiry_date NULLS LAST, k.key_id
            LIMIT 1
            FOR UPDATE SKIP LOCKED;";

        await using (var pick = new NpgsqlCommand(pickSql, conn, tx))
        {
            pick.Parameters.AddWithValue("game", gameId);
            pick.Parameters.AddWithValue("platform", platformId);

            object? found = await pick.ExecuteScalarAsync();
            if (found is null)
            {
                throw new InvalidOperationException(
                    "Доступні ключі для цієї гри та платформи вже закінчилися.");
            }

            keyId = Convert.ToInt32(found);
        }

        // 2. Ключ стає проданим
        await using (var mark = new NpgsqlCommand(
            "UPDATE Activation_Keys SET status = 'Проданий' WHERE key_id = @key;", conn, tx))
        {
            mark.Parameters.AddWithValue("key", keyId);
            await mark.ExecuteNonQueryAsync();
        }

        // 3. Запис про продаж
        int saleId;
        await using (var insert = new NpgsqlCommand(@"
            INSERT INTO Sales (customer_id, key_id, sale_price, payment_method, discount_percent, transaction_number)
            SELECT @customer, @key, g.base_price, @method, @discount, @transaction
            FROM Games g
            WHERE g.game_id = @game
            RETURNING sale_id;", conn, tx))
        {
            insert.Parameters.AddWithValue("customer", customerId);
            insert.Parameters.AddWithValue("key", keyId);
            insert.Parameters.AddWithValue("method", paymentMethod);
            insert.Parameters.AddWithValue("discount", discountPercent);
            insert.Parameters.AddWithValue("transaction", transactionNumber);
            insert.Parameters.AddWithValue("game", gameId);

            saleId = Convert.ToInt32(await insert.ExecuteScalarAsync());
        }

        await tx.CommitAsync();
        return saleId;
    }

    /// <summary>Стан гри для продажу: чи активна й скільки в неї доступних ключів. null, якщо гри немає.</summary>
    public static async Task<(bool IsReleased, bool IsActive, int Available)?> GetGameAvailabilityAsync(int gameId)
    {
        string sql = $@"
        SELECT ({ReleasedGame}),
               g.is_active,
               (SELECT COUNT(*) FROM Activation_Keys k
                WHERE k.game_id = g.game_id AND {AvailableKey})
        FROM Games g
        WHERE g.game_id = @game;";

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("game", gameId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return (reader.GetBoolean(0), reader.GetBoolean(1), (int)reader.GetInt64(2));
    }
}
