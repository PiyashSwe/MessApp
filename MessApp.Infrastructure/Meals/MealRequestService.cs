using MessApp.Application.Meals;
using MessApp.Domain.Entities;
using MessApp.Domain.Enums;
using MessApp.Infrastructure.Data;
using MessApp.Application.Notifications;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Meals;

public class MealRequestService : IMealRequestService
{
    private readonly AppDbContext _db;
    private readonly IPushNotificationService _notifications;

    public MealRequestService(AppDbContext db, IPushNotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<List<MealRequestDto>> GetAsync(int? memberId, int? monthId, MealRequestStatus? status)
    {
        var query = _db.MealRequests.AsNoTracking().AsQueryable();
        if (memberId.HasValue) query = query.Where(x => x.MemberId == memberId.Value);
        if (monthId.HasValue) query = query.Where(x => x.MessMonthId == monthId.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        return await query.OrderByDescending(x => x.RequestedAt)
            .Select(x => new MealRequestDto(x.Id, x.MessMonthId, x.MemberId, x.Member.Name,
                x.Date, x.Count, x.Status, x.Note, x.RequestedAt, x.ReviewedAt, x.ReviewNote))
            .ToListAsync();
    }

    public async Task<(MealRequestDto? Request, string? Error)> CreateAsync(int memberId, CreateMealRequestCommand request)
    {
        if (request.MessMonthId <= 0 || request.Count < 0 || request.Count > 99
            || request.Count * 2 != decimal.Truncate(request.Count * 2))
            return (null, "Month and meal count are invalid. Use a whole or half meal count from 0 to 99.");
        if (request.Note?.Length > 300) return (null, "Note cannot exceed 300 characters.");
        if (request.Date < DateOnly.FromDateTime(DateTime.Today)) return (null, "Meal requests must be for today or a future date.");
        if (!await _db.Members.AnyAsync(x => x.Id == memberId && x.IsActive)) return (null, "Active member not found.");

        var month = await _db.MessMonths.FindAsync(request.MessMonthId);
        if (month is null) return (null, "Month not found.");
        if (month.IsClosed) return (null, "This month is closed.");
        if (request.Date.Year != month.Year || request.Date.Month != month.Month)
            return (null, "Request date must be within the selected month.");
        if (await _db.MealRequests.AnyAsync(x => x.MemberId == memberId && x.Date == request.Date && x.Status == MealRequestStatus.Pending))
            return (null, "You already have a pending request for this date.");

        var item = new MealRequest
        {
            MessMonthId = month.Id,
            MemberId = memberId,
            Date = request.Date,
            Count = request.Count,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Status = MealRequestStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
        _db.MealRequests.Add(item);
        await _db.SaveChangesAsync();
        return (await _db.MealRequests.AsNoTracking().Where(x => x.Id == item.Id)
            .Select(x => new MealRequestDto(x.Id, x.MessMonthId, x.MemberId, x.Member.Name,
                x.Date, x.Count, x.Status, x.Note, x.RequestedAt, x.ReviewedAt, x.ReviewNote)).FirstAsync(), null);
    }

    public async Task<(bool Success, string? Error)> ReviewAsync(int requestId, int reviewerUserId, bool approve, string? note)
    {
        if (note?.Length > 300) return (false, "Review note cannot exceed 300 characters.");
        var item = await _db.MealRequests.Include(x => x.MessMonth).Include(x => x.Member)
            .FirstOrDefaultAsync(x => x.Id == requestId);
        if (item is null) return (false, "Meal request not found.");
        if (item.Status != MealRequestStatus.Pending) return (false, "This request has already been reviewed.");
        if (item.MessMonth.IsClosed) return (false, "This month is closed.");

        if (approve)
        {
            var meal = await _db.Meals.FirstOrDefaultAsync(x => x.MemberId == item.MemberId && x.Date == item.Date);
            if (meal is null)
                _db.Meals.Add(new Meal { MessMonthId = item.MessMonthId, MemberId = item.MemberId, Date = item.Date, Count = item.Count });
            else
            {
                meal.MessMonthId = item.MessMonthId;
                meal.Count = item.Count;
            }
        }

        item.Status = approve ? MealRequestStatus.Approved : MealRequestStatus.Rejected;
        item.ReviewedAt = DateTime.UtcNow;
        item.ReviewedByUserId = reviewerUserId;
        item.ReviewNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await _db.SaveChangesAsync();

        await _notifications.NotifyMemberAsync(item.MemberId,
            approve ? "Meal request approved" : "Meal request rejected",
            approve ? $"Your meal request for {item.Date:yyyy-MM-dd} was approved." : $"Your meal request for {item.Date:yyyy-MM-dd} was rejected.");
        return (true, null);
    }
}
