using System;
using System.IO;
using System.Text.Json;
using Npgsql;

namespace GameStore.Scripts.Data;

/// <summary>
/// Підключення до бази даних PostgreSQL. Рядок підключення читається з JSON без перекомпіляції.
/// </summary>
public static class Db
{
    private const string ConfigFileName = "JSON/appsettings.json";

    private static readonly Lazy<string> ConnectionStringLazy = new(LoadConnectionString);

    public static string ConnectionString => ConnectionStringLazy.Value;

    /// <summary>Створює нове (ще не відкрите) з'єднання з БД.</summary>
    public static NpgsqlConnection CreateConnection() => new(ConnectionString);

    private static string LoadConnectionString()
    {
        var path = Path.Combine(AppContext.BaseDirectory, ConfigFileName);
        if (!File.Exists(path))
            throw new InvalidOperationException(
            $"Не знайдено файл для завантаження БД.");

        using var stream = File.OpenRead(path);
        using var doc = JsonDocument.Parse(stream);

        if (doc.RootElement.TryGetProperty("ConnectionStrings", out var section) &&
            section.TryGetProperty("Default", out var conn) &&
            !string.IsNullOrWhiteSpace(conn.GetString()))
        {
            return conn.GetString()!;
        }

        throw new InvalidOperationException(
            $"Не знайдено ConnectionStrings:Default у файлі {path}.");
    }
}