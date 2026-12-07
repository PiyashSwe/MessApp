using MessApp.Application.Members;
using MessApp.Domain.Entities;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MessApp.Infrastructure.Members;

public class MemberService : IMemberService
{
    private readonly AppDbContext _db;
    public MemberService(AppDbContext db) => _db = db;

    public async Task<List<MemberDto>> GetAllAsync(bool activeOnly)
    {
        var query = _db.Members.AsNoTracking().AsQueryable();
        if (activeOnly) query = query.Where(m => m.IsActive);

        var list = await query.OrderBy(m => m.SortOrder).ThenBy(m => m.Name).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    public async Task<MemberDto?> GetByIdAsync(int id)
    {
        var m = await _db.Members.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return m is null ? null : ToDto(m);
    }

    public async Task<(MemberDto? Member, string? Error)> CreateAsync(CreateMemberRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return (null, "Name is required.");

        var member = new Member
        {
            Name = request.Name.Trim(),
            Phone = request.Phone?.Trim(),
            JoinDate = request.JoinDate ?? DateOnly.FromDateTime(DateTime.Today),
            SortOrder = request.SortOrder,
            IsActive = true
        };

        _db.Members.Add(member);
        await _db.SaveChangesAsync();
        return (ToDto(member), null);
    }

    public async Task<(MemberDto? Member, string? Error)> UpdateAsync(int id, UpdateMemberRequest request)
    {
        var member = await _db.Members.FindAsync(id);
        if (member is null) return (null, "Member not found.");
        if (string.IsNullOrWhiteSpace(request.Name)) return (null, "Name is required.");

        member.Name = request.Name.Trim();
        member.Phone = request.Phone?.Trim();
        member.SortOrder = request.SortOrder;

        await _db.SaveChangesAsync();
        return (ToDto(member), null);
    }

    // Inactive member is excluded from Equal-split costs (e.g. house rent)
    public async Task<bool> SetActiveAsync(int id, bool isActive)
    {
        var member = await _db.Members.FindAsync(id);
        if (member is null) return false;

        member.IsActive = isActive;
        member.LeaveDate = isActive ? null : DateOnly.FromDateTime(DateTime.Today);

        await _db.SaveChangesAsync();
        return true;
    }

    private static MemberDto ToDto(Member m) =>
        new(m.Id, m.Name, m.Phone, m.JoinDate, m.LeaveDate, m.IsActive, m.SortOrder);
}