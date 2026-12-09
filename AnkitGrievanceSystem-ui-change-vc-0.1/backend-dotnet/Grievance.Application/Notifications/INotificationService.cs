namespace Grievance.Application.Notifications;

public sealed record NotificationInput(string? InternalUserId, string? PublicUserId, string? GrievanceId, string EventCode, string Title, string Message, string Channel = "IN_APP");

public interface INotificationService
{
    string Enqueue(NotificationInput input);
    Task<bool> DispatchDirectAsync(string channel, string destination, string eventCode, string title, string message, string? referenceId = null, CancellationToken cancellationToken = default);
    bool RecordDeliveryReceipt(string notificationId, string status, string? externalRef, string? failedReason);
    Task<object> ProcessOutboxAsync(int limit = 100, CancellationToken cancellationToken = default);
}
