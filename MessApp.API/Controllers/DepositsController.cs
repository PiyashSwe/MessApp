using MessApp.Application.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/deposits")]
[Authorize]
public class DepositsController : ControllerBase
{
    private readonly IFinanceService _finance;
    public DepositsController(IFinanceService finance) => _finance = finance;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? monthId, [FromQuery] int? memberId, [FromQuery] DateOnly? date)
    {
        if (User.IsInRole("Manager")) return Ok(await _finance.GetDepositsAsync(monthId, memberId, date));
        if (!TryGetMemberId(out var ownMemberId)) return NotFound(new { message = "This account is not linked to a member." });
        if (memberId.HasValue && memberId.Value != ownMemberId) return NotFound();
        return Ok(await _finance.GetDepositsAsync(monthId, ownMemberId, date));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _finance.GetDepositAsync(id);
        if (item is not null && !User.IsInRole("Manager")
            && (!TryGetMemberId(out var ownMemberId) || item.MemberId != ownMemberId)) return NotFound();
        return item is null ? NotFound() : Ok(item);
    }

    private bool TryGetMemberId(out int memberId) =>
        int.TryParse(User.FindFirst("memberId")?.Value, out memberId) && memberId > 0;

    [HttpPost, Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateDepositRequest request)
    {
        var (item, error) = await _finance.CreateDepositAsync(request);
        return item is null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Update(int id, UpdateDepositRequest request)
    {
        var (item, error) = await _finance.UpdateDepositAsync(id, request);
        return item is null ? BadRequest(new { message = error }) : Ok(item);
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _finance.DeleteDepositAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }
}
