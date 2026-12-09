namespace MessApp.Application.Months;

public interface IReportExportService
{
    Task<byte[]?> ExportPdfAsync(int monthId);
    Task<byte[]?> ExportExcelAsync(int monthId);
}
