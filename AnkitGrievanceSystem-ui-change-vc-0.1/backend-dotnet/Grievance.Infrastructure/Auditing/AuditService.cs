using System.Text.Json;

namespace Grievance.Infrastructure.Auditing;

public sealed class AuditService(IDb db)
{
    public void Write(HttpContext context, string action, string entityType, string? entityId = null, string outcome = "SUCCESS", object? oldValue = null, object? newValue = null)
    {
        Actor? actor = context.Items.TryGetValue(typeof(Actor), out var value) ? value as Actor : null;
        db.Execute(
            "INSERT INTO audit_logs (id,internal_user_id,public_user_id,action,entity_type,entity_id,old_value_json,new_value_json,ip_address,user_agent,outcome,correlation_id) VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
            Ids.New("AUD"), actor?.IsInternal == true ? actor.Sub : null, actor?.IsPublic == true ? actor.Sub : null,
            action, entityType, entityId,
            oldValue is null ? null : JsonSerializer.Serialize(oldValue), newValue is null ? null : JsonSerializer.Serialize(newValue),
            context.Connection.RemoteIpAddress?.ToString(), context.Request.Headers.UserAgent.ToString(), outcome, context.TraceIdentifier);
    }
}
