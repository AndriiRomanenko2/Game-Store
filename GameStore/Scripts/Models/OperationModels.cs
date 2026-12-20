using System.Globalization;

namespace GameStore;

/// <summary>Гра, яку можна продати (є доступні ключі).</summary>
public record SaleGame(int Id, string Title, decimal Price, int Available)
{
    public string Display =>
        Title + " · " + Price.ToString("F2", CultureInfo.InvariantCulture) + " ₴ · ключів: " + Available;
}

/// <summary>Платформа, для якої в гри є доступні ключі.</summary>
public record SalePlatform(int Id, string Name, int Available)
{
    public string Display => Name + " · доступно: " + Available;
}

/// <summary>Шапка поставки (накладна).</summary>
public record SupplyHeader(int SupplierId, string InvoiceNumber, DateTime Date,
                           string PaymentStatus, string? Comment);

/// <summary>Партія ключів в одній поставці: одна гра, платформа, регіон та ціна.</summary>
public record KeyBatch(int GameId, int PlatformId, string Region, decimal Price,
                       DateTime? Expiry, List<string> Codes);

/// <summary>Опис однієї статистики (запит з агрегатними функціями).</summary>
public record StatisticDef(string Title, string Description, string Aggregates,
                           string Sql, bool UsesPeriod, bool UsesTopCriteria = false);
