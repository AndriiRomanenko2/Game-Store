using GameStore.Scripts.Models;

namespace GameStore.Scripts.Sections;

/// <summary>Одне поле панелі деталей: підпис і SQL-вираз значення. Якщо цей SQL-запит повертає true, значить, із полем щось не так</summary>
public record DetailSpec(string Label, string Sql, string? WarningSql = null);

/// <summary>
/// Опис міні-списку пов'язаних записів. Sql має повернути рівно 3 колонки:
/// item_id (int), item_title (text), item_subtitle (text) і використати параметр @row_id.
/// TargetSection — куди переходити при подвійному кліку («Ігри», «Ключі активації» тощо).
/// </summary>
public record RelatedListSpec(string Label, string Sql, string TargetSection = "Ігри");

/// <summary>
/// Опис розділу, що будується універсальним TableSection. Весь SQL тут береться лише з коду
/// (білий список); значення користувача передаються параметрами.
/// У виразах головна таблиця завжди має псевдонім t.
/// </summary>
public class TableSpec
{
    // Заголовки
    public string Name { get; init; } = string.Empty;
    public string Caption { get; init; } = string.Empty;
    public string SearchHint { get; init; } = "Пошук…";
    public string NewTitle { get; init; } = "Новий запис";
    public string EditTitle { get; init; } = "Редагування запису";

    /// <summary>Назва одного запису в однині («жанр», «розробник») — для повідомлень.</summary>
    public string EntityLabel { get; init; } = "запис";

    // Таблиця
    public string Table { get; init; } = string.Empty;
    public string PkColumn { get; init; } = string.Empty;
    public string From { get; init; } = string.Empty;

    // Рядок списку (SQL-вирази)
    public string TitleSql { get; init; } = "''";
    public string SubtitleSql { get; init; } = "''";
    public string ExtraSql { get; init; } = "''";
    public string Extra2Sql { get; init; } = "''";
    public IReadOnlyList<DetailSpec> Details { get; init; } = Array.Empty<DetailSpec>();

    /// <summary>Міні-списки пов'язаних записів, що показуються під деталями.</summary>
    public IReadOnlyList<RelatedListSpec> RelatedLists { get; init; } = Array.Empty<RelatedListSpec>();

    // Заборона редагування для окремих записів
    public string LockedSql { get; init; } = "false";
    public string LockedMessage { get; init; } = "Цей запис редагувати не можна.";

    // Пошук, сортування, фільтр
    public IReadOnlyList<string> SearchExprs { get; init; } = Array.Empty<string>();
    public IReadOnlyList<SortField> SortFields { get; init; } = Array.Empty<SortField>();
    public IReadOnlyList<FilterField> FilterFields { get; init; } = Array.Empty<FilterField>();

    // Форма
    public bool CanEdit { get; init; } = true;
    public IReadOnlyList<FormField> FormFields { get; init; } = Array.Empty<FormField>();
    public Func<FormData>? Defaults { get; init; }
    public Func<FormData, string?>? CustomValidator { get; init; }
}