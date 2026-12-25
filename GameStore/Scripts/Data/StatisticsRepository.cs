using System.Data;
using Npgsql;
using NpgsqlTypes;
using GameStore.Scripts.Data;

namespace GameStore;

public enum TopBuyerCriterion
{
    PurchaseCount,
    TotalSpent,
    AverageCheck,
    MaxSinglePurchase,
    UniqueGamesCount
}

public sealed record TopBuyerCriterionOption(TopBuyerCriterion Criterion, string Label);

/// <summary>
/// Статистики магазину. Кожна - окремий запит із агрегатними функціями (COUNT, SUM, AVG, MAX, MIN),
/// групуванням і сортуванням; частина використовує оконну функцію RANK або DENSE_RANK, CASE та FILTER.
/// Статистики з UsesPeriod = true приймають необов'язковий період за датою продажу.
/// Назви стовпців (псевдоніми) без крапок і дужок, щоб DataGrid коректно їх прив'язував.
/// </summary>
public static class StatisticsRepository
{
    // Сума до сплати за продаж (після знижки); псевдонім s = Sales
    private const string Final = "(s.sale_price * (1 - s.discount_percent / 100))";

    // Необов'язковий період за датою продажу
    private const string Period =
        "(@date_from IS NULL OR s.sale_date::date >= @date_from) AND (@date_to IS NULL OR s.sale_date::date <= @date_to)";

    public static IReadOnlyList<TopBuyerCriterionOption> TopBuyerCriteria { get; } = new[]
    {
        new TopBuyerCriterionOption(TopBuyerCriterion.PurchaseCount, "Кількість покупок"),
        new TopBuyerCriterionOption(TopBuyerCriterion.TotalSpent, "Сума покупок (₴)"),
        new TopBuyerCriterionOption(TopBuyerCriterion.AverageCheck, "Середній чек (₴)"),
        new TopBuyerCriterionOption(TopBuyerCriterion.MaxSinglePurchase, "Максимальний чек (₴)"),
        new TopBuyerCriterionOption(TopBuyerCriterion.UniqueGamesCount, "Різних ігор куплено")
    };

    private static readonly StatisticDef TopBuyersDef = new(
        "Найактивніші покупці",
        "Відображає лише лідера або всіх покупців, які розділили максимальне значення за обраним критерієм.",
        "DENSE_RANK, COUNT, SUM, AVG, MAX",
        string.Empty,
        true,
        true);

