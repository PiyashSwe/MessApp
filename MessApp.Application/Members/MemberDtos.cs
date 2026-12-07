namespace MessApp.Application.Members;

public record MemberDto(int Id, string Name, string? Phone, DateOnly JoinDate,
    DateOnly? LeaveDate, bool IsActive, int SortOrder);

public record CreateMemberRequest(string Name, string? Phone, DateOnly? JoinDate, int SortOrder);

public record UpdateMemberRequest(string Name, string? Phone, int SortOrder);