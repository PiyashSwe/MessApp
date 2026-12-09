using MessApp.Application.Meals;
using MessApp.Domain.Entities;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Meals;

public class MealService : IMealService
{
    private readonly AppDbContext _db;
    public MealService(AppDbContext db) => _db = db;

    public async Task<List<MealDto>> GetAllAsync(int? monthId, int? memberId, DateOnly? date)
    {
        var query = _db.Meals.AsNoTracking().AsQueryable();
        if (monthId.HasValue) query = query.Where(m => m.MessMonthId == monthId.Value);
        if (memberId.HasValue) query = query.Where(m => m.MemberId == memberId.Value);
        if (date.HasValue) query = query.Where(m => m.Date == date.Value);

        return await query.OrderBy(m => m.Date).ThenBy(m => m.Member.SortOrder)
            .Select(m => new MealDto(m.Id, m.MessMonthId, m.MemberId, m.Member.Name, m.Date, m.Count))
            .ToListAsync();
    }

    public async Task<MealDto?> GetByIdAsync(int id) => await _db.Meals.AsNoTracking()
        .Where(m => m.Id == id)
        .Select(m => new MealDto(m.Id, m.MessMonthId, m.MemberId, m.Member.Name, m.Date, m.Count))
        .FirstOrDefaultAsync();

    public async Task<(MealDto? Meal, string? Error)> CreateAsync(CreateMealRequest request)
    {
        var error = ValidateCount(request.Count);
        if (error is not null) return (null, error);

        var month = await _db.MessMonths.FindAsync(request.MessMonthId);
        if (month is null) return (null, "Month not found.");
        if (month.IsClosed) return (null, "This month is closed.");
        if (request.Date.Year != month.Year || request.Date.Month != month.Month)
            return (null, "Meal date must be within the selected month.");
        if (!await _db.Members.AnyAsync(m => m.Id == request.MemberId))
            return (null, "Member not found.");
        if (await _db.Meals.AnyAsync(m => m.MemberId == request.MemberId && m.Date == request.Date))
            return (null, "A meal entry already exists for this member and date.");

        var meal = new Meal
        {
            MessMonthId = request.MessMonthId,
            MemberId = request.MemberId,
            Date = request.Date,
            Count = request.Count
        };
        _db.Meals.Add(meal);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(meal.Id), null);
    }

    public async Task<(MealDto? Meal, string? Error)> UpdateAsync(int id, UpdateMealRequest request)
    {
        var meal = await _db.Meals.Include(m => m.MessMonth).FirstOrDefaultAsync(m => m.Id == id);
        if (meal is null) return (null, "Meal entry not found.");
        if (meal.MessMonth.IsClosed) return (null, "This month is closed.");
        var error = ValidateCount(request.Count);
        if (error is not null) return (null, error);

        meal.Count = request.Count;
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var meal = await _db.Meals.Include(m => m.MessMonth).FirstOrDefaultAsync(m => m.Id == id);
        if (meal is null) return (false, "Meal entry not found.");
        if (meal.MessMonth.IsClosed) return (false, "This month is closed.");

        _db.Meals.Remove(meal);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private static string? ValidateCount(decimal count)
    {
        if (count < 0 || count > 99) return "Meal count must be between 0 and 99.";
        if (count * 2 != decimal.Truncate(count * 2))
            return "Meal count must use whole or half increments (for example, 1 or 1.5).";
        return null;
    }
}
