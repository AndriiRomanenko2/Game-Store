using GameStore.Scripts.Models;
using Npgsql;
using NpgsqlTypes;

namespace GameStore.Scripts.Data;

/// <summary>
/// Перетворює значення фільтра на умову WHERE з параметрами.
/// Значення користувача передаються лише параметрами, а фрагменти SQL беруться з FilterField.Sql.
/// </summary>
public static class FilterSql
{
    /// <summary>
    /// Повертає умови для WHERE (без слова WHERE; порожній рядок, якщо фільтр порожній)
    /// і додає потрібні параметри до команди.
    /// Між полями діє «І», усередині списку вибору - «АБО».
    /// </summary>
    public static string BuildWhere(IReadOnlyList<FilterField> fields, FilterState state, NpgsqlCommand cmd)
    {
        var conditions = new List<string>();
        int n = 0;

        foreach (FilterField field in fields)
        {
            FilterValue v = state.Get(field.Key);
            if (v.IsEmpty) continue;

            if (field.Kind == FilterKind.Choice)
            {
                if (v.Selected.Count > 0)
                {
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Array | NpgsqlDbType.Integer,
                                            v.Selected.ToArray(), field.Sql));
                }
            }
            else if (field.Kind == FilterKind.TextChoice)
            {
                if (v.SelectedText.Count > 0)
                {
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Array | NpgsqlDbType.Text,
                                            v.SelectedText.ToArray(), field.Sql));
                }
            }
            else if (field.Kind == FilterKind.NumberRange)
            {
                if (v.NumMin.HasValue)
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Numeric, v.NumMin.Value, field.Sql + " >= {p}"));
                if (v.NumMax.HasValue)
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Numeric, v.NumMax.Value, field.Sql + " <= {p}"));
            }
            else // DateRange
            {
                if (v.DateMin.HasValue)
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Date, v.DateMin.Value, field.Sql + " >= {p}"));
                if (v.DateMax.HasValue)
                    conditions.Add(AddParam(cmd, ref n, NpgsqlDbType.Date, v.DateMax.Value, field.Sql + " <= {p}"));
            }
        }

        return string.Join(" AND ", conditions);
    }

    /// <summary>Екранує службові символи LIKE (\ % _), щоб вони шукалися як звичайний текст.</summary>
    public static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>Додає параметр до команди і підставляє його ім'я замість {p} у шаблоні умови.</summary>
    private static string AddParam(NpgsqlCommand cmd, ref int n, NpgsqlDbType type, object value, string template)
    {
        string name = "f" + n++;
        cmd.Parameters.Add(new NpgsqlParameter(name, type) { Value = value });
        return template.Replace("{p}", "@" + name);
    }
}
