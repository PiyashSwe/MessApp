namespace MessApp.Application.Members;

public interface IMemberService
{
    Task<List<MemberDto>> GetAllAsync(bool activeOnly);
    Task<MemberDto?> GetByIdAsync(int id);
    Task<(MemberDto? Member, string? Error)> CreateAsync(CreateMemberRequest request);
    Task<(MemberDto? Member, string? Error)> UpdateAsync(int id, UpdateMemberRequest request);
    Task<bool> SetActiveAsync(int id, bool isActive);
}