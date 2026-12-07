using MessApp.Application.Months;
using MessApp.Domain.Entities;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Months;

public class MonthService : IMonthService
{
    private readonly AppDbContext _db;
    public MonthService(AppDbContext db) => _db = db;

    public async Task<List<MonthDto>> GetAllAsync()
    {
        var list = await _db.MessMonths.AsNoTracking()
            .OrderByDescending(m => m.Year).ThenByDescending(m => m.Month)
            .ToListAsync();
        return list.Select(ToDto).ToList();
    }

    public async Task<MonthDto?> GetByIdAsync(int id)
    {
        var m = await _db.MessMonths.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return m is null ? null : ToDto(m);
    }

    public async Task<(MonthDto? Month, string? Error)> CreateAsync(CreateMonthRequest request)
    {
        if (request.Month < 1 || request.Month > 12)
            return (null, "Month must be between 1 and 12.");
        if (request.Year < 2020 || request.Year > 2100)
            return (null, "Year is not valid.");

        if (await _db.MessMonths.AnyAsync(m => m.Year == request.Year && m.Month == request.Month))
            return (null, "This month already exists.");

        var month = new MessMonth { Year = request.Year, Month = request.Month };
        _db.MessMonths.Add(month);
        await _db.SaveChangesAsync();
        return (ToDto(month), null);
    }

    // Closing locks the month. The final summary snapshot will be added in Step 4.
    public async Task<(bool Success, string? Error)> CloseAsync(int id)
    {
        var month = await _db.MessMonths.FindAsync(id);
        if (month is null) return (false, "Month not found.");
        if (month.IsClosed) return (false, "Month is already closed.");

        month.IsClosed = true;
        month.ClosedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private static MonthDto ToDto(MessMonth m) =>
        new(m.Id, m.Year, m.Month, m.IsClosed, m.ClosedAt);
}