using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

public static class DictionarySections
{
    // Видавці

    public static TableSection Publishers() => new(new TableSpec
    {
        Name = "Видавці",
        Caption = "Довідник видавців",
        SearchHint = "Пошук за назвою, країною або e-mail…",
        NewTitle = "Новий видавець",
        EditTitle = "Редагування видавця",
        EntityLabel = "видавець",

        Table = "Publishers",
        PkColumn = "publisher_id",
        From = "FROM Publishers t",

        TitleSql = "t.name",
        SubtitleSql = SqlFormat.TextOrDash("t.country"),
        ExtraSql = "'Ігор: ' || (SELECT COUNT(*) FROM Games g WHERE g.publisher_id = t.publisher_id)",
        Extra2Sql = "COALESCE(to_char(t.founded_date, 'YYYY'), '')",

        Details = new[]
        {
            new DetailSpec("Країна", SqlFormat.TextOrDash("t.country")),
            new DetailSpec("Контактна пошта", SqlFormat.TextOrDash("t.contact_email")),
            new DetailSpec("Вебсайт", SqlFormat.TextOrDash("t.website")),
            new DetailSpec("Дата заснування", SqlFormat.DateText("t.founded_date"))
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри у каталозі", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       COALESCE(to_char(g.release_date, 'YYYY'), '') || ' · ' || g.age_rating AS item_subtitle
                FROM Games g
                WHERE g.publisher_id = @row_id
                ORDER BY g.title")
        },

        SearchExprs = new[] { "t.name", "t.country", "t.contact_email" },

        SortFields = new[]
        {
            new SortField("Назва", "t.name", SortKind.Text),
            new SortField("Країна", "t.country", SortKind.Text),
            new SortField("Дата заснування", "t.founded_date", SortKind.Date)
        },

        FilterFields = new[]
        {
            new FilterField("country", "Країна", FilterKind.TextChoice, "t.country = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT country FROM Publishers WHERE country IS NOT NULL ORDER BY country")),
            new FilterField("founded", "Дата заснування", FilterKind.DateRange, "t.founded_date")
        },

        FormFields = new[]
        {
            new FormField("name", "Назва", FormKind.Text, Required: true),
            new FormField("country", "Країна", FormKind.Text),
            new FormField("contact_email", "Контактна пошта", FormKind.Text),
            new FormField("website", "Вебсайт", FormKind.Text),
            new FormField("founded_date", "Дата заснування", FormKind.Date)
        }
    });

    // Розробники

    public static TableSection Developers() => new(new TableSpec
    {
        Name = "Розробники",
        Caption = "Довідник розробників",
        SearchHint = "Пошук за назвою або країною…",
        NewTitle = "Новий розробник",
        EditTitle = "Редагування розробника",
        EntityLabel = "розробник",

        Table = "Developers",
        PkColumn = "developer_id",
        From = "FROM Developers t",

        TitleSql = "t.name",
        SubtitleSql = SqlFormat.TextOrDash("t.country"),
        ExtraSql = "'Ігор: ' || (SELECT COUNT(*) FROM Games g WHERE g.developer_id = t.developer_id)",
        Extra2Sql = "COALESCE(to_char(t.founded_date, 'YYYY'), '')",

        Details = new[]
        {
            new DetailSpec("Країна", SqlFormat.TextOrDash("t.country")),
            new DetailSpec("Дата заснування", SqlFormat.DateText("t.founded_date"))
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри у каталозі", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       COALESCE(to_char(g.release_date, 'YYYY'), '') || ' · ' || g.age_rating AS item_subtitle
                FROM Games g
                WHERE g.developer_id = @row_id
                ORDER BY g.title")
        },

        SearchExprs = new[] { "t.name", "t.country" },

        SortFields = new[]
        {
            new SortField("Назва", "t.name", SortKind.Text),
            new SortField("Країна", "t.country", SortKind.Text),
            new SortField("Дата заснування", "t.founded_date", SortKind.Date)
        },

        FilterFields = new[]
        {
            new FilterField("country", "Країна", FilterKind.TextChoice, "t.country = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT country FROM Developers WHERE country IS NOT NULL ORDER BY country"))
        },

        FormFields = new[]
        {
            new FormField("name", "Назва", FormKind.Text, Required: true),
            new FormField("country", "Країна", FormKind.Text),
            new FormField("founded_date", "Дата заснування", FormKind.Date)
        }
    });

    // Жанри

    public static TableSection Genres() => new(new TableSpec
    {
        Name = "Жанри",
        Caption = "Довідник жанрів",
        SearchHint = "Пошук за назвою або описом…",
        NewTitle = "Новий жанр",
        EditTitle = "Редагування жанру",
        EntityLabel = "жанр",

        Table = "Genres",
        PkColumn = "genre_id",
        From = "FROM Genres t",

        TitleSql = "t.name",
        SubtitleSql = SqlFormat.TextOrDash("t.description"),
        ExtraSql = "'Ігор: ' || (SELECT COUNT(*) FROM Game_Genres gg WHERE gg.genre_id = t.genre_id)",

        Details = new[]
        {
            new DetailSpec("Опис", SqlFormat.TextOrDash("t.description"))
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри у цьому жанрі", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       COALESCE(to_char(g.release_date, 'YYYY'), '') || ' · ' || g.age_rating AS item_subtitle
                FROM Game_Genres gg
                JOIN Games g ON g.game_id = gg.game_id
                WHERE gg.genre_id = @row_id
                ORDER BY g.title")
        },

        SearchExprs = new[] { "t.name", "t.description" },

        SortFields = new[]
        {
            new SortField("Назва", "t.name", SortKind.Text)
        },

        FormFields = new[]
        {
            new FormField("name", "Назва", FormKind.Text, Required: true),
            new FormField("description", "Опис", FormKind.LongText)
        }
    });

    // Платформи

    public static TableSection Platforms() => new(new TableSpec
    {
        Name = "Платформи",
        Caption = "Платформи, для яких продаються ключі",
        SearchHint = "Пошук за назвою або типом…",
        NewTitle = "Нова платформа",
        EditTitle = "Редагування платформи",
        EntityLabel = "платформа",

        Table = "Platforms",
        PkColumn = "platform_id",
        From = "FROM Platforms t",

        TitleSql = "t.name",
        SubtitleSql = "t.platform_type",
        ExtraSql = "'Ключів: ' || (SELECT COUNT(*) FROM Activation_Keys k WHERE k.platform_id = t.platform_id)",

        Details = new[]
        {
            new DetailSpec("Тип платформи", "t.platform_type"),
            new DetailSpec("Доступних ключів",
                "(SELECT COUNT(*) FROM Activation_Keys k WHERE k.platform_id = t.platform_id AND k.status = 'Доступний')::text")
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри на платформі", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       'Ключів: ' || COUNT(*) AS item_subtitle
                FROM Activation_Keys k
                JOIN Games g ON g.game_id = k.game_id
                WHERE k.platform_id = @row_id
                GROUP BY g.game_id, g.title
                ORDER BY g.title")
        },

        SearchExprs = new[] { "t.name", "t.platform_type" },

        SortFields = new[]
        {
            new SortField("Назва", "t.name", SortKind.Text),
            new SortField("Тип", "t.platform_type", SortKind.Text)
        },

        FilterFields = new[]
        {
            new FilterField("type", "Тип платформи", FilterKind.TextChoice, "t.platform_type = ANY({p})",
                Lookups.Fixed("ПК", "Консоль"))
        },

        FormFields = new[]
        {
            new FormField("name", "Назва", FormKind.Text, Required: true),
            new FormField("platform_type", "Тип платформи", FormKind.Option, Required: true,
                          Options: new[] { "ПК", "Консоль" })
        }
    });

    // Постачальники

    public static TableSection Suppliers() => new(new TableSpec
    {
        Name = "Постачальники",
        Caption = "Постачальники ключів",
        SearchHint = "Пошук за назвою, контактною особою, e-mail або телефоном…",
        NewTitle = "Новий постачальник",
        EditTitle = "Редагування постачальника",
        EntityLabel = "постачальник",

        Table = "Suppliers",
        PkColumn = "supplier_id",
        From = "FROM Suppliers t",

        TitleSql = "t.company_name",
        SubtitleSql = SqlFormat.TextOrDash("t.contact_person") + " || ' · ' || " + SqlFormat.TextOrDash("t.country"),
        ExtraSql = "'Поставок: ' || (SELECT COUNT(*) FROM Supplies s WHERE s.supplier_id = t.supplier_id)",

        Details = new[]
        {
            new DetailSpec("Контактна особа", SqlFormat.TextOrDash("t.contact_person")),
            new DetailSpec("Телефон", SqlFormat.TextOrDash("t.phone")),
            new DetailSpec("Електронна пошта", SqlFormat.TextOrDash("t.email")),
            new DetailSpec("Країна", SqlFormat.TextOrDash("t.country")),
            new DetailSpec("Код ЄДРПОУ", SqlFormat.TextOrDash("t.edrpou")),
            new DetailSpec("Адреса", SqlFormat.TextOrDash("t.address"))
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Ігри від постачальника", @"
                SELECT g.game_id AS item_id,
                       g.title   AS item_title,
                       'Ключів: ' || COUNT(*) AS item_subtitle
                FROM Supplies s
                JOIN Activation_Keys k ON k.supply_id = s.supply_id
                JOIN Games g           ON g.game_id   = k.game_id
                WHERE s.supplier_id = @row_id
                GROUP BY g.game_id, g.title
                ORDER BY g.title"),

            new RelatedListSpec("Поставки", @"
                SELECT s.supply_id                              AS item_id,
                       s.invoice_number                         AS item_title,
                       to_char(s.supply_date, 'DD.MM.YYYY') || ' · ' || s.payment_status AS item_subtitle
                FROM Supplies s
                WHERE s.supplier_id = @row_id
                ORDER BY s.supply_date DESC",
                TargetSection: "Поставки")
        },

        SearchExprs = new[] { "t.company_name", "t.contact_person", "t.email", "t.phone" },

        SortFields = new[]
        {
            new SortField("Назва", "t.company_name", SortKind.Text),
            new SortField("Країна", "t.country", SortKind.Text)
        },

        FilterFields = new[]
        {
            new FilterField("country", "Країна", FilterKind.TextChoice, "t.country = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT country FROM Suppliers WHERE country IS NOT NULL ORDER BY country"))
        },

        FormFields = new[]
        {
            new FormField("company_name", "Назва компанії", FormKind.Text, Required: true),
            new FormField("contact_person", "Контактна особа", FormKind.Text),
            new FormField("phone", "Телефон", FormKind.Text),
            new FormField("email", "Електронна пошта", FormKind.Text),
            new FormField("country", "Країна", FormKind.Text),
            new FormField("edrpou", "Код ЄДРПОУ", FormKind.Text, Hint: "до 10 цифр"),
            new FormField("address", "Адреса", FormKind.Text)
        }
    });
}