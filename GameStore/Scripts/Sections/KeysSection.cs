using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>Розділ «Ключі активації».</summary>
public static class KeysSection
{
    private static readonly string[] Statuses = { "Доступний", "Проданий", "Блокований" };

    private static Task<List<FilterOption>> GameOptions() =>
        Lookups.GetOptionsAsync("SELECT game_id, title FROM Games ORDER BY title");

    private static Task<List<FilterOption>> PlatformOptions() =>
        Lookups.GetOptionsAsync("SELECT platform_id, name FROM Platforms ORDER BY name");

    private static Task<List<FilterOption>> SupplierOptions() =>
        Lookups.GetOptionsAsync("SELECT supplier_id, company_name FROM Suppliers ORDER BY company_name");

    private static Task<List<FilterOption>> SupplyOptions() =>
        Lookups.GetOptionsAsync(
            "SELECT s.supply_id, s.invoice_number || ' · ' || to_char(s.supply_date, 'DD.MM.YYYY') " +
            "|| ' · ' || p.company_name " +
            "FROM Supplies s JOIN Suppliers p ON p.supplier_id = s.supplier_id " +
            "ORDER BY s.supply_date DESC");

    public static TableSection Create() => new(new TableSpec
    {
        Name = "Ключі активації",
        Caption = "Ключі активації на складі",
        SearchHint = "Пошук за кодом ключа або назвою гри…",
        NewTitle = "Новий ключ",
        EditTitle = "Редагування ключа",
        EntityLabel = "ключ",

        Table = "Activation_Keys",
        PkColumn = "key_id",
        From = @"FROM Activation_Keys t
                 JOIN Games gm ON gm.game_id = t.game_id
                 JOIN Platforms pl ON pl.platform_id = t.platform_id
                 JOIN Supplies sp ON sp.supply_id = t.supply_id
                 JOIN Suppliers su ON su.supplier_id = sp.supplier_id
                 LEFT JOIN Sales sl ON sl.key_id = t.key_id
                 LEFT JOIN Customers cu ON cu.customer_id = sl.customer_id",

        TitleSql = "gm.title",
        SubtitleSql = "pl.name || ' · ' || t.key_code",
        ExtraSql = "t.status",
        Extra2Sql = "'закупівля ' || " + SqlFormat.MoneyText("t.purchase_price"),

        // Проданий ключ редагувати не можна; видалити його заборонить БД (RESTRICT з таблиці продажів)
        LockedSql = "(t.status = 'Проданий')",
        LockedMessage = "Проданий ключ редагувати не можна: він уже закріплений за продажем.",

        Details = new[]
        {
            new DetailSpec("Гра", "gm.title"),
            new DetailSpec("Платформа", "pl.name"),
            new DetailSpec("Код ключа", "t.key_code"),
            new DetailSpec("Статус", "t.status"),
            new DetailSpec("Регіон", "t.region"),
            new DetailSpec("Термін дії", SqlFormat.DateText("t.expiry_date")),
            new DetailSpec("Ціна закупівлі", SqlFormat.MoneyText("t.purchase_price")),
            new DetailSpec("Ціна продажу", "gm.base_price::text || ' ₴'"),
            new DetailSpec("Очікуваний прибуток", "(gm.base_price - t.purchase_price)::text || ' ₴'"),
            new DetailSpec("Поставка", "sp.invoice_number || ' від ' || " + SqlFormat.DateText("sp.supply_date")),
            new DetailSpec("Постачальник", "su.company_name"),
            new DetailSpec("Покупець", SqlFormat.TextOrDash("cu.nickname")),
            new DetailSpec("Дата продажу", SqlFormat.DateTimeText("sl.sale_date"))
        },

        SearchExprs = new[] { "t.key_code", "gm.title" },

        SortFields = new[]
        {
            new SortField("Гра", "gm.title", SortKind.Text),
            new SortField("Ціна закупівлі", "t.purchase_price", SortKind.Number),
            new SortField("Термін дії", "t.expiry_date", SortKind.Date),
            new SortField("Статус", "t.status", SortKind.Text)
        },

        FilterFields = new[]
        {
            new FilterField("platform", "Платформа", FilterKind.Choice,
                "t.platform_id = ANY({p})", PlatformOptions),
            new FilterField("status", "Статус", FilterKind.TextChoice,
                "t.status = ANY({p})", Lookups.Fixed(Statuses)),
            new FilterField("region", "Регіон", FilterKind.TextChoice,
                "t.region = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT region FROM Activation_Keys ORDER BY region")),
            new FilterField("supplier", "Постачальник", FilterKind.Choice,
                "sp.supplier_id = ANY({p})", SupplierOptions),
            new FilterField("price", "Ціна закупівлі, ₴", FilterKind.NumberRange, "t.purchase_price")
        },

        FormFields = new[]
        {
            new FormField("game_id", "Гра", FormKind.Lookup, Required: true, LoadOptions: GameOptions, LookupSectionName: "Ігри"),
            new FormField("platform_id", "Платформа", FormKind.Lookup, Required: true, LoadOptions: PlatformOptions, LookupSectionName: "Платформи"),
            new FormField("supply_id", "Поставка", FormKind.Lookup, Required: true, LoadOptions: SupplyOptions),
            new FormField("key_code", "Код ключа", FormKind.Text, Required: true),
            new FormField("purchase_price", "Ціна закупівлі, ₴", FormKind.Number, Required: true),
            new FormField("status", "Статус", FormKind.Option, Required: true,
                          Options: new[] { "Доступний", "Блокований" }),
            new FormField("region", "Регіон", FormKind.Text, Required: true),
            new FormField("expiry_date", "Термін дії", FormKind.Date)
        },

        Defaults = () => new FormData
        {
            ["status"] = "Доступний",
            ["region"] = "Global"
        }
    });
}
