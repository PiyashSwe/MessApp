using MessApp.Application.Months;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/months/{monthId:int}/reports")]
[Authorize(Roles = "Manager")]
public class ReportsController : ControllerBase
{
    private readonly IReportExportService _reports;
    public ReportsController(IReportExportService reports) => _reports = reports;

    [HttpGet("pdf")]
    public async Task<IActionResult> Pdf(int monthId)
    {
        var content = await _reports.ExportPdfAsync(monthId);
        return content is null ? NotFound(new { message = "Month not found." })
            : File(content, "application/pdf", $"mess-month-{monthId}.pdf");
    }

    [HttpGet("excel")]
    public async Task<IActionResult> Excel(int monthId)
    {
        var content = await _reports.ExportExcelAsync(monthId);
        return content is null ? NotFound(new { message = "Month not found." })
            : File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"mess-month-{monthId}.xlsx");
    }
}
