namespace MessApp.Application.Meals;

public interface IMealService
{
    Task<List<MealDto>> GetAllAsync(int? monthId, int? memberId, DateOnly? date);
    Task<MealDto?> GetByIdAsync(int id);
    Task<(MealDto? Meal, string? Error)> CreateAsync(CreateMealRequest request);
    Task<(MealDto? Meal, string? Error)> UpdateAsync(int id, UpdateMealRequest request);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
