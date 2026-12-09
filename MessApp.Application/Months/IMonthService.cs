namespace MessApp.Application.Months;

public interface IMonthService
{
    Task<List<MonthDto>> GetAllAsync();
    Task<MonthDto?> GetByIdAsync(int id);
    Task<(MonthDto? Month, string? Error)> CreateAsync(CreateMonthRequest request);
    Task<(bool Success, string? Error)> CloseAsync(int id);
}
