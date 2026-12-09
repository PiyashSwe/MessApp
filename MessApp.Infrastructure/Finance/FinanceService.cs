using MessApp.Application.Finance;
using MessApp.Domain.Entities;
using MessApp.Domain.Enums;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Finance;

public class FinanceService : IFinanceService
{
    private readonly AppDbContext _db;
    private readonly IBazarReceiptService _receipts;
    public FinanceService(AppDbContext db, IBazarReceiptService receipts)
    {
        _db = db;
        _receipts = receipts;
    }

    public async Task<List<BazarDto>> GetBazarsAsync(int? monthId, int? memberId, DateOnly? date)
    {
        var q = _db.Bazars.AsNoTracking().AsQueryable();
        if (monthId.HasValue) q = q.Where(x => x.MessMonthId == monthId.Value);
        if (memberId.HasValue) q = q.Where(x => x.BoughtByMemberId == memberId.Value);
        if (date.HasValue) q = q.Where(x => x.Date == date.Value);
        return await q.OrderByDescending(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new BazarDto(x.Id, x.MessMonthId, x.Date, x.Amount, x.BoughtByMemberId, x.BoughtBy.Name, x.Note, x.ReceiptFileName != null)).ToListAsync();
    }

    public async Task<BazarDto?> GetBazarAsync(int id) => await _db.Bazars.AsNoTracking().Where(x => x.Id == id)
        .Select(x => new BazarDto(x.Id, x.MessMonthId, x.Date, x.Amount, x.BoughtByMemberId, x.BoughtBy.Name, x.Note, x.ReceiptFileName != null)).FirstOrDefaultAsync();

    public async Task<(BazarDto? Item, string? Error)> CreateBazarAsync(CreateBazarRequest r)
    {
        var error = await ValidateDatedEntry(r.MessMonthId, r.Date, r.Amount, r.BoughtByMemberId);
        if (error is not null) return (null, error);
        if (!ValidNote(r.Note)) return (null, "Note cannot exceed 300 characters.");
        var item = new Bazar { MessMonthId = r.MessMonthId, Date = r.Date, Amount = r.Amount, BoughtByMemberId = r.BoughtByMemberId, Note = TrimNote(r.Note) };
        _db.Bazars.Add(item); await _db.SaveChangesAsync();
        return (await GetBazarAsync(item.Id), null);
    }

    public async Task<(BazarDto? Item, string? Error)> UpdateBazarAsync(int id, UpdateBazarRequest r)
    {
        var item = await _db.Bazars.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (null, "Bazar entry not found.");
        if (item.MessMonth.IsClosed) return (null, "This month is closed.");
        var error = await ValidateDatedEntry(item.MessMonthId, r.Date, r.Amount, r.BoughtByMemberId);
        if (error is not null) return (null, error);
        if (!ValidNote(r.Note)) return (null, "Note cannot exceed 300 characters.");
        item.Date = r.Date; item.Amount = r.Amount; item.BoughtByMemberId = r.BoughtByMemberId; item.Note = TrimNote(r.Note);
        await _db.SaveChangesAsync(); return (await GetBazarAsync(id), null);
    }

    public async Task<(bool Success, string? Error)> DeleteBazarAsync(int id)
    {
        var item = await _db.Bazars.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (false, "Bazar entry not found.");
        if (item.MessMonth.IsClosed) return (false, "This month is closed.");
        var receiptFileName = item.ReceiptFileName;
        _db.Bazars.Remove(item);
        await _db.SaveChangesAsync();
        _receipts.DeleteStoredFile(receiptFileName);
        return (true, null);
    }

    public async Task<List<DepositDto>> GetDepositsAsync(int? monthId, int? memberId, DateOnly? date)
    {
        var q = _db.Deposits.AsNoTracking().AsQueryable();
        if (monthId.HasValue) q = q.Where(x => x.MessMonthId == monthId.Value);
        if (memberId.HasValue) q = q.Where(x => x.MemberId == memberId.Value);
        if (date.HasValue) q = q.Where(x => x.Date == date.Value);
        return await q.OrderByDescending(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new DepositDto(x.Id, x.MessMonthId, x.MemberId, x.Member.Name, x.Amount, x.Date, x.Note)).ToListAsync();
    }

    public async Task<DepositDto?> GetDepositAsync(int id) => await _db.Deposits.AsNoTracking().Where(x => x.Id == id)
        .Select(x => new DepositDto(x.Id, x.MessMonthId, x.MemberId, x.Member.Name, x.Amount, x.Date, x.Note)).FirstOrDefaultAsync();

    public async Task<(DepositDto? Item, string? Error)> CreateDepositAsync(CreateDepositRequest r)
    {
        var error = await ValidateDatedEntry(r.MessMonthId, r.Date, r.Amount, r.MemberId);
        if (error is not null) return (null, error);
        if (!ValidNote(r.Note)) return (null, "Note cannot exceed 300 characters.");
        var item = new Deposit { MessMonthId = r.MessMonthId, MemberId = r.MemberId, Amount = r.Amount, Date = r.Date, Note = TrimNote(r.Note) };
        _db.Deposits.Add(item); await _db.SaveChangesAsync(); return (await GetDepositAsync(item.Id), null);
    }