    public static IReadOnlyList<StatisticDef> All { get; } = new[]
    {
        new StatisticDef(
            "Динаміка продажів за місяцями",
            "Скільки продано, яка виручка, прибуток і середній чек у кожному місяці.",
            "COUNT, SUM, AVG",
            $"""
            SELECT to_char(date_trunc('month', s.sale_date), 'YYYY-MM') AS "Місяць",
                   COUNT(*) AS "Продажів",
                   ROUND(SUM({Final}), 2) AS "Виручка ₴",
                   ROUND(SUM({Final} - k.purchase_price), 2) AS "Прибуток ₴",
                   ROUND(AVG({Final}), 2) AS "Середній чек ₴",
                   ROUND(AVG(s.discount_percent), 1) AS "Середня знижка %"
            FROM Sales s
            JOIN Activation_Keys k ON k.key_id = s.key_id
            WHERE {Period}
            GROUP BY date_trunc('month', s.sale_date)
            ORDER BY date_trunc('month', s.sale_date)
            """,
            true),

        new StatisticDef(
            "Рейтинг ігор за прибутком",
            "Які ігри приносять найбільше прибутку та яка їх рентабельність (прибуток від виручки).",
            "COUNT, SUM, MAX",
            $"""
            SELECT g.title AS "Гра",
                   COUNT(*) AS "Продано шт",
                   ROUND(SUM({Final}), 2) AS "Виручка ₴",
                   ROUND(SUM({Final} - k.purchase_price), 2) AS "Прибуток ₴",
                   ROUND(100 * SUM({Final} - k.purchase_price) / NULLIF(SUM({Final}), 0), 1) AS "Рентабельність %",
                   to_char(MAX(s.sale_date), 'DD.MM.YYYY') AS "Останній продаж"
            FROM Sales s
            JOIN Activation_Keys k ON k.key_id = s.key_id
            JOIN Games g ON g.game_id = k.game_id
            WHERE {Period}
            GROUP BY g.game_id, g.title
            ORDER BY SUM({Final} - k.purchase_price) DESC, g.title
            """,
            true),

        new StatisticDef(
            "Залишки ключів за іграми та платформами",
            "Скільки ключів доступно, продано й заблоковано. Спочатку ті позиції, де залишок найменший.",
            "COUNT FILTER, AVG, MIN",
            """
            SELECT g.title AS "Гра",
                   p.name AS "Платформа",
                   COUNT(*) FILTER (WHERE k.status = 'Доступний') AS "Доступно",
                   COUNT(*) FILTER (WHERE k.status = 'Проданий') AS "Продано",
                   COUNT(*) FILTER (WHERE k.status = 'Блокований') AS "Заблоковано",
                   ROUND(AVG(k.purchase_price), 2) AS "Середня закупівля ₴",
                   COALESCE(to_char(MIN(k.expiry_date) FILTER (WHERE k.status = 'Доступний'), 'DD.MM.YYYY'), '—')
                       AS "Найближчий термін дії"
            FROM Activation_Keys k
            JOIN Games g ON g.game_id = k.game_id
            JOIN Platforms p ON p.platform_id = k.platform_id
            GROUP BY g.game_id, g.title, p.platform_id, p.name
            ORDER BY COUNT(*) FILTER (WHERE k.status = 'Доступний'), g.title, p.name
            """,
            false),

        new StatisticDef(
            "Рейтинг покупців",
            "Рейтинг покупців за витраченою сумою (оконна функція RANK), кількість покупок і середній чек.",
            "RANK, COUNT, SUM, AVG, MAX",
            $"""
            SELECT RANK() OVER (ORDER BY SUM({Final}) DESC) AS "Місце",
                   c.nickname AS "Покупець",
                   COUNT(*) AS "Покупок",
                   ROUND(SUM({Final}), 2) AS "Витрачено ₴",
                   ROUND(AVG({Final}), 2) AS "Середній чек ₴",
                   date_part('year', age(c.birth_date))::int AS "Вік",
                   to_char(MAX(s.sale_date), 'DD.MM.YYYY') AS "Остання покупка"
            FROM Sales s
            JOIN Customers c ON c.customer_id = s.customer_id
            WHERE {Period}
            GROUP BY c.customer_id, c.nickname, c.birth_date
            ORDER BY SUM({Final}) DESC, c.nickname
            """,
            true),

        TopBuyersDef,

        new StatisticDef(
            "Ефективність постачальників",
            "Скільки ключів закуплено в кожного постачальника, яка частка продана та який прибуток вони принесли.",
            "COUNT DISTINCT, SUM, AVG",
            $"""
            SELECT su.company_name AS "Постачальник",
                   COUNT(DISTINCT sp.supply_id) AS "Поставок",
                   COUNT(k.key_id) AS "Ключів",
                   ROUND(COALESCE(SUM(k.purchase_price), 0), 2) AS "Закуплено на ₴",
                   ROUND(AVG(k.purchase_price), 2) AS "Середня ціна ключа ₴",
                   COUNT(s.sale_id) AS "Продано",
                   ROUND(100.0 * COUNT(s.sale_id) / NULLIF(COUNT(k.key_id), 0), 1) AS "Частка проданих %",
                   ROUND(COALESCE(SUM({Final} - k.purchase_price), 0), 2) AS "Прибуток ₴"
            FROM Suppliers su
            LEFT JOIN Supplies sp ON sp.supplier_id = su.supplier_id
            LEFT JOIN Activation_Keys k ON k.supply_id = sp.supply_id
            LEFT JOIN Sales s ON s.key_id = k.key_id
            GROUP BY su.supplier_id, su.company_name
            ORDER BY COALESCE(SUM({Final} - k.purchase_price), 0) DESC, su.company_name
            """,
            false),

        new StatisticDef(
            "Покупці за віковими групами",
            "Як поводяться різні вікові групи: скільки покупців, покупок, яка виручка та середній чек.",
            "CASE, COUNT DISTINCT, SUM, AVG",
            $"""
            SELECT CASE WHEN a.age < 18 THEN '12-17'
                        WHEN a.age < 25 THEN '18-24'
                        WHEN a.age < 35 THEN '25-34'
                        ELSE '35 і більше' END AS "Вікова група",
                   COUNT(DISTINCT c.customer_id) AS "Покупців",
                   COUNT(*) AS "Покупок",
                   ROUND(SUM({Final}), 2) AS "Виручка ₴",
                   ROUND(AVG({Final}), 2) AS "Середній чек ₴"
            FROM Sales s
            JOIN Customers c ON c.customer_id = s.customer_id
            CROSS JOIN LATERAL (SELECT date_part('year', age(c.birth_date))::int AS age) a
            WHERE {Period}
            GROUP BY 1
            ORDER BY MIN(a.age)
            """,
            true)
    };

