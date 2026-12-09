using MessApp.Application.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/extra-costs")]
[Authorize]
public class ExtraCostsController : ControllerBase
{
    private readonly IFinanceService _finance;
    public ExtraCostsController(IFinanceService finance) => _finance = finance;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? monthId) => Ok(await _finance.GetExtraCostsAsync(monthId));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _finance.GetExtraCostAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost, Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateExtraCostRequest request)
    {
        var (item, error) = await _finance.CreateExtraCostAsync(request);
        return item is null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Update(int id, UpdateExtraCostRequest request)
    {
        var (item, error) = await _finance.UpdateExtraCostAsync(id, request);
        return item is null ? BadRequest(new { message = error }) : Ok(item);
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _finance.DeleteExtraCostAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }
}
