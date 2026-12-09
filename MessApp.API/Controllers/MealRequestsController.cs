using MessApp.Application.Meals;
using MessApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/meal-requests")]
[Authorize]
public class MealRequestsController : ControllerBase
{
    private readonly IMealRequestService _requests;
    public MealRequestsController(IMealRequestService requests) => _requests = requests;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? monthId, [FromQuery] MealRequestStatus? status)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value)) return BadRequest(new { message = "Request status is invalid." });
        if (User.IsInRole("Manager")) return Ok(await _requests.GetAsync(null, monthId, status));
        if (!TryGetMemberId(out var memberId)) return NotFound(new { message = "This account is not linked to a member." });
        return Ok(await _requests.GetAsync(memberId, monthId, status));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateMealRequestCommand request)
    {
        if (!TryGetMemberId(out var memberId)) return NotFound(new { message = "This account is not linked to a member." });
        var (item, error) = await _requests.CreateAsync(memberId, request);
        return item is null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetAll), new { monthId = item.MessMonthId }, item);
    }

    [HttpPost("{id:int}/approve"), Authorize(Roles = "Manager")]
    public Task<IActionResult> Approve(int id, ReviewMealRequest request) => Review(id, request, true);

    [HttpPost("{id:int}/reject"), Authorize(Roles = "Manager")]
    public Task<IActionResult> Reject(int id, ReviewMealRequest request) => Review(id, request, false);

    private async Task<IActionResult> Review(int id, ReviewMealRequest request, bool approve)
    {
        if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var reviewerId))
            return Unauthorized();
        var (success, error) = await _requests.ReviewAsync(id, reviewerId, approve, request.Note);
        return success ? Ok(new { message = approve ? "Meal request approved." : "Meal request rejected." })
            : BadRequest(new { message = error });
    }

    private bool TryGetMemberId(out int memberId) =>
        int.TryParse(User.FindFirst("memberId")?.Value, out memberId) && memberId > 0;
}
