using System.Globalization;
using System.Text;
using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using Npgsql;

namespace GameStore.Scripts.Sections;

public class TableSection : ListSection
{
    private readonly TableSpec _spec;

    public TableSection(TableSpec spec)
    {
        _spec = spec;
    }

    private string IdExpr => "t." + _spec.PkColumn;

    public override string Name => _spec.Name;
    public override string Caption => _spec.Caption;
    public override string SearchHint => _spec.SearchHint;

    public override string RowTemplate => "GenericRowTemplate";
    public override string DetailsTemplate => "GenericDetailsTemplate";

    public override IReadOnlyList<SortField> SortFields => _spec.SortFields;
    public override IReadOnlyList<FilterField> FilterFields => _spec.FilterFields;
    public override Func<FormData, string?>? CustomValidator => _spec.CustomValidator;

    // Завантаження
    /// <summary>
    /// Універсальне завантаження даних для будь якох секціі та формування списку елементів для подальшого відображення
    /// </summary>
    public override async Task<List<ListRow>> LoadAsync(SortOption sort, FilterState filter)
    {
        await using var conn = Db.CreateConnection(); //create connectin
        await conn.OpenAsync(); //connect to... connection

        //await using closes connection automatically incase of a problem
        await using var cmd = new NpgsqlCommand { Connection = conn }; //create empty command

        //check what is selected as a filter and adds "where" to it. ("WHERE game is in genre...")
        string where = FilterSql.BuildWhere(FilterFields, filter, cmd); 

        //universal SELECT command builder. It glues seperate pieces in one command without knowing which section this is
        var sql = new StringBuilder();
        sql.Append("SELECT ").Append(IdExpr).Append(" AS row_id, ")
           .Append(_spec.TitleSql).Append(" AS row_title, ")
           .Append(_spec.SubtitleSql).Append(" AS row_subtitle, ")
           .Append(_spec.ExtraSql).Append(" AS row_extra, ")
           .Append(_spec.Extra2Sql).Append(" AS row_extra2, ")
           .Append(_spec.LockedSql).Append(" AS row_locked");

        for (int i = 0; i < _spec.Details.Count; i++)
        {
            sql.Append(", ").Append(_spec.Details[i].Sql).Append(" AS detail_").Append(i);
            sql.Append(", ").Append(_spec.Details[i].WarningSql ?? "FALSE").Append(" AS warn_").Append(i);
        }

        sql.Append(' ').Append(_spec.From);
        if (where.Length > 0) sql.Append(" WHERE ").Append(where);
        sql.Append(" ORDER BY ").Append(sort.ToOrderBy()).Append(", ").Append(IdExpr).Append(';'); //apply sort
        cmd.CommandText = sql.ToString();

        var rows = new List<ListRow>();
        
        //read the result
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var details = new List<DetailItem>();
            bool hasRowWarning = false;
            int detailIdx = 6;

            for (int i = 0; i < _spec.Details.Count; i++) //for each row
            {
                string val = ReadText(reader, detailIdx, "—");
                bool isWarn = reader.GetBoolean(detailIdx + 1);
                if (isWarn) hasRowWarning = true;

                //create description pairs for details panel like (mark, value): "(Game, Protal 2)", "(Platfrom, Steam)"
                details.Add(new DetailItem(_spec.Details[i].Label, val, isWarn));
                detailIdx += 2;
            }

            //create the row object for each item and fill it with the data gotten from db
            rows.Add(new GenericRow(
                reader.GetInt32(0),
                ReadText(reader, 1, string.Empty),
                ReadText(reader, 2, string.Empty),
                ReadText(reader, 3, string.Empty),
                ReadText(reader, 4, string.Empty),
                reader.GetBoolean(5),
                details,
                hasRowWarning
                ));
        }

        return rows; //return the list of the filled rows, now LoadRowsAsync() can physically can show the rows in UI
    }

    private static string ReadText(NpgsqlDataReader reader, int index, string fallback)
    {
        if (reader.IsDBNull(index)) return fallback;
        return Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture) ?? fallback;
    }

    // Пошук

    public override async Task<HashSet<int>> SearchIdsAsync(string text)
    {
        var ids = new HashSet<int>();
        if (_spec.SearchExprs.Count == 0) return ids;

        //make search condition for each field that can be used for search
        string condition = string.Join(" OR ", _spec.SearchExprs.Select(e => e + " ILIKE @pattern"));
        //make search request that meets the condition
        string sql = "SELECT " + IdExpr + " " + _spec.From + " WHERE " + condition + ";";

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        //insert user input instead of @pattern
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("pattern", "%" + FilterSql.EscapeLike(text) + "%");

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetInt32(0));
        }

        return ids;
    }

    // Міні списки пов'язаних записів

    public override async Task EnsureRelatedLoadedAsync(ListRow row)
    {
        if (row is not GenericRow g || _spec.RelatedLists.Count == 0) return;
        if (g.RelatedLists.Count > 0) return;

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        foreach (RelatedListSpec spec in _spec.RelatedLists)
        {
            await using var cmd = new NpgsqlCommand(spec.Sql, conn);
            cmd.Parameters.AddWithValue("row_id", g.Id);

            var items = new List<RelatedItem>();
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    items.Add(new RelatedItem
                    {
                        Id = reader.GetInt32(0),
                        Title = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        Subtitle = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        TargetSection = spec.TargetSection,
                    });
                }
            }

            g.RelatedLists.Add(new RelatedListVm(spec.Label, items));
        }
    }

    // Додавання, редагування, видалення

    public override bool CanEdit => _spec.CanEdit;
    public override string NewTitle => _spec.NewTitle;
    public override string EntityLabel => _spec.EntityLabel;
    public override string EditTitle => _spec.EditTitle;
    public override IReadOnlyList<FormField> FormFields => _spec.FormFields;

    public override FormData NewForm() => _spec.Defaults?.Invoke() ?? new FormData();

    public override string? EditBlockedReason(ListRow row) =>
        row is GenericRow { IsLocked: true } ? _spec.LockedMessage : null;

    public override Task<FormData> LoadFormAsync(int id) =>
        TableCrud.LoadAsync(_spec.Table, _spec.PkColumn, FormFields, id);

    public override async Task<int> InsertAsync(FormData data)
    {
        // check customer rules
        string? error = _spec.CustomValidator?.Invoke(data);
        if (error != null) throw new InvalidOperationException(error);

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        return await TableCrud.InsertAsync(conn, null, _spec.Table, _spec.PkColumn, FormFields, data);
    }

    public override async Task UpdateAsync(int id, FormData data)
    {
        // check customer rules
        string? error = _spec.CustomValidator?.Invoke(data);
        if (error != null) throw new InvalidOperationException(error);

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();
        await TableCrud.UpdateAsync(conn, null, _spec.Table, _spec.PkColumn, FormFields, id, data);
    }

    public override Task DeleteAsync(int id) =>
        TableCrud.DeleteAsync(_spec.Table, _spec.PkColumn, id);
}