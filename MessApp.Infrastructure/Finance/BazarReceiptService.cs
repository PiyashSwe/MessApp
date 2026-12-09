using MessApp.Application.Finance;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace MessApp.Infrastructure.Finance;

public sealed class BazarReceiptService : IBazarReceiptService
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private readonly AppDbContext _db;
    private readonly string _storagePath;

    public BazarReceiptService(AppDbContext db, IHostEnvironment environment)
    {
        _db = db;
        _storagePath = Path.Combine(environment.ContentRootPath, "App_Data", "bazar-receipts");
    }

    public async Task<(bool Success, string? Error)> UploadAsync(int bazarId, Stream content, string contentType, long length)
    {
        if (length <= 0 || length > MaxFileSize) return (false, "Receipt image must be between 1 byte and 5 MB.");
        var bazar = await _db.Bazars.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == bazarId);
        if (bazar is null) return (false, "Bazar entry not found.");
        if (bazar.MessMonth.IsClosed) return (false, "This month is closed.");

        var header = new byte[12];
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = await content.ReadAsync(header.AsMemory(bytesRead));
            if (read == 0) break;
            bytesRead += read;
        }
        var (extension, verifiedType) = DetectImage(header.AsSpan(0, bytesRead));
        if (extension is null) return (false, "Only JPEG, PNG, or WebP receipt images are accepted.");
        if (!string.Equals(contentType, verifiedType, StringComparison.OrdinalIgnoreCase))
            return (false, "Image content type does not match the uploaded file.");
        if (content.CanSeek) content.Position = 0;
        else
        {
            var remainder = new MemoryStream();
            remainder.Write(header, 0, bytesRead);
            await content.CopyToAsync(remainder);
            remainder.Position = 0;
            content = remainder;
        }

        Directory.CreateDirectory(_storagePath);
        var newName = $"{Guid.NewGuid():N}{extension}";
        var newPath = Path.Combine(_storagePath, newName);
        await using (var target = new FileStream(newPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await content.CopyToAsync(target);

        var oldName = bazar.ReceiptFileName;
        bazar.ReceiptFileName = newName;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            File.Delete(newPath);
            throw;
        }

        DeleteStoredFile(oldName);
        return (true, null);
    }

    public async Task<(Stream? Content, string? ContentType)> GetAsync(int bazarId)
    {
        var fileName = await _db.Bazars.AsNoTracking().Where(x => x.Id == bazarId)
            .Select(x => x.ReceiptFileName).FirstOrDefaultAsync();
        if (fileName is null) return (null, null);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        if (contentType is null) return (null, null);
        var path = Path.Combine(_storagePath, Path.GetFileName(fileName));
        if (!File.Exists(path)) return (null, null);
        return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), contentType);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int bazarId)
    {
        var bazar = await _db.Bazars.Include(x => x.MessMonth).FirstOrDefaultAsync(x => x.Id == bazarId);
        if (bazar is null) return (false, "Bazar entry not found.");
        if (bazar.MessMonth.IsClosed) return (false, "This month is closed.");
        if (bazar.ReceiptFileName is null) return (false, "This bazar entry has no receipt.");
        var fileName = bazar.ReceiptFileName;
        bazar.ReceiptFileName = null;
        await _db.SaveChangesAsync();
        DeleteStoredFile(fileName);
        return (true, null);
    }

    public void DeleteStoredFile(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var path = Path.Combine(_storagePath, Path.GetFileName(name));
        if (File.Exists(path)) File.Delete(path);
    }

    private static (string? Extension, string? ContentType) DetectImage(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return (".jpg", "image/jpeg");
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (".png", "image/png");
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");
        return (null, null);
    }
}
