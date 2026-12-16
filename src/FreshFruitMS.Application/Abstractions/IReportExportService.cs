namespace FreshFruitMS.Application.Abstractions;

public interface IReportExportService
{
    byte[] ExportExcel(
        string title,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows);

    byte[] ExportPdf(
        string title,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows);
}
