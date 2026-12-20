using System.Globalization;

namespace GameStore.Scripts.Models;

/// <summary>
/// Окерма сторока для ігор для відображення в списку та панелі деталей.
/// Поля Key* та Genres обчислюються запитом (агрегати), а не зберігаються в таблиці.
/// </summary>
public class GameItem : ListRow
{
    public int GameId { get; set; }

    public override int Id => GameId;

    public override string DisplayName => Title;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? ReleaseDate { get; set; }
    public decimal BasePrice { get; set; }
    public string SystemRequirements { get; set; } = string.Empty;
    public string AgeRating { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public string Publisher { get; set; } = string.Empty;
    public string Developer { get; set; } = string.Empty;
    public string[] Genres { get; set; } = Array.Empty<string>();

    public int KeysAvailable { get; set; }
    public int KeysSold { get; set; }
    public int KeysBlocked { get; set; }

    // Тексти для інтерфейсу
    public string PriceText => BasePrice.ToString("F2", CultureInfo.InvariantCulture) + " ₴";

    public string ReleaseDateText =>
        ReleaseDate.HasValue
            ? ReleaseDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
            : "—";

    public string StatusText => IsActive ? "Активна" : "Неактивна";

    public string StockText => "Ключів: " + KeysAvailable;

    public string SubtitleText
    {
        get
        {
            string genres = Genres.Length > 0 ? string.Join(", ", Genres) : "без жанру";
            string text = $"{Developer} · {genres} · {AgeRating}";
            return IsActive ? text : text + " · неактивна";
        }
    }
}
