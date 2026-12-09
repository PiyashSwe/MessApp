namespace MessApp.Application.Meals;

public record MealDto(int Id, int MessMonthId, int MemberId, string MemberName, DateOnly Date, decimal Count);

public record CreateMealRequest(int MessMonthId, int MemberId, DateOnly Date, decimal Count);

public record UpdateMealRequest(decimal Count);
