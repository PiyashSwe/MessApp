namespace MessApp.Application.Months;

public interface ICalculationService
{
    Task<MonthSummaryDto?> GetSummaryAsync(int monthId);
}
