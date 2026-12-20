using GameStore.Scripts.Models;
using Npgsql;
using NpgsqlTypes;

namespace GameStore.Scripts.Data;

/// <summary>
/// Універсальні INSERT / UPDATE / DELETE / SELECT за id для будь-якої таблиці.
/// Назви таблиці та колонок беруться лише з коду розділу (FormField.Key), а всі значення
/// користувача передаються параметрами. Поля типу MultiLookup пропускаються
/// (їх зберігає сам розділ).
/// </summary>
public static class TableCrud
{
    private static List<FormField> Columns(IReadOnlyList<FormField> fields) =>
        fields.Where(f => f.Kind != FormKind.MultiLookup).ToList();

    /// <summary>Додає запис і повертає його id.</summary>
    public static async Task<int> InsertAsync(NpgsqlConnection conn, NpgsqlTransaction? tx,
        string table, string pk, IReadOnlyList<FormField> fields, FormData data)
    {
        List<FormField> cols = Columns(fields);

        await using var cmd = new NpgsqlCommand { Connection = conn, Transaction = tx };

        var names = new List<string>();
        var placeholders = new List<string>();
        for (int i = 0; i < cols.Count; i++)
        {
            names.Add(cols[i].Key);
            placeholders.Add("@p" + i);
            AddParam(cmd, "p" + i, cols[i], data.GetValueOrDefault(cols[i].Key));
        }

        cmd.CommandText =
            $"INSERT INTO {table} ({string.Join(", ", names)}) " +
            $"VALUES ({string.Join(", ", placeholders)}) RETURNING {pk};";

        object? id = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(id);
    }

    /// <summary>Оновлює запис за id.</summary>
    public static async Task UpdateAsync(NpgsqlConnection conn, NpgsqlTransaction? tx,
        string table, string pk, IReadOnlyList<FormField> fields, int id, FormData data)
    {
        List<FormField> cols = Columns(fields);

        await using var cmd = new NpgsqlCommand { Connection = conn, Transaction = tx };

        var sets = new List<string>();
        for (int i = 0; i < cols.Count; i++)
        {
            sets.Add($"{cols[i].Key} = @p{i}");
            AddParam(cmd, "p" + i, cols[i], data.GetValueOrDefault(cols[i].Key));
        }

        cmd.Parameters.AddWithValue("id", id);
        cmd.CommandText = $"UPDATE {table} SET {string.Join(", ", sets)} WHERE {pk} = @id;";

        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Видаляє запис за id (порушення зовнішніх ключів викличе PostgresException).</summary>
    public static async Task DeleteAsync(string table, string pk, int id)
    {
        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand($"DELETE FROM {table} WHERE {pk} = @id;", conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Читає запис за id у вигляді значень форми.</summary>
    public static async Task<FormData> LoadAsync(string table, string pk,
        IReadOnlyList<FormField> fields, int id)
    {
        List<FormField> cols = Columns(fields);

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        string sql = $"SELECT {string.Join(", ", cols.Select(c => c.Key))} FROM {table} WHERE {pk} = @id;";
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            throw new InvalidOperationException("Запис не знайдено (можливо, його вже видалено).");
        }

        var data = new FormData();
        for (int i = 0; i < cols.Count; i++)
        {
            data[cols[i].Key] = ReadValue(reader, i, cols[i].Kind);
        }

        return data;
    }

    private static object? ReadValue(NpgsqlDataReader reader, int index, FormKind kind)
    {
        if (reader.IsDBNull(index))
        {
            return kind == FormKind.Bool ? false : null;
        }

        switch (kind)
        {
            case FormKind.Number: return reader.GetDecimal(index);
            case FormKind.Date: return reader.GetDateTime(index);
            case FormKind.Bool: return reader.GetBoolean(index);
            case FormKind.Lookup: return reader.GetInt32(index);
            default: return reader.GetString(index);
        }
    }

    private static void AddParam(NpgsqlCommand cmd, string name, FormField field, object? value)
    {
        NpgsqlDbType type = field.Kind switch
        {
            FormKind.Number => NpgsqlDbType.Numeric,
            FormKind.Date => NpgsqlDbType.Date,
            FormKind.Bool => NpgsqlDbType.Boolean,
            FormKind.Lookup => NpgsqlDbType.Integer,
            _ => NpgsqlDbType.Text
        };

        cmd.Parameters.Add(new NpgsqlParameter(name, type) { Value = value ?? DBNull.Value });
    }
}
