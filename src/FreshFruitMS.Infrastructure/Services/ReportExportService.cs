using System.Globalization;
using ClosedXML.Excel;
using FreshFruitMS.Application.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreshFruitMS.Infrastructure.Services;

public sealed class ReportExportService : IReportExportService
{
    private const int MaximumColumns = 12;

    public ReportExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] ExportExcel(
        string title,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Validate(headers, rows);
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(SafeWorksheetName(title));
        worksheet.Cell(1, 1).Value = title;
        worksheet.Range(1, 1, 1, headers.Count).Merge();
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(1, 1).Style.Font.FontSize = 16;
        for (var index = 0; index < headers.Count; index++)
        {
            worksheet.Cell(3, index + 1).Value = headers[index];
            worksheet.Cell(3, index + 1).Style.Font.Bold = true;
            worksheet.Cell(3, index + 1).Style.Fill.BackgroundColor = XLColor.LightGreen;
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            for (var columnIndex = 0; columnIndex < headers.Count; columnIndex++)
            {
                var cell = worksheet.Cell(rowIndex + 4, columnIndex + 1);
                var value = rows[rowIndex][columnIndex];
                if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    cell.Value = date.ToDateTime(TimeOnly.MinValue);
                    cell.Style.DateFormat.Format = "yyyy-mm-dd";
                }
                else if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                {
                    cell.Value = number;
                }
                else
                {
                    cell.Value = value;
                }
            }
        }

        worksheet.SheetView.FreezeRows(3);
        worksheet.Range(3, 1, Math.Max(3, rows.Count + 3), headers.Count).SetAutoFilter();
        worksheet.Columns().AdjustToContents(10, 50);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] ExportPdf(
        string title,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Validate(headers, rows);
        return Document.Create(document =>
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(style => style.FontSize(8));
                page.Header()
                    .Text(title)
                    .SemiBold()
                    .FontSize(16)
                    .FontColor(Colors.Green.Darken2);
                page.Content().PaddingVertical(12).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var _ in headers)
                        {
                            columns.RelativeColumn();
                        }
                    });
                    table.Header(header =>
                    {
                        foreach (var heading in headers)
                        {
                            header.Cell().Element(HeaderCell).Text(heading);
                        }
                    });
                    foreach (var row in rows)
                    {
                        foreach (var value in row)
                        {
                            table.Cell().Element(BodyCell).Text(value);
                        }
                    }
                });
                page.Footer()
                    .AlignRight()
                    .Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                    });
            })).GeneratePdf();
    }

    private static void Validate(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (headers.Count is 0 or > MaximumColumns || rows.Any(row => row.Count != headers.Count))
        {
            throw new ArgumentException("Export data must have between 1 and 12 consistent columns.");
        }
    }

    private static string SafeWorksheetName(string value)
    {
        var invalidCharacters = new[] { '[', ']', ':', '*', '?', '/', '\\' };
        var name = new string(value.Where(character => !invalidCharacters.Contains(character)).ToArray());
        return string.IsNullOrWhiteSpace(name) ? "Report" : name[..Math.Min(name.Length, 31)];
    }

    private static QuestPDF.Infrastructure.IContainer HeaderCell(QuestPDF.Infrastructure.IContainer container) =>
        container.Background(Colors.Grey.Lighten2)
            .Padding(4)
            .DefaultTextStyle(style => style.SemiBold().FontSize(8));

    private static QuestPDF.Infrastructure.IContainer BodyCell(QuestPDF.Infrastructure.IContainer container) =>
        container.BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(4);
}
