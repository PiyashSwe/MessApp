namespace MessApp.Application.Notifications;

public interface IPushNotificationService
{
    Task RegisterDeviceAsync(int memberId, string token, string platform);
    Task RemoveDeviceAsync(int memberId, string token);
    Task NotifyMemberAsync(int memberId, string title, string body);
}
