namespace MessApp.Application.Months;

public record MonthDto(int Id, int Year, int Month, bool IsClosed, DateTime? ClosedAt);

public record CreateMonthRequest(int Year, int Month);

public record MemberSummaryDto(int MemberId, string MemberName, decimal TotalMeals,
    decimal MealRate, decimal MealCost, decimal TotalDeposit, decimal SharedCost,
    decimal GiveTake, decimal FinalBalance);

public record MonthSummaryDto(int MessMonthId, int Year, int Month, bool IsClosed,
    decimal TotalBazar, decimal TotalMeals, decimal MealRate, decimal RestBalance,
    List<MemberSummaryDto> Members);
