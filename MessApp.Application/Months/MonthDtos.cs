namespace MessApp.Application.Months;

public record MonthDto(int Id, int Year, int Month, bool IsClosed, DateTime? ClosedAt);

public record CreateMonthRequest(int Year, int Month);