using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>
/// Розділ «Продажі». Лише перегляд: нові продажі оформлюються кнопкою «Оформити продаж»
/// (разом з оплатою), тому прямого додавання тут немає.
/// </summary>
public static class SalesSection
{
    // Обчислювані поля: сума до сплати після знижки та прибуток з ключа
    private const string Final = "(t.sale_price * (1 - t.discount_percent / 100))";
    private const string Profit = "(" + Final + " - k.purchase_price)";

    public static TableSection Create() => new(new TableSpec
    {
        Name = "Продажі",
        Caption = "Історія продажів",
        SearchHint = "Пошук за покупцем, грою, ключем або номером транзакції…",
        CanEdit = false,

        Table = "Sales",
        PkColumn = "sale_id",
        From = @"FROM Sales t
                 JOIN Customers cu ON cu.customer_id = t.customer_id
                 JOIN Activation_Keys k ON k.key_id = t.key_id
                 JOIN Games gm ON gm.game_id = k.game_id
                 JOIN Platforms pl ON pl.platform_id = k.platform_id",

        TitleSql = "gm.title",
        SubtitleSql = "cu.nickname || ' · ' || " + SqlFormat.DateTimeText("t.sale_date"),
        ExtraSql = SqlFormat.MoneyText(Final),
        Extra2Sql = "'знижка ' || round(t.discount_percent)::int || '%'",

        Details = new[]
        {
            new DetailSpec("Гра", "gm.title"),
            new DetailSpec("Платформа", "pl.name"),
            new DetailSpec("Ключ", "k.key_code"),
            new DetailSpec("Покупець", "cu.nickname"),
            new DetailSpec("Дата й час продажу", SqlFormat.DateTimeText("t.sale_date")),
            new DetailSpec("Ціна без знижки", SqlFormat.MoneyText("t.sale_price")),
            new DetailSpec("Знижка", "round(t.discount_percent)::int || '%'"),
            new DetailSpec("Сума до сплати", SqlFormat.MoneyText(Final)),
            new DetailSpec("Прибуток з ключа", SqlFormat.MoneyText(Profit)),
            new DetailSpec("Спосіб оплати", "t.payment_method"),
            new DetailSpec("Номер транзакції", SqlFormat.TextOrDash("t.transaction_number"))
        },

        SearchExprs = new[] { "cu.nickname", "gm.title", "k.key_code", "t.transaction_number" },

        SortFields = new[]
        {
            new SortField("Дата", "t.sale_date", SortKind.Date),
            new SortField("Знижка", "t.discount_percent", SortKind.Number),
            new SortField("Сума", Final, SortKind.Number)
        },

        FilterFields = new[]
        {
            new FilterField("date", "Дата продажу", FilterKind.DateRange, "t.sale_date::date"),
            new FilterField("method", "Спосіб оплати", FilterKind.TextChoice,
                "t.payment_method = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT payment_method FROM Sales ORDER BY payment_method")),
            new FilterField("sum", "Сума, ₴", FilterKind.NumberRange, Final)
        }
    });
}
