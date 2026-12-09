using MessApp.Application.Months;
using MessApp.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly ICalculationService _calculations;
    private readonly IPushNotificationService _notifications;
    public MeController(ICalculationService calculations, IPushNotificationService notifications)
    {
        _calculations = calculations;
        _notifications = notifications;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] int monthId)
    {
        if (monthId <= 0) return BadRequest(new { message = "A valid monthId is required." });
        if (!int.TryParse(User.FindFirst("memberId")?.Value, out var memberId) || memberId <= 0)
            return NotFound(new { message = "This account is not linked to a member." });

        var summary = await _calculations.GetSummaryAsync(monthId);
        if (summary is null) return NotFound(new { message = "Month not found." });

        var memberSummary = summary.Members.FirstOrDefault(x => x.MemberId == memberId);
        return memberSummary is null
            ? NotFound(new { message = "Member summary not found for this month." })
            : Ok(new { summary.MessMonthId, summary.Year, summary.Month, memberSummary });
    }

    [HttpPost("push-token")]
    public async Task<IActionResult> RegisterPushToken(RegisterPushTokenRequest request)
    {
        if (!TryGetMemberId(out var memberId)) return NotFound(new { message = "This account is not linked to a member." });
        await _notifications.RegisterDeviceAsync(memberId, request.Token.Trim(), request.Platform);
        return Ok(new { message = "Push token registered." });
    }

    [HttpDelete("push-token")]
    public async Task<IActionResult> RemovePushToken([FromQuery] string token)
    {
        if (!TryGetMemberId(out var memberId)) return NotFound(new { message = "This account is not linked to a member." });
        await _notifications.RemoveDeviceAsync(memberId, token);
        return NoContent();
    }

    private bool TryGetMemberId(out int memberId) =>
        int.TryParse(User.FindFirst("memberId")?.Value, out memberId) && memberId > 0;
}
