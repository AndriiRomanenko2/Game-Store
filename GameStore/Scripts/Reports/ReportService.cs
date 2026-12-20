using System.Diagnostics;
using System.Globalization;
using System.IO;
using Npgsql;
using NpgsqlTypes;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using GameStore.Scripts.Data;

namespace GameStore;

/// <summary>
/// Формування звітів у форматі PDF (бібліотека QuestPDF, ліцензія Community):
///   1) чек про продаж ключа активації;
///   2) звіт про продажі за період;
///   3) приймальна накладна поставки.
/// Файли зберігаються в «Документи\GameStore\Reports».
/// </summary>
public static class ReportService
{
    private const string FontName = "Lato";

    static ReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    // Файли

    private static string NewPath(string prefix)
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GameStore", "Reports");
        Directory.CreateDirectory(folder);

        return Path.Combine(folder, prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pdf");
    }

    /// <summary>Відкриває PDF у програмі перегляду за замовчуванням.</summary>
    public static void Open(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    private static string Money(decimal value) => value.ToString("F2", CultureInfo.InvariantCulture) + " ₴";

    // 1. Чек про продаж

    private sealed record ReceiptData(int SaleId, string Transaction, DateTime Date, string Customer,
        string Email, string Game, string Platform, string Region, string Key, decimal Price,
        decimal Discount, decimal Total, string Method);

    private static async Task<ReceiptData> LoadReceiptAsync(int saleId)
    {
        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(@"
            SELECT s.sale_id, COALESCE(s.transaction_number, '—'), s.sale_date, c.nickname, c.email,
                   g.title, p.name, k.region, k.key_code, s.sale_price, s.discount_percent,
                   ROUND(s.sale_price * (1 - s.discount_percent / 100), 2), s.payment_method
            FROM Sales s
            JOIN Customers c ON c.customer_id = s.customer_id
            JOIN Activation_Keys k ON k.key_id = s.key_id
            JOIN Games g ON g.game_id = k.game_id
            JOIN Platforms p ON p.platform_id = k.platform_id
            WHERE s.sale_id = @id;", conn);
        cmd.Parameters.AddWithValue("id", saleId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            throw new InvalidOperationException("Продаж не знайдено.");
        }

        return new ReceiptData(
            reader.GetInt32(0), reader.GetString(1), reader.GetDateTime(2), reader.GetString(3),
            reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
            reader.GetString(8), reader.GetDecimal(9), reader.GetDecimal(10), reader.GetDecimal(11),
            reader.GetString(12));
    }

    /// <summary>Створює чек і повертає шлях до PDF.</summary>
    public static async Task<string> CreateReceiptAsync(int saleId)
    {
        ReceiptData d = await LoadReceiptAsync(saleId);
        string path = NewPath("Receipt_" + saleId);

        await Task.Run(() =>
            Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A5);
                    page.Margin(32);
                    page.DefaultTextStyle(x => x.FontFamily(FontName).FontSize(11));

                    page.Header().Column(column =>
                    {
                        column.Item().Text("GAME STORE").FontSize(22).Bold();
                        column.Item().Text("Чек про продаж ключа активації")
                              .FontSize(12).FontColor(Colors.Grey.Darken2);
                        column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                    });

                    page.Content().PaddingVertical(14).Column(column =>
                    {
                        column.Spacing(7);

                        column.Item().Element(c => LabelValue(c, "Чек №", d.SaleId.ToString()));
                        column.Item().Element(c => LabelValue(c, "Номер транзакції", d.Transaction));
                        column.Item().Element(c => LabelValue(c, "Дата та час",
                            d.Date.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)));
                        column.Item().Element(c => LabelValue(c, "Покупець", d.Customer + " (" + d.Email + ")"));

                        column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                        column.Item().Element(c => LabelValue(c, "Гра", d.Game, true));
                        column.Item().Element(c => LabelValue(c, "Платформа / регіон", d.Platform + " / " + d.Region));

                        column.Item().Text("Ключ активації").FontColor(Colors.Grey.Darken2);
                        column.Item().Background(Colors.Grey.Lighten3).Padding(8)
                              .Text(d.Key).FontFamily(FontName).FontSize(15).Bold();

                        column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                        column.Item().Element(c => LabelValue(c, "Ціна без знижки", Money(d.Price)));
                        column.Item().Element(c => LabelValue(c, "Знижка",
                            d.Discount.ToString("0.##", CultureInfo.InvariantCulture) + " %"));
                        column.Item().Element(c => LabelValue(c, "Спосіб оплати", d.Method));

                        column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Black);
                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Text("РАЗОМ ДО СПЛАТИ").FontSize(13).Bold();
                            row.ConstantItem(140).AlignRight().Text(Money(d.Total)).FontSize(15).Bold();
                        });
                    });

                    page.Footer().Column(column =>
                    {
                        column.Item().AlignCenter().Text("Дякуємо за покупку!").FontSize(10).FontColor(Colors.Grey.Darken1);
                        column.Item().AlignCenter().Text("Сформовано: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                              .FontSize(8).FontColor(Colors.Grey.Medium);
                    });
                });
            }).GeneratePdf(path));

        return path;
    }

    private static void LabelValue(IContainer container, string label, string value, bool bold = false)
    {
        container.Row(row =>
        {
            row.RelativeItem(2).Text(label).FontColor(Colors.Grey.Darken2);

            var text = row.RelativeItem(3).AlignRight().Text(value);
            if (bold) text.Bold();
        });
    }

    // 2. Звіт про продажі за період

    private sealed record SaleRow(int Id, DateTime Date, string Game, string Customer,
                                  decimal Discount, decimal Total, decimal Profit);

    private static async Task<List<SaleRow>> LoadSalesAsync(DateTime? dateFrom, DateTime? to)
    {
        var rows = new List<SaleRow>();

        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new NpgsqlCommand(@"
            SELECT s.sale_id, s.sale_date, g.title, c.nickname, s.discount_percent,
                   ROUND(s.sale_price * (1 - s.discount_percent / 100), 2),
                   ROUND(s.sale_price * (1 - s.discount_percent / 100) - k.purchase_price, 2)
            FROM Sales s
            JOIN Customers c ON c.customer_id = s.customer_id
            JOIN Activation_Keys k ON k.key_id = s.key_id
            JOIN Games g ON g.game_id = k.game_id
            WHERE (@date_from IS NULL OR s.sale_date::date >= @date_from)
              AND (@date_to IS NULL OR s.sale_date::date <= @date_to)
            ORDER BY s.sale_date, s.sale_id;", conn);

        cmd.Parameters.Add(new NpgsqlParameter("date_from", NpgsqlDbType.Date)
        {
            Value = dateFrom.HasValue ? (object)dateFrom.Value : DBNull.Value
        });
        cmd.Parameters.Add(new NpgsqlParameter("date_to", NpgsqlDbType.Date)
        {
            Value = to.HasValue ? (object)to.Value : DBNull.Value
        });

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new SaleRow(reader.GetInt32(0), reader.GetDateTime(1), reader.GetString(2),
                reader.GetString(3), reader.GetDecimal(4), reader.GetDecimal(5), reader.GetDecimal(6)));
        }

        return rows;
    }

    /// <summary>Створює звіт про продажі за період (порожні межі - без обмеження) і повертає шлях.</summary>
    public static async Task<string> CreateSalesReportAsync(DateTime? dateFrom, DateTime? to)
    {
        List<SaleRow> rows = await LoadSalesAsync(dateFrom, to);
        string path = NewPath("SalesReport");

        string period = (dateFrom, to) switch
        {
            (null, null) => "за весь час",
            (DateTime f, null) => "з " + f.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            (null, DateTime t) => "до " + t.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
            (DateTime f, DateTime t) => f.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + " — " +
                                        t.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
        };

        decimal revenue = rows.Sum(r => r.Total);
        decimal profit = rows.Sum(r => r.Profit);
        decimal average = rows.Count > 0 ? revenue / rows.Count : 0;

        await Task.Run(() =>
            Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontFamily(FontName).FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item().Text("GAME STORE — Звіт про продажі").FontSize(18).Bold();
                        column.Item().Text("Період: " + period + "   ·   сформовано " +
                            DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture))
                            .FontColor(Colors.Grey.Darken2);
                        column.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                    });

                    page.Content().PaddingVertical(10).Column(column =>
                    {
                        column.Spacing(10);

                        column.Item().Text(
                            "Продажів: " + rows.Count +
                            "   ·   Виручка: " + Money(revenue) +
                            "   ·   Прибуток: " + Money(profit) +
                            "   ·   Середній чек: " + Money(average)).Bold();

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(34);
                                c.ConstantColumn(95);
                                c.RelativeColumn(3);
                                c.RelativeColumn(2);
                                c.ConstantColumn(60);
                                c.ConstantColumn(85);
                                c.ConstantColumn(85);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Element(HeaderCell).Text("№");
                                h.Cell().Element(HeaderCell).Text("Дата");
                                h.Cell().Element(HeaderCell).Text("Гра");
                                h.Cell().Element(HeaderCell).Text("Покупець");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Знижка");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Сума");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Прибуток");
                            });

                            foreach (SaleRow r in rows)
                            {
                                table.Cell().Element(BodyCell).Text(r.Id.ToString());
                                table.Cell().Element(BodyCell).Text(
                                    r.Date.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture));
                                table.Cell().Element(BodyCell).Text(r.Game);
                                table.Cell().Element(BodyCell).Text(r.Customer);
                                table.Cell().Element(BodyCell).AlignRight().Text(
                                    r.Discount.ToString("0.##", CultureInfo.InvariantCulture) + " %");
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Total));
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Profit));
                            }
                        });

                        if (rows.Count == 0)
                        {
                            column.Item().Text("За вказаний період продажів немає.")
                                  .FontColor(Colors.Grey.Darken1);
                        }
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("Сформовано: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                           .FontSize(8).FontColor(Colors.Grey.Medium);

                        row.RelativeItem().AlignRight().Text(text =>
                        {
                            text.Span("Сторінка ").FontSize(8).FontColor(Colors.Grey.Medium);
                            text.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                            text.Span(" з ").FontSize(8).FontColor(Colors.Grey.Medium);
                            text.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });
                });
            }).GeneratePdf(path));

        return path;
    }

    // 3. Приймальна накладна

    private sealed record InvoiceHeader(string Invoice, DateTime Date, string Supplier, string Contact,
                                        string Edrpou, string Phone, string PaymentStatus, string Comment);

    private sealed record InvoiceLine(string Game, string Platform, string Region,
                                      decimal Price, int Quantity, decimal Sum);

    private static async Task<(InvoiceHeader Header, List<InvoiceLine> Lines)> LoadInvoiceAsync(int supplyId)
    {
        await using var conn = Db.CreateConnection();
        await conn.OpenAsync();

        InvoiceHeader header;
        await using (var cmd = new NpgsqlCommand(@"
            SELECT s.invoice_number, s.supply_date, su.company_name,
                   COALESCE(su.contact_person, '—'), COALESCE(su.edrpou, '—'), COALESCE(su.phone, '—'),
                   s.payment_status, COALESCE(s.comment, '')
            FROM Supplies s
            JOIN Suppliers su ON su.supplier_id = s.supplier_id
            WHERE s.supply_id = @id;", conn))
        {
            cmd.Parameters.AddWithValue("id", supplyId);
            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                throw new InvalidOperationException("Поставку не знайдено.");
            }

            header = new InvoiceHeader(reader.GetString(0), reader.GetDateTime(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
                reader.GetString(7));
        }

        var lines = new List<InvoiceLine>();
        await using (var cmd = new NpgsqlCommand(@"
            SELECT g.title, p.name, k.region, k.purchase_price, COUNT(*), SUM(k.purchase_price)
            FROM Activation_Keys k
            JOIN Games g ON g.game_id = k.game_id
            JOIN Platforms p ON p.platform_id = k.platform_id
            WHERE k.supply_id = @id
            GROUP BY g.title, p.name, k.region, k.purchase_price
            ORDER BY g.title, p.name;", conn))
        {
            cmd.Parameters.AddWithValue("id", supplyId);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lines.Add(new InvoiceLine(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                    reader.GetDecimal(3), (int)reader.GetInt64(4), reader.GetDecimal(5)));
            }
        }

        return (header, lines);
    }

    /// <summary>Створює приймальну накладну поставки і повертає шлях до PDF.</summary>
    public static async Task<string> CreateSupplyInvoiceAsync(int supplyId)
    {
        (InvoiceHeader h, List<InvoiceLine> lines) = await LoadInvoiceAsync(supplyId);
        string path = NewPath("SupplyInvoice_" + supplyId);

        int totalQuantity = lines.Sum(l => l.Quantity);
        decimal totalSum = lines.Sum(l => l.Sum);

        await Task.Run(() =>
            Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(x => x.FontFamily(FontName).FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item().Text("GAME STORE").FontSize(20).Bold();
                        column.Item().Text("Приймальна накладна № " + h.Invoice).FontSize(14).SemiBold();
                        column.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                    });

                    page.Content().PaddingVertical(12).Column(column =>
                    {
                        column.Spacing(8);

                        column.Item().Element(c => LabelValue(c, "Постачальник", h.Supplier, true));
                        column.Item().Element(c => LabelValue(c, "Контактна особа", h.Contact));
                        column.Item().Element(c => LabelValue(c, "Код ЄДРПОУ", h.Edrpou));
                        column.Item().Element(c => LabelValue(c, "Телефон", h.Phone));
                        column.Item().Element(c => LabelValue(c, "Дата поставки",
                            h.Date.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)));
                        column.Item().Element(c => LabelValue(c, "Статус оплати", h.PaymentStatus));
                        if (h.Comment.Length > 0)
                        {
                            column.Item().Element(c => LabelValue(c, "Коментар", h.Comment));
                        }

                        column.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(28);
                                c.RelativeColumn(3);
                                c.RelativeColumn(2);
                                c.ConstantColumn(60);
                                c.ConstantColumn(75);
                                c.ConstantColumn(45);
                                c.ConstantColumn(85);
                            });

                            table.Header(hd =>
                            {
                                hd.Cell().Element(HeaderCell).Text("№");
                                hd.Cell().Element(HeaderCell).Text("Гра");
                                hd.Cell().Element(HeaderCell).Text("Платформа");
                                hd.Cell().Element(HeaderCell).Text("Регіон");
                                hd.Cell().Element(HeaderCell).AlignRight().Text("Ціна");
                                hd.Cell().Element(HeaderCell).AlignRight().Text("К-сть");
                                hd.Cell().Element(HeaderCell).AlignRight().Text("Сума");
                            });

                            int number = 1;
                            foreach (InvoiceLine l in lines)
                            {
                                table.Cell().Element(BodyCell).Text((number++).ToString());
                                table.Cell().Element(BodyCell).Text(l.Game);
                                table.Cell().Element(BodyCell).Text(l.Platform);
                                table.Cell().Element(BodyCell).Text(l.Region);
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(l.Price));
                                table.Cell().Element(BodyCell).AlignRight().Text(l.Quantity.ToString());
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(l.Sum));
                            }
                        });

                        column.Item().AlignRight().Text(
                            "Разом ключів: " + totalQuantity + "   ·   Загальна вартість: " + Money(totalSum))
                              .FontSize(12).Bold();

                        column.Item().PaddingTop(36).Row(row =>
                        {
                            row.RelativeItem().Text("Здав: ______________________");
                            row.RelativeItem().AlignRight().Text("Прийняв: ______________________");
                        });
                    });

                    page.Footer().Row(row =>
                    {
                        row.RelativeItem().Text("Сформовано: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                           .FontSize(8).FontColor(Colors.Grey.Medium);

                        row.RelativeItem().AlignRight().Text(text =>
                        {
                            text.Span("Сторінка ").FontSize(8).FontColor(Colors.Grey.Medium);
                            text.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Medium);
                            text.Span(" з ").FontSize(8).FontColor(Colors.Grey.Medium);
                            text.TotalPages().FontSize(8).FontColor(Colors.Grey.Medium);
                        });
                    });
                });
            }).GeneratePdf(path));

        return path;
    }

    // Комірки таблиць

    private static IContainer HeaderCell(IContainer container) =>
        container.DefaultTextStyle(x => x.SemiBold())
                 .PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4);
}
