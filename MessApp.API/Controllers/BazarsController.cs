using MessApp.Application.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessApp.API.Controllers;

[ApiController]
[Route("api/bazars")]
[Authorize]
public class BazarsController : ControllerBase
{
    private readonly IFinanceService _finance;
    private readonly IBazarReceiptService _receipts;
    public BazarsController(IFinanceService finance, IBazarReceiptService receipts)
    {
        _finance = finance;
        _receipts = receipts;
    }

    [HttpPost("{id:int}/receipt"), Authorize(Roles = "Manager")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadReceipt(int id, IFormFile file)
    {
        if (file is null) return BadRequest(new { message = "Receipt image file is required." });
        await using var stream = file.OpenReadStream();
        var (success, error) = await _receipts.UploadAsync(id, stream, file.ContentType, file.Length);
        return success ? Ok(new { message = "Receipt uploaded.", url = $"/api/bazars/{id}/receipt" }) : BadRequest(new { message = error });
    }

    [HttpGet("{id:int}/receipt")]
    public async Task<IActionResult> GetReceipt(int id)
    {
        var (content, contentType) = await _receipts.GetAsync(id);
        return content is null || contentType is null ? NotFound() : File(content, contentType);
    }

    [HttpDelete("{id:int}/receipt"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> DeleteReceipt(int id)
    {
        var (success, error) = await _receipts.DeleteAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? monthId, [FromQuery] int? memberId, [FromQuery] DateOnly? date)
        => Ok(await _finance.GetBazarsAsync(monthId, memberId, date));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _finance.GetBazarAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost, Authorize(Roles = "Manager")]
    public async Task<IActionResult> Create(CreateBazarRequest request)
    {
        var (item, error) = await _finance.CreateBazarAsync(request);
        return item is null ? BadRequest(new { message = error }) : CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Update(int id, UpdateBazarRequest request)
    {
        var (item, error) = await _finance.UpdateBazarAsync(id, request);
        return item is null ? BadRequest(new { message = error }) : Ok(item);
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Manager")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _finance.DeleteBazarAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }
}
