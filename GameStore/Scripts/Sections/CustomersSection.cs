using GameStore.Scripts.Data;
using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>Розділ «Покупці».</summary>
public static class CustomersSection
{
    // Обчислювані поля: вік за датою народження, кількість і сума покупок
    private const string Age = "date_part('year', age(t.birth_date))::int";

    private const string PurchasesCount =
        "(SELECT COUNT(*) FROM Sales s WHERE s.customer_id = t.customer_id)";

    private const string PurchasesSum =
        "COALESCE((SELECT SUM(s.sale_price * (1 - s.discount_percent / 100)) " +
        "FROM Sales s WHERE s.customer_id = t.customer_id), 0)";

    public static TableSection Create() => new(new TableSpec
    {
        Name = "Покупці",
        Caption = "Зареєстровані покупці",
        SearchHint = "Пошук за нікнеймом, e-mail або телефоном…",
        NewTitle = "Новий покупець",
        EditTitle = "Редагування покупця",
        EntityLabel = "покупець",

        Table = "Customers",
        PkColumn = "customer_id",
        From = "FROM Customers t",

        TitleSql = "t.nickname",
        SubtitleSql = "t.email",
        ExtraSql = Age + "::text || ' р.'",
        Extra2Sql = "COALESCE(t.country, '')",

        Details = new[]
        {
            new DetailSpec("Нікнейм", "t.nickname"),
            new DetailSpec("Електронна пошта", "t.email"),
            new DetailSpec("Телефон", SqlFormat.TextOrDash("t.phone")),
            new DetailSpec("Країна", SqlFormat.TextOrDash("t.country")),
            new DetailSpec("Дата народження", SqlFormat.DateText("t.birth_date"),
                   "date_part('year', age(t.birth_date)) < 12"),
            new DetailSpec("Вік", Age + "::text || ' р.'"),
            new DetailSpec("Зареєстровано", SqlFormat.DateTimeText("t.registered_at")),
            new DetailSpec("Кількість покупок", PurchasesCount + "::text"),
            new DetailSpec("Сума покупок", SqlFormat.MoneyText(PurchasesSum))
        },

        SearchExprs = new[] { "t.nickname", "t.email", "t.phone" },

        SortFields = new[]
        {
            new SortField("Нікнейм", "t.nickname", SortKind.Text),
            new SortField("Дата народження", "t.birth_date", SortKind.Date),
            new SortField("Дата реєстрації", "t.registered_at", SortKind.Date),
            new SortField("Сума покупок", PurchasesSum, SortKind.Number)
        },

        FilterFields = new[]
        {
            new FilterField("country", "Країна", FilterKind.TextChoice,
                "t.country = ANY({p})",
                Lookups.TextOptions("SELECT DISTINCT country FROM Customers WHERE country IS NOT NULL ORDER BY country")),
            new FilterField("birth", "Дата народження", FilterKind.DateRange, "t.birth_date"),
            new FilterField("sum", "Сума покупок, ₴", FilterKind.NumberRange, PurchasesSum)
        },

        FormFields = new[]
        {
            new FormField("nickname", "Нікнейм", FormKind.Text, Required: true),
            new FormField("email", "Електронна пошта", FormKind.Text, Required: true),
            new FormField("birth_date", "Дата народження", FormKind.Date, Required: true),
            new FormField("country", "Країна", FormKind.Text),
            new FormField("phone", "Телефон", FormKind.Text)
        },

        RelatedLists = new[]
        {
            new RelatedListSpec("Куплені ігри", @"
                SELECT s.sale_id AS item_id,
                       g.title   AS item_title,
                       'Чек №' || s.sale_id || ' · ' || " + SqlFormat.MoneyText("s.sale_price * (1 - s.discount_percent / 100)") + @" AS item_subtitle
                FROM Sales s
                JOIN Activation_Keys k ON k.key_id = s.key_id
                JOIN Games g ON g.game_id = k.game_id
                WHERE s.customer_id = @row_id
                ORDER BY s.sale_id DESC",
                TargetSection: "Продажі")
        },

        CustomValidator = data =>
        {
            if (data.TryGetValue("email", out object? emailVal) && emailVal is string emailRaw)
            {
                string email = emailRaw.Trim();
                if (!IsValidEmail(email))
                {
                    return "Некоректний формат пошти. Використовуйте лише латиницю, цифри та стандартні символи (приклад: user@example.com).";
                }
            }

            if (data.TryGetValue("birth_date", out object? val) && val is DateTime birthDate)
            {
                // If the birth date is in the future
                if (birthDate.Date > DateTime.Today)
                {
                    return "Дата народження не може бути в майбутньому.";
                }

                // Get full age
                int age = DateTime.Today.Year - birthDate.Year;
                if (birthDate.Date > DateTime.Today.AddYears(-age)) age--;

                if (age < 12)
                {
                    return $"Покупець не може бути молодшим за 12 років (вік: {age} р.). Перевірте дату народження.";
                }
            }
            return null; // if everything is fine
        }
    });

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.All(c => c >= 33 && c <= 126))
            return false;

        int atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
            return false;

        string local = email[..atIndex];
        string domain = email[(atIndex + 1)..];

        if (local.StartsWith('.') || local.EndsWith('.') || local.Contains(".."))
            return false;

        if (domain.StartsWith('.') || domain.EndsWith('.') || domain.Contains(".."))
            return false;

        int lastDot = domain.LastIndexOf('.');
        if (lastDot <= 0)
            return false;

        string tld = domain[(lastDot + 1)..];
        return tld.Length >= 2 && tld.All(char.IsAsciiLetter);
    }
}
