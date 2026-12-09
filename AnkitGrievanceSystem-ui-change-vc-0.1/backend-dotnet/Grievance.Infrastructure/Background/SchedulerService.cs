using Cronos;
using Grievance.Persistence.Database;

namespace Grievance.Infrastructure.Background;

public sealed class SchedulerService(
    AppOptions options,
    EscalationService escalation,
    LegalCaseService legalCases,
    ReportScheduleService reportSchedules,
    ComplianceManagementService compliance,
    INotificationService notifications,
    IDb db,
    ILogger<SchedulerService> logger) : BackgroundService
{
    private readonly CronExpression _escalationCron = CronExpression.Parse(options.AutoEscalationCron);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextEscalation = _escalationCron.GetNextOccurrence(DateTimeOffset.UtcNow, TimeZoneInfo.Utc);
        var nextNotifications = DateTimeOffset.UtcNow.AddMinutes(1);
        var nextCompliance = DateTimeOffset.UtcNow.AddMinutes(5);
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            try
            {
                if (nextEscalation is not null && now >= nextEscalation)
                {
                    var result = escalation.RunAutomaticEscalation();
                    logger.LogInformation("Automatic escalation job completed: {@Result}", result);
                    nextEscalation = _escalationCron.GetNextOccurrence(now.AddSeconds(1), TimeZoneInfo.Utc);
                }
                if (now >= nextNotifications)
                {
                    var result = await notifications.ProcessOutboxAsync(cancellationToken: stoppingToken);
                    logger.LogDebug("Notification outbox processed: {@Result}", result);
                    nextNotifications = now.AddMinutes(1);
                }
                if (now >= nextCompliance)
                {
                    var hearingReminders = await legalCases.ProcessHearingRemindersAsync(stoppingToken);
                    logger.LogDebug("Hearing reminder processing completed: {@Result}", hearingReminders);
                    var scheduledReports = await reportSchedules.ProcessDueSchedulesAsync(stoppingToken);
                    logger.LogDebug("Scheduled report processing completed: {@Result}", scheduledReports);
                    if (OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement))
                    {
                        var result = compliance.ProcessScheduledWork();
                        logger.LogInformation("Compliance processing completed: {@Result}", result);
                    }
                    else
                    {
                        logger.LogDebug("Compliance processing skipped because the optional module is disabled.");
                    }
                    nextCompliance = now.AddMinutes(5);
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scheduled job failed.");
            }
            var next = new[] { nextEscalation ?? now.AddMinutes(5), nextNotifications, nextCompliance }.Min();
            var delay = next - DateTimeOffset.UtcNow;
            if (delay < TimeSpan.FromSeconds(1)) delay = TimeSpan.FromSeconds(1);
            await Task.Delay(delay, stoppingToken);
        }
    }
}