    public static string BuildTopBuyersSql(TopBuyerCriterion criterion)
    {
        string rankOrderExpr = criterion switch
        {
            TopBuyerCriterion.PurchaseCount => "COUNT(*)",
            TopBuyerCriterion.TotalSpent => $"ROUND(SUM({Final})::numeric, 2)",
            TopBuyerCriterion.AverageCheck => $"ROUND(AVG({Final})::numeric, 2)",
            TopBuyerCriterion.MaxSinglePurchase => "COALESCE(mr.max_receipt, 0)",
            TopBuyerCriterion.UniqueGamesCount => "COUNT(DISTINCT k.game_id)",
            _ => throw new ArgumentOutOfRangeException(nameof(criterion), criterion, null)
        };

        return $"""
           WITH ReceiptTotals AS (
               SELECT s.customer_id,
                      COALESCE(NULLIF(BTRIM(s.transaction_number), ''), 'sale_' || s.sale_id::text) AS receipt_key,
                      ROUND(SUM({Final})::numeric, 2) AS receipt_total
               FROM Sales s
               WHERE {Period}
               GROUP BY s.customer_id,
                        COALESCE(NULLIF(BTRIM(s.transaction_number), ''), 'sale_' || s.sale_id::text)
           ),
           MaxReceiptByBuyer AS (
               SELECT customer_id,
                      ROUND(MAX(receipt_total)::numeric, 2) AS max_receipt
               FROM ReceiptTotals
               GROUP BY customer_id
           ),
           BuyerMetrics AS (
               SELECT c.customer_id,
                      c.nickname AS "Покупець",
                      COUNT(*) AS "Покупок",
                      COUNT(DISTINCT k.game_id) AS "Різних ігор",
                      ROUND(SUM({Final})::numeric, 2) AS "Витрачено ₴",
                      ROUND(AVG({Final})::numeric, 2) AS "Середній чек ₴",
                      COALESCE(mr.max_receipt, 0)::numeric AS "Макс чек ₴",
                      date_part('year', age(c.birth_date))::int AS "Вік",
                      to_char(MAX(s.sale_date), 'DD.MM.YYYY') AS "Остання покупка",
                      DENSE_RANK() OVER (ORDER BY {rankOrderExpr} DESC) AS rnk
               FROM Sales s
               JOIN Customers c ON c.customer_id = s.customer_id
               JOIN Activation_Keys k ON k.key_id = s.key_id
               LEFT JOIN MaxReceiptByBuyer mr ON mr.customer_id = c.customer_id
               WHERE {Period}
               GROUP BY c.customer_id, c.nickname, c.birth_date, mr.max_receipt
           )
           SELECT "Покупець",
                  "Покупок",
                  "Різних ігор",
                  "Витрачено ₴",
                  "Середній чек ₴",
                  "Макс чек ₴",
                  "Вік",
                  "Остання покупка"
           FROM BuyerMetrics
           WHERE rnk = 1
           ORDER BY "Покупець", customer_id
           """;
    }

    /// <summary>Виконує статистику й повертає таблицю результатів.</summary>
    public static async Task<DataTable> RunAsync(
        StatisticDef definition,
        DateTime? dateFrom,
        DateTime? to,
        TopBuyerCriterion topBuyerCriterion = TopBuyerCriterion.PurchaseCount)
    {
        string sql = definition.UsesTopCriteria
            ? BuildTopBuyersSql(topBuyerCriterion)
            : definition.Sql;

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(sql, conn);

        if (definition.UsesPeriod)
        {
            cmd.Parameters.Add(new NpgsqlParameter("date_from", NpgsqlDbType.Date)
            {
                Value = dateFrom.HasValue ? (object)dateFrom.Value : DBNull.Value
            });
            cmd.Parameters.Add(new NpgsqlParameter("date_to", NpgsqlDbType.Date)
            {
                Value = to.HasValue ? (object)to.Value : DBNull.Value
            });
        }

        await using var reader = await cmd.ExecuteReaderAsync();

        var table = new DataTable();
        table.Load(reader);
        return table;
    }
}