namespace MessApp.Application.Finance;

public interface IFinanceService
{
    Task<List<BazarDto>> GetBazarsAsync(int? monthId, int? memberId, DateOnly? date);
    Task<BazarDto?> GetBazarAsync(int id);
    Task<(BazarDto? Item, string? Error)> CreateBazarAsync(CreateBazarRequest request);
    Task<(BazarDto? Item, string? Error)> UpdateBazarAsync(int id, UpdateBazarRequest request);
    Task<(bool Success, string? Error)> DeleteBazarAsync(int id);

    Task<List<DepositDto>> GetDepositsAsync(int? monthId, int? memberId, DateOnly? date);
    Task<DepositDto?> GetDepositAsync(int id);
    Task<(DepositDto? Item, string? Error)> CreateDepositAsync(CreateDepositRequest request);
    Task<(DepositDto? Item, string? Error)> UpdateDepositAsync(int id, UpdateDepositRequest request);
    Task<(bool Success, string? Error)> DeleteDepositAsync(int id);

    Task<List<ExtraCostDto>> GetExtraCostsAsync(int? monthId);
    Task<ExtraCostDto?> GetExtraCostAsync(int id);
    Task<(ExtraCostDto? Item, string? Error)> CreateExtraCostAsync(CreateExtraCostRequest request);
    Task<(ExtraCostDto? Item, string? Error)> UpdateExtraCostAsync(int id, UpdateExtraCostRequest request);
    Task<(bool Success, string? Error)> DeleteExtraCostAsync(int id);
}
