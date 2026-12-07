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
    public MonthsController(IMonthService months) => _months = months;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _months.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var month = await _months.GetByIdAsync(id);
        return month is null ? NotFound() : Ok(month);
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