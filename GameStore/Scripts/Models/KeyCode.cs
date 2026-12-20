using System.Text.RegularExpressions;

namespace GameStore;

/// <summary>Правила формату коду активації. Використовується у формі ключа та в поставці.</summary>
public static class KeyCode
{
    public const int MinLength = 5;
    public const int MaxLength = 100;

    public const string Rules =
        "дозволені лише латинські літери, цифри та дефіс між групами (наприклад, ABCDE-12345-FGHIJ)";

    private static readonly Regex Pattern =
        new(@"^[A-Za-z0-9]+(-[A-Za-z0-9]+)*\z", RegexOptions.Compiled);

    public static bool IsValid(string code) =>
        code.Length >= MinLength && code.Length <= MaxLength && Pattern.IsMatch(code);

    public static string? Validate(string code)
    {
        if (code.Length < MinLength)
            return $"занадто короткий код (мінімум {MinLength} символів)";

        if (code.Length > MaxLength)
            return $"занадто довгий код (максимум {MaxLength} символів)";

        if (!Pattern.IsMatch(code))
            return "недопустимий формат, " + Rules;

        return null;
    }
}