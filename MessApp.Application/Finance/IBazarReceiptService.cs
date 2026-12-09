namespace MessApp.Application.Finance;

public interface IBazarReceiptService
{
    Task<(bool Success, string? Error)> UploadAsync(int bazarId, Stream content, string contentType, long length);
    Task<(Stream? Content, string? ContentType)> GetAsync(int bazarId);
    Task<(bool Success, string? Error)> DeleteAsync(int bazarId);
    void DeleteStoredFile(string? fileName);
}
