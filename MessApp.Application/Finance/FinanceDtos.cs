using MessApp.Domain.Enums;

namespace MessApp.Application.Finance;

public record BazarDto(int Id, int MessMonthId, DateOnly Date, decimal Amount, int BoughtByMemberId, string BoughtByName, string? Note, bool HasReceipt);
public record CreateBazarRequest(int MessMonthId, DateOnly Date, decimal Amount, int BoughtByMemberId, string? Note);
public record UpdateBazarRequest(DateOnly Date, decimal Amount, int BoughtByMemberId, string? Note);

public record DepositDto(int Id, int MessMonthId, int MemberId, string MemberName, decimal Amount, DateOnly Date, string? Note);
public record CreateDepositRequest(int MessMonthId, int MemberId, decimal Amount, DateOnly Date, string? Note);
public record UpdateDepositRequest(int MemberId, decimal Amount, DateOnly Date, string? Note);

public record ExtraCostDto(int Id, int MessMonthId, CostType Type, SplitType SplitType, decimal Amount, string? Note);
public record CreateExtraCostRequest(int MessMonthId, CostType Type, SplitType SplitType, decimal Amount, string? Note);
public record UpdateExtraCostRequest(CostType Type, SplitType SplitType, decimal Amount, string? Note);
