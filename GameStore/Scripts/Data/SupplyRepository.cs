using Npgsql;
using NpgsqlTypes;
using GameStore.Scripts.Data;

namespace GameStore;

/// <summary>
/// Приймання поставки: шапка (накладна) і партії ключів записуються однією транзакцією.
/// Якщо хоча б один код ключа повторюється або накладна вже існує, не збережеться нічого.
/// </summary>
public static class SupplyRepository
{
    /// <summary>Створює поставку з партіями ключів і повертає id поставки.</summary>
    public static async Task<int> CreateSupplyAsync(SupplyHeader header, IReadOnlyList<KeyBatch> batches)
    {
        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        // 1. Шапка поставки (дата + поточний час, щоб поставки за день йшли в порядку приймання)
        DateTime supplyDate = DateTime.SpecifyKind(header.Date.Date + DateTime.Now.TimeOfDay, DateTimeKind.Unspecified);

        int supplyId;
        await using (var insert = new NpgsqlCommand(@"
            INSERT INTO Supplies (supplier_id, supply_date, invoice_number, payment_status, comment)
            VALUES (@supplier, @date, @invoice, @status, @comment)
            RETURNING supply_id;", conn, tx))
        {
            insert.Parameters.AddWithValue("supplier", header.SupplierId);
            insert.Parameters.Add(new NpgsqlParameter("date", NpgsqlDbType.Timestamp) { Value = supplyDate });
            insert.Parameters.AddWithValue("invoice", header.InvoiceNumber);
            insert.Parameters.AddWithValue("status", header.PaymentStatus);
            insert.Parameters.Add(new NpgsqlParameter("comment", NpgsqlDbType.Text)
            {
                Value = string.IsNullOrWhiteSpace(header.Comment) ? (object)DBNull.Value : header.Comment
            });

            supplyId = Convert.ToInt32(await insert.ExecuteScalarAsync());
        }

        // 2. Ключі кожної партії одним запитом (unnest розгортає масив кодів у рядки)
        foreach (KeyBatch batch in batches)
        {
            await using var keys = new NpgsqlCommand(@"
                INSERT INTO Activation_Keys
                    (game_id, supply_id, platform_id, key_code, purchase_price, status, region, expiry_date)
                SELECT @game, @supply, @platform, code, @price, 'Доступний', @region, @expiry
                FROM unnest(@codes) AS code;", conn, tx);

            keys.Parameters.AddWithValue("game", batch.GameId);
            keys.Parameters.AddWithValue("supply", supplyId);
            keys.Parameters.AddWithValue("platform", batch.PlatformId);
            keys.Parameters.Add(new NpgsqlParameter("price", NpgsqlDbType.Numeric) { Value = batch.Price });
            keys.Parameters.AddWithValue("region", batch.Region);
            keys.Parameters.Add(new NpgsqlParameter("expiry", NpgsqlDbType.Date)
            {
                Value = batch.Expiry.HasValue ? (object)batch.Expiry.Value : DBNull.Value
            });
            keys.Parameters.Add(new NpgsqlParameter("codes", NpgsqlDbType.Array | NpgsqlDbType.Text)
            {
                Value = batch.Codes.ToArray()
            });

            await keys.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return supplyId;
    }
}