    public async Task<(DepositDto? Item, string? Error)> UpdateDepositAsync(int id, UpdateDepositRequest r)
    {
        var item = await _db.Deposits.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (null, "Deposit not found.");
        if (item.MessMonth.IsClosed) return (null, "This month is closed.");
        var error = await ValidateDatedEntry(item.MessMonthId, r.Date, r.Amount, r.MemberId);
        if (error is not null) return (null, error);
        if (!ValidNote(r.Note)) return (null, "Note cannot exceed 300 characters.");
        item.MemberId = r.MemberId; item.Amount = r.Amount; item.Date = r.Date; item.Note = TrimNote(r.Note);
        await _db.SaveChangesAsync(); return (await GetDepositAsync(id), null);
    }

    public async Task<(bool Success, string? Error)> DeleteDepositAsync(int id)
    {
        var item = await _db.Deposits.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (false, "Deposit not found.");
        if (item.MessMonth.IsClosed) return (false, "This month is closed.");
        _db.Deposits.Remove(item); await _db.SaveChangesAsync(); return (true, null);
    }

    public async Task<List<ExtraCostDto>> GetExtraCostsAsync(int? monthId)
    {
        var q = _db.ExtraCosts.AsNoTracking().AsQueryable();
        if (monthId.HasValue) q = q.Where(x => x.MessMonthId == monthId.Value);
        return await q.OrderBy(x => x.Id)
            .Select(x => new ExtraCostDto(x.Id, x.MessMonthId, x.Type, x.SplitType, x.Amount, x.Note)).ToListAsync();
    }

    public async Task<ExtraCostDto?> GetExtraCostAsync(int id) => await _db.ExtraCosts.AsNoTracking()
        .Where(x => x.Id == id)
        .Select(x => new ExtraCostDto(x.Id, x.MessMonthId, x.Type, x.SplitType, x.Amount, x.Note))
        .FirstOrDefaultAsync();

    public async Task<(ExtraCostDto? Item, string? Error)> CreateExtraCostAsync(CreateExtraCostRequest r)
    {
        var error = await ValidateExtraCost(r.MessMonthId, r.Type, r.SplitType, r.Amount, r.Note);
        if (error is not null) return (null, error);
        var item = new ExtraCost { MessMonthId = r.MessMonthId, Type = r.Type, SplitType = r.SplitType, Amount = r.Amount, Note = TrimNote(r.Note) };
        _db.ExtraCosts.Add(item); await _db.SaveChangesAsync(); return (await GetExtraCostAsync(item.Id), null);
    }

    public async Task<(ExtraCostDto? Item, string? Error)> UpdateExtraCostAsync(int id, UpdateExtraCostRequest r)
    {
        var item = await _db.ExtraCosts.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (null, "Extra cost not found.");
        if (item.MessMonth.IsClosed) return (null, "This month is closed.");
        var error = ValidateExtraCostFields(r.Type, r.SplitType, r.Amount, r.Note);
        if (error is not null) return (null, error);
        item.Type = r.Type; item.SplitType = r.SplitType; item.Amount = r.Amount; item.Note = TrimNote(r.Note);
        await _db.SaveChangesAsync(); return (await GetExtraCostAsync(id), null);
    }

    public async Task<(bool Success, string? Error)> DeleteExtraCostAsync(int id)
    {
        var item = await _db.ExtraCosts.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return (false, "Extra cost not found.");
        if (item.MessMonth.IsClosed) return (false, "This month is closed.");
        _db.ExtraCosts.Remove(item); await _db.SaveChangesAsync(); return (true, null);
    }

    private async Task<string?> ValidateDatedEntry(int monthId, DateOnly date, decimal amount, int memberId)
    {
        var month = await _db.MessMonths.FindAsync(monthId);
        if (month is null) return "Month not found.";
        if (month.IsClosed) return "This month is closed.";
        if (date.Year != month.Year || date.Month != month.Month) return "Date must be within the selected month.";
        if (amount <= 0 || amount > 9999999999999999.99m) return "Amount must be greater than zero and fit in a decimal(18,2).";
        if (!await _db.Members.AnyAsync(x => x.Id == memberId)) return "Member not found.";
        return null;
    }

    private async Task<string?> ValidateExtraCost(int monthId, CostType type, SplitType splitType, decimal amount, string? note)
    {
        var month = await _db.MessMonths.FindAsync(monthId);
        if (month is null) return "Month not found.";
        if (month.IsClosed) return "This month is closed.";
        return ValidateExtraCostFields(type, splitType, amount, note);
    }

    private static string? ValidateExtraCostFields(CostType type, SplitType splitType, decimal amount, string? note)
    {
        if (!Enum.IsDefined(type)) return "Cost type is invalid.";
        if (!Enum.IsDefined(splitType)) return "Split type is invalid.";
        if (amount <= 0 || amount > 9999999999999999.99m) return "Amount must be greater than zero and fit in a decimal(18,2).";
        if (!ValidNote(note)) return "Note cannot exceed 300 characters.";
        return null;
    }

    private static bool ValidNote(string? note) => note is null || note.Length <= 300;
    private static string? TrimNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
