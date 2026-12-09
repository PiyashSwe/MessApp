using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using MessApp.Application.Notifications;
using MessApp.Domain.Entities;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MessApp.Infrastructure.Notifications;

public sealed class PushNotificationService : IPushNotificationService
{
    private static readonly object FirebaseLock = new();
    private static FirebaseApp? _firebaseApp;
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PushNotificationService> _logger;

    public PushNotificationService(AppDbContext db, IConfiguration configuration, ILogger<PushNotificationService> logger)
    {
        _db = db;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task RegisterDeviceAsync(int memberId, string token, string platform)
    {
        var existing = await _db.DevicePushTokens.FirstOrDefaultAsync(x => x.Token == token);
        if (existing is null)
        {
            _db.DevicePushTokens.Add(new DevicePushToken
            {
                MemberId = memberId, Token = token, Platform = platform.ToLowerInvariant(), UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.MemberId = memberId;
            existing.Platform = platform.ToLowerInvariant();
            existing.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }

    public async Task RemoveDeviceAsync(int memberId, string token)
    {
        var device = await _db.DevicePushTokens.FirstOrDefaultAsync(x => x.MemberId == memberId && x.Token == token);
        if (device is null) return;
        _db.DevicePushTokens.Remove(device);
        await _db.SaveChangesAsync();
    }

    public async Task NotifyMemberAsync(int memberId, string title, string body)
    {
        var firebase = GetFirebaseApp();
        if (firebase is null)
        {
            _logger.LogInformation("Push notification skipped because Firebase is not configured.");
            return;
        }

        var tokens = await _db.DevicePushTokens.AsNoTracking().Where(x => x.MemberId == memberId)
            .Select(x => x.Token).ToListAsync();
        foreach (var token in tokens)
        {
            try
            {
#pragma warning disable CS0618 // FCM registration tokens remain supported for mobile clients.
                await FirebaseMessaging.GetMessaging(firebase).SendAsync(new Message
                {
                    Token = token,
                    Notification = new Notification { Title = title, Body = body }
                });
#pragma warning restore CS0618
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not send push notification to a registered device.");
            }
        }
    }

    private FirebaseApp? GetFirebaseApp()
    {
        var credentialPath = _configuration["Firebase:ServiceAccountPath"];
        var projectId = _configuration["Firebase:ProjectId"];
        if (string.IsNullOrWhiteSpace(credentialPath) || string.IsNullOrWhiteSpace(projectId)
            || !File.Exists(credentialPath)) return null;

        lock (FirebaseLock)
        {
            if (_firebaseApp is not null) return _firebaseApp;
            _firebaseApp = FirebaseApp.Create(new AppOptions
            {
                Credential = CredentialFactory.FromFile(credentialPath, "service_account"),
                ProjectId = projectId
            });
            return _firebaseApp;
        }
    }
}
