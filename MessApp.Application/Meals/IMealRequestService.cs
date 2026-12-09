using MessApp.Domain.Enums;

namespace MessApp.Application.Meals;

public interface IMealRequestService
{
    Task<List<MealRequestDto>> GetAsync(int? memberId, int? monthId, MealRequestStatus? status);
    Task<(MealRequestDto? Request, string? Error)> CreateAsync(int memberId, CreateMealRequestCommand request);
    Task<(bool Success, string? Error)> ReviewAsync(int requestId, int reviewerUserId, bool approve, string? note);
}
