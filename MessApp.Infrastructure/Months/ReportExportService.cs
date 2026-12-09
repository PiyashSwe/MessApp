using ClosedXML.Excel;
using MessApp.Application.Months;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MessApp.Infrastructure.Months;

public sealed class ReportExportService : IReportExportService
{
    private readonly ICalculationService _calculations;

    public ReportExportService(ICalculationService calculations) => _calculations = calculations;

    public async Task<byte[]?> ExportExcelAsync(int monthId)
    {
        var summary = await _calculations.GetSummaryAsync(monthId);
        if (summary is null) return null;

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Month Summary");
        sheet.Cell(1, 1).Value = $"Mess month summary: {summary.Year}-{summary.Month:00}";
        sheet.Range(1, 1, 1, 8).Merge().Style.Font.Bold = true;
        sheet.Cell(2, 1).Value = "Total Bazar"; sheet.Cell(2, 2).Value = summary.TotalBazar;
        sheet.Cell(3, 1).Value = "Total Meals"; sheet.Cell(3, 2).Value = summary.TotalMeals;
        sheet.Cell(4, 1).Value = "Meal Rate"; sheet.Cell(4, 2).Value = summary.MealRate;
        sheet.Cell(5, 1).Value = "Rest Balance"; sheet.Cell(5, 2).Value = summary.RestBalance;

        var headers = new[] { "Member", "Meals", "Meal Rate", "Meal Cost", "Deposit", "Shared Cost", "Give/Take", "Final Balance" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(7, i + 1).Value = headers[i];
        var header = sheet.Range(7, 1, 7, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;

        for (var i = 0; i < summary.Members.Count; i++)
        {
            var member = summary.Members[i];
            var row = i + 8;
            sheet.Cell(row, 1).Value = member.MemberName;
            sheet.Cell(row, 2).Value = member.TotalMeals;
            sheet.Cell(row, 3).Value = member.MealRate;
            sheet.Cell(row, 4).Value = member.MealCost;
            sheet.Cell(row, 5).Value = member.TotalDeposit;
            sheet.Cell(row, 6).Value = member.SharedCost;
            sheet.Cell(row, 7).Value = member.GiveTake;
            sheet.Cell(row, 8).Value = member.FinalBalance;
        }

        sheet.Columns().AdjustToContents();
        sheet.SheetView.FreezeRows(7);
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public async Task<byte[]?> ExportPdfAsync(int monthId)
    {
        var summary = await _calculations.GetSummaryAsync(monthId);
        if (summary is null) return null;

        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(24);
            page.DefaultTextStyle(x => x.FontSize(8));
            page.Header().Text($"Mess month summary: {summary.Year}-{summary.Month:00}").FontSize(18).Bold();
            page.Content().Column(column =>
            {
                column.Spacing(8);
                column.Item().Text($"Total Bazar: {summary.TotalBazar:N2}    Total Meals: {summary.TotalMeals:N2}    Meal Rate: {summary.MealRate:N4}    Rest Balance: {summary.RestBalance:N2}");
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.5f);
                        for (var i = 0; i < 7; i++) columns.RelativeColumn();
                    });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { "Member", "Meals", "Rate", "Meal Cost", "Deposit", "Shared Cost", "Give/Take", "Final Balance" })
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text(title).Bold();
                    });
                    foreach (var member in summary.Members)
                    {
                        table.Cell().Padding(4).Text(member.MemberName);
                        table.Cell().Padding(4).Text(member.TotalMeals.ToString("N2"));
                        table.Cell().Padding(4).Text(member.MealRate.ToString("N4"));
                        table.Cell().Padding(4).Text(member.MealCost.ToString("N2"));
                        table.Cell().Padding(4).Text(member.TotalDeposit.ToString("N2"));
                        table.Cell().Padding(4).Text(member.SharedCost.ToString("N2"));
                        table.Cell().Padding(4).Text(member.GiveTake.ToString("N2"));
                        table.Cell().Padding(4).Text(member.FinalBalance.ToString("N2"));
                    }
                });
            });
            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Page ");
                text.CurrentPageNumber();
            });
        })).GeneratePdf();
    }
}
