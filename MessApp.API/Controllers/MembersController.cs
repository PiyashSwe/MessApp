using MessApp.Application.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/members")]
[Authorize]   // any logged-in user can read
public class MembersController : ControllerBase
{
    private readonly IMemberService _members;
    public MembersController(IMemberService members) => _members = members;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false)
        => Ok(await _members.GetAllAsync(activeOnly));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var member = await _members.GetByIdAsync(id);
        return member is null ? NotFound() : Ok(member);
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateMemberRequest request)
    {
        var (member, error) = await _members.CreateAsync(request);
        return member is null
            ? BadRequest(new { message = error })
            : CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Update(int id, UpdateMemberRequest request)
    {
        var (member, error) = await _members.UpdateAsync(id, request);
        return member is null ? BadRequest(new { message = error }) : Ok(member);
    }

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool value)
    {
        var ok = await _members.SetActiveAsync(id, value);
        return ok ? Ok(new { message = value ? "Member activated." : "Member deactivated." }) : NotFound();
    }
}