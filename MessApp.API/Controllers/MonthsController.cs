using MessApp.Application.Months;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/months")]
[Authorize]
public class MonthsController : ControllerBase
{
    private readonly IMonthService _months;
    private readonly ICalculationService _calculations;
    public MonthsController(IMonthService months, ICalculationService calculations)
    {
        _months = months;
        _calculations = calculations;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _months.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var month = await _months.GetByIdAsync(id);
        return month is null ? NotFound() : Ok(month);
    }

    [HttpGet("{id:int}/summary")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> GetSummary(int id)
    {
        var summary = await _calculations.GetSummaryAsync(id);
        return summary is null ? NotFound() : Ok(summary);
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateMonthRequest request)
    {
        var (month, error) = await _months.CreateAsync(request);
        return month is null
            ? BadRequest(new { message = error })
            : CreatedAtAction(nameof(GetById), new { id = month.Id }, month);
    }

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Close(int id)
    {
        var (success, error) = await _months.CloseAsync(id);
        return success ? Ok(new { message = "Month closed." }) : BadRequest(new { message = error });
    }
}
