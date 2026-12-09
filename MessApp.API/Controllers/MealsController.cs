using MessApp.Application.Meals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/meals")]
[Authorize]
public class MealsController : ControllerBase
{
    private readonly IMealService _meals;
    public MealsController(IMealService meals) => _meals = meals;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? monthId,
        [FromQuery] int? memberId,
        [FromQuery] DateOnly? date)
    {
        if (User.IsInRole("Manager")) return Ok(await _meals.GetAllAsync(monthId, memberId, date));
        if (!TryGetMemberId(out var ownMemberId)) return NotFound(new { message = "This account is not linked to a member." });
        if (memberId.HasValue && memberId.Value != ownMemberId) return NotFound();
        return Ok(await _meals.GetAllAsync(monthId, ownMemberId, date));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var meal = await _meals.GetByIdAsync(id);
        if (meal is not null && !User.IsInRole("Manager")
            && (!TryGetMemberId(out var ownMemberId) || meal.MemberId != ownMemberId)) return NotFound();
        return meal is null ? NotFound() : Ok(meal);
    }

    private bool TryGetMemberId(out int memberId) =>
        int.TryParse(User.FindFirst("memberId")?.Value, out memberId) && memberId > 0;

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateMealRequest request)
    {
        var (meal, error) = await _meals.CreateAsync(request);
        return meal is null
            ? BadRequest(new { message = error })
            : CreatedAtAction(nameof(GetById), new { id = meal.Id }, meal);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Update(int id, UpdateMealRequest request)
    {
        var (meal, error) = await _meals.UpdateAsync(id, request);
        return meal is null ? BadRequest(new { message = error }) : Ok(meal);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _meals.DeleteAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }
}
