using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>Розділ «Поставки».</summary>
public static class SuppliesSection
{
    private const string KeysCount =
        "(SELECT COUNT(*) FROM Activation_Keys k WHERE k.supply_id = t.supply_id)";

    private const string KeysSold =
        "(SELECT COUNT(*) FROM Activation_Keys k WHERE k.supply_id = t.supply_id AND k.status = 'Проданий')";

    private const string TotalCost =
        "COALESCE((SELECT SUM(k.purchase_price) FROM Activation_Keys k WHERE k.supply_id = t.supply_id), 0)";

    private static Task<List<FilterOption>> SupplierOptions() =>
        Lookups.GetOptionsAsync("SELECT supplier_id, company_name FROM Suppliers ORDER BY company_name");

    private static readonly string[] PaymentStatuses = { "Не оплачено", "Частково", "Оплачено" };

    public static TableSection Create() => new(new TableSpec
    {
        Name = "Поставки",
        Caption = "Поставки ключів від постачальників",
        SearchHint = "Пошук за номером накладної або постачальником…",
        NewTitle = "Нова поставка",
        EditTitle = "Редагування поставки",
        EntityLabel = "поставка",

        Table = "Supplies",
        PkColumn = "supply_id",
        From = "FROM Supplies t JOIN Suppliers su ON su.supplier_id = t.supplier_id",

        TitleSql = "t.invoice_number",
        SubtitleSql = "su.company_name || ' · ' || " + SqlFormat.DateText("t.supply_date"),
        ExtraSql = SqlFormat.MoneyText(TotalCost),
        Extra2Sql = "t.payment_status",

        Details = new[]
        {
            new DetailSpec("Номер накладної", "t.invoice_number"),
            new DetailSpec("Постачальник", "su.company_name"),
            new DetailSpec("Дата поставки", SqlFormat.DateTimeText("t.supply_date")),
            new DetailSpec("Статус оплати", "t.payment_status"),
            new DetailSpec("Ключів у поставці", KeysCount + "::text"),
            new DetailSpec("З них продано", KeysSold + "::text"),
            new DetailSpec("Загальна вартість", SqlFormat.MoneyText(TotalCost)),
            new DetailSpec("Коментар", SqlFormat.TextOrDash("t.comment"))
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри у поставці", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       'Ключів: ' || COUNT(*) AS item_subtitle
                FROM Activation_Keys k
                JOIN Games g ON g.game_id = k.game_id
                WHERE k.supply_id = @row_id
                GROUP BY g.game_id, g.title
                ORDER BY g.title"),

            new RelatedListSpec("Ключі у поставці", @"
                SELECT k.key_id   AS item_id,
                       k.key_code AS item_title,
                       k.status   AS item_subtitle
                FROM Activation_Keys k
                WHERE k.supply_id = @row_id
                ORDER BY k.key_code",
                TargetSection: "Ключі активації")
        },

        SearchExprs = new[] { "t.invoice_number", "su.company_name" },

        SortFields = new[]
        {
            new SortField("Дата", "t.supply_date", SortKind.Date),
            new SortField("Номер накладної", "t.invoice_number", SortKind.Text),
            new SortField("Вартість", TotalCost, SortKind.Number)
        },

        FilterFields = new[]
        {
            new FilterField("supplier", "Постачальник", FilterKind.Choice,
                "t.supplier_id = ANY({p})", SupplierOptions),
            new FilterField("payment", "Статус оплати", FilterKind.TextChoice,
                "t.payment_status = ANY({p})", Lookups.Fixed(PaymentStatuses)),
            new FilterField("date", "Дата поставки", FilterKind.DateRange, "t.supply_date::date"),
            new FilterField("cost", "Вартість, ₴", FilterKind.NumberRange, TotalCost)
        },

        FormFields = new[]
        {
            new FormField("supplier_id", "Постачальник", FormKind.Lookup, Required: true, LoadOptions: SupplierOptions),
            new FormField("invoice_number", "Номер накладної", FormKind.Text, Required: true),
            new FormField("supply_date", "Дата поставки", FormKind.Date, Required: true),
            new FormField("payment_status", "Статус оплати", FormKind.Option, Required: true,
                          Options: new[] { "Не оплачено", "Частково", "Оплачено" }),
            new FormField("comment", "Коментар", FormKind.LongText)
        },

        Defaults = () => new FormData
        {
            ["payment_status"] = "Не оплачено",
            ["supply_date"] = DateTime.Today
        }
    });
}