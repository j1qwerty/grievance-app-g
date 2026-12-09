
namespace Grievance.Domain.Workflows;

public static class WorkflowService
{
    private static readonly IReadOnlyDictionary<string, string[]> Transitions = new Dictionary<string, string[]>
    {
        ["OPEN"] = ["ASSIGNED", "REJECTED", "TRANSFERRED"],
        ["ASSIGNED"] = ["IN_PROGRESS", "MORE_INFO_REQUIRED", "TRANSFERRED", "ESCALATED", "REJECTED"],
        ["IN_PROGRESS"] = ["MORE_INFO_REQUIRED", "TRANSFERRED", "ESCALATED", "RESOLVED", "UNDER_REVIEW"],
        ["MORE_INFO_REQUIRED"] = ["IN_PROGRESS", "TRANSFERRED", "ESCALATED", "REJECTED"],
        ["TRANSFERRED"] = ["ASSIGNED", "IN_PROGRESS", "ESCALATED"],
        ["ESCALATED"] = ["IN_PROGRESS", "MORE_INFO_REQUIRED", "TRANSFERRED", "RESOLVED", "UNDER_REVIEW"],
        ["RESOLVED"] = ["UNDER_REVIEW", "CLOSED", "REOPENED"],
        ["UNDER_REVIEW"] = ["RESOLVED", "CLOSED", "REOPENED"],
        ["CLOSED"] = ["REOPENED"],
        ["REOPENED"] = ["ASSIGNED", "IN_PROGRESS", "TRANSFERRED", "ESCALATED"],
        ["REJECTED"] = ["REOPENED"]
    };

    public static void AssertTransition(string from, string to)
    {
        if (!Transitions.TryGetValue(from, out var allowed) || !allowed.Contains(to, StringComparer.Ordinal))
            throw AppException.Conflict($"Status cannot move from {from} to {to}.");
    }
}
