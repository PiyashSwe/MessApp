using MessApp.Domain.Enums;

namespace MessApp.Application.Meals;

public record MealRequestDto(int Id, int MessMonthId, int MemberId, string MemberName,
    DateOnly Date, decimal Count, MealRequestStatus Status, string? Note,
    DateTime RequestedAt, DateTime? ReviewedAt, string? ReviewNote);

public record CreateMealRequestCommand(int MessMonthId, DateOnly Date, decimal Count, string? Note);
public record ReviewMealRequest(string? Note);
