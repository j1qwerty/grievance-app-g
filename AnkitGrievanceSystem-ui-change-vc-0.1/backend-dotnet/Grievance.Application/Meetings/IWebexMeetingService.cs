namespace Grievance.Application.Meetings;

public sealed record WebexMeetingResult(string MeetingId, string? MeetingNumber, string MeetingLink, string? Password);

public interface IWebexMeetingService
{
    bool IsConfigured { get; }

    Task<WebexMeetingResult> CreateAsync(
        string title,
        string agenda,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        string meetingId,
        string title,
        string agenda,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken = default);
}
