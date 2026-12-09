using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Grievance.Persistence.Database;

namespace Grievance.Infrastructure.Notifications;

public sealed class NotificationService(IDb db, AppOptions options, IHttpClientFactory httpClientFactory) : INotificationService
{
    public string Enqueue(NotificationInput input)
    {
        if ((input.InternalUserId is null) == (input.PublicUserId is null))
            throw new InvalidOperationException("A notification must have exactly one recipient.");

        if (!OptionalModuleEnabledForEvent(input.EventCode))
            return string.Empty;

        var organizationId = ResolveOrganizationId(input);
        var id = EnqueueSingle(input, organizationId);
        if (input.Channel == "IN_APP" && !string.IsNullOrWhiteSpace(organizationId))
        {
            var extraChannels = db.All(
                "SELECT DISTINCT channel FROM notification_templates WHERE organization_id=? AND event_code=? AND channel IN ('EMAIL','SMS') AND is_active=1",
                organizationId, input.EventCode);
            foreach (var row in extraChannels)
            {
                var channel = Convert.ToString(row["channel"], CultureInfo.InvariantCulture);
                if (!string.IsNullOrWhiteSpace(channel))
                    EnqueueSingle(input with { Channel = channel }, organizationId);
            }
        }
        return id;
    }

    private string EnqueueSingle(NotificationInput input, string? organizationId)
    {
        var title = input.Title;
        var message = input.Message;
        if (!string.IsNullOrWhiteSpace(organizationId))
        {
            var template = db.One(
                "SELECT title_template AS titleTemplate,body_template AS bodyTemplate FROM notification_templates WHERE organization_id=? AND event_code=? AND channel=? AND is_active=1",
                organizationId, input.EventCode, input.Channel);
            if (template is not null)
            {
                var values = BuildTemplateValues(input);
                title = Render(Convert.ToString(template["titleTemplate"], CultureInfo.InvariantCulture) ?? title, values);
                message = Render(Convert.ToString(template["bodyTemplate"], CultureInfo.InvariantCulture) ?? message, values);
            }
        }

        var id = Ids.New("NOT");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO notifications (id,recipient_internal_user_id,recipient_public_user_id,grievance_id,event_code,title,message,channel,delivery_status) VALUES (?,?,?,?,?,?,?,?,?)",
                id, input.InternalUserId, input.PublicUserId, input.GrievanceId, input.EventCode, title, message, input.Channel, "PENDING");
            db.Execute(connection, transaction, "INSERT INTO notification_outbox (id,notification_id) VALUES (?,?)", Ids.New("OUT"), id);
        });
        return id;
    }

    public async Task<bool> DispatchDirectAsync(string channel, string destination, string eventCode, string title, string message, string? referenceId = null, CancellationToken cancellationToken = default)
    {
        var normalized = channel.Trim().ToUpperInvariant();
        var url = normalized switch
        {
            "EMAIL" => options.EmailWebhookUrl,
            "SMS" => options.SmsWebhookUrl,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(destination))
            return false;

        var token = normalized == "EMAIL" ? options.EmailWebhookToken : options.SmsWebhookToken;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.NotificationTimeoutMs);
        var client = httpClientFactory.CreateClient(nameof(NotificationService));
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new
            {
                notificationId = referenceId ?? Ids.New("DIR"),
                eventCode,
                to = destination,
                title,
                message
            })
        };
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, timeout.Token);
        return response.IsSuccessStatusCode;
    }

    public bool RecordDeliveryReceipt(string notificationId, string status, string? externalRef, string? failedReason)
    {
        var existing = db.One("SELECT id,delivery_status FROM notifications WHERE id=?", notificationId);
        if (existing is null) return false;

        var normalized = status.Trim().ToUpperInvariant();
        if (normalized == "DELIVERED")
        {
            db.Execute(
                "UPDATE notifications SET delivery_status=CASE WHEN delivery_status='READ' THEN 'READ' ELSE 'SENT' END,delivered_at=COALESCE(delivered_at,CURRENT_TIMESTAMP),sent_at=COALESCE(sent_at,CURRENT_TIMESTAMP),external_ref=COALESCE(?,external_ref),failed_reason=NULL WHERE id=?",
                externalRef, notificationId);
            return true;
        }
        if (normalized == "FAILED")
        {
            db.Execute(
                "UPDATE notifications SET delivery_status='FAILED',external_ref=COALESCE(?,external_ref),failed_reason=? WHERE id=?",
                externalRef, failedReason ?? "Delivery failed at provider.", notificationId);
            return true;
        }
        if (normalized == "SENT")
        {
            db.Execute(
                "UPDATE notifications SET delivery_status=CASE WHEN delivery_status='READ' THEN 'READ' ELSE 'SENT' END,sent_at=COALESCE(sent_at,CURRENT_TIMESTAMP),external_ref=COALESCE(?,external_ref) WHERE id=?",
                externalRef, notificationId);
            return true;
        }
        return false;
    }

    private bool OptionalModuleEnabledForEvent(string eventCode)
    {
        if (eventCode.StartsWith("LEGAL_", StringComparison.OrdinalIgnoreCase))
            return OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement);
        if (eventCode.StartsWith("COMPLIANCE_", StringComparison.OrdinalIgnoreCase))
            return OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement);
        return true;
    }

    private string? ResolveOrganizationId(NotificationInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.GrievanceId))
        {
            var fromGrievance = Convert.ToString(db.Scalar("SELECT organization_id FROM grievances WHERE id=?", input.GrievanceId), CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(fromGrievance)) return fromGrievance;
            var fromLegalCase = Convert.ToString(db.Scalar("SELECT organization_id FROM legal_cases WHERE id=?", input.GrievanceId), CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(fromLegalCase)) return fromLegalCase;
        }
        if (!string.IsNullOrWhiteSpace(input.InternalUserId))
            return Convert.ToString(db.Scalar("SELECT organization_id FROM users WHERE id=?", input.InternalUserId), CultureInfo.InvariantCulture);
        return null;
    }

    private Dictionary<string, string> BuildTemplateValues(NotificationInput input)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(input.GrievanceId))
        {
            var grievance = db.One(
                """
                SELECT g.reference_no AS referenceNo,g.title,g.status,g.requester_name AS requesterName,
                       c.name AS category,p.name AS priority,j.name AS jurisdictionName
                FROM grievances g LEFT JOIN categories c ON c.id=g.category_id
                LEFT JOIN priorities p ON p.id=g.priority_id
                LEFT JOIN jurisdiction_units j ON j.id=g.jurisdiction_id
                WHERE g.id=?
                """, input.GrievanceId);
            if (grievance is not null)
                foreach (var pair in grievance)
                    if (pair.Value is not null)
                        values[pair.Key] = Convert.ToString(pair.Value, CultureInfo.InvariantCulture) ?? string.Empty;

            var legalCase = db.One("SELECT id,case_number AS caseNumber,title AS caseTitle FROM legal_cases WHERE id=? OR grievance_id=? ORDER BY CASE WHEN id=? THEN 0 ELSE 1 END,created_at DESC LIMIT 1",
                input.GrievanceId, input.GrievanceId, input.GrievanceId);
            if (legalCase is not null)
            {
                if (legalCase["caseNumber"] is not null) values["case.number"] = Convert.ToString(legalCase["caseNumber"], CultureInfo.InvariantCulture) ?? string.Empty;
                if (legalCase["caseTitle"] is not null) values["case.title"] = Convert.ToString(legalCase["caseTitle"], CultureInfo.InvariantCulture) ?? string.Empty;
                var hearing = db.One("SELECT title,scheduled_at AS scheduledAt,venue FROM case_hearings WHERE legal_case_id=? AND status IN ('SCHEDULED','ADJOURNED') ORDER BY scheduled_at LIMIT 1", legalCase["id"]);
                if (hearing is not null)
                {
                    if (hearing["title"] is not null) values["hearing.title"] = Convert.ToString(hearing["title"], CultureInfo.InvariantCulture) ?? string.Empty;
                    if (hearing["scheduledAt"] is not null) values["hearing.dateTime"] = Convert.ToString(hearing["scheduledAt"], CultureInfo.InvariantCulture) ?? string.Empty;
                    if (hearing["venue"] is not null) values["hearing.venue"] = Convert.ToString(hearing["venue"], CultureInfo.InvariantCulture) ?? string.Empty;
                }
            }
        }

        var recipientName = input.InternalUserId is not null
            ? db.Scalar("SELECT full_name FROM users WHERE id=?", input.InternalUserId)
            : input.PublicUserId is not null ? db.Scalar("SELECT full_name FROM public_users WHERE id=?", input.PublicUserId) : null;
        if (recipientName is not null)
        {
            values["recipient.name"] = Convert.ToString(recipientName, CultureInfo.InvariantCulture) ?? string.Empty;
            values["recipientName"] = values["recipient.name"];
        }
        return values;
    }

    private static string Render(string template, IReadOnlyDictionary<string, string> values)
    {
        foreach (var item in values)
            template = template.Replace("{{" + item.Key + "}}", item.Value, StringComparison.OrdinalIgnoreCase);
        return template;
    }

    public async Task<object> ProcessOutboxAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        var lease = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var rows = db.Transaction((connection, transaction) =>
        {
            var candidates = db.All(connection, transaction,
                """
                SELECT id FROM notification_outbox
                WHERE processed_at IS NULL
                  AND julianday(available_at)<=julianday('now')
                  AND (locked_at IS NULL OR julianday(locked_at)<julianday('now','-5 minutes'))
                ORDER BY created_at LIMIT ?
                """, limit);
            foreach (var candidate in candidates)
                db.Execute(connection, transaction,
                    "UPDATE notification_outbox SET locked_at=? WHERE id=? AND processed_at IS NULL AND (locked_at IS NULL OR julianday(locked_at)<julianday('now','-5 minutes'))",
                    lease, candidate["id"]);
            return db.All(connection, transaction,
                """
                SELECT o.id AS outbox_id,o.attempts,n.* FROM notification_outbox o
                JOIN notifications n ON n.id=o.notification_id
                WHERE o.locked_at=? AND o.processed_at IS NULL
                ORDER BY o.created_at
                """, lease);
        });
        var sent = 0; var failed = 0; var retried = 0; var skipped = 0;
        foreach (var row in rows)
        {
            var eventCode = Convert.ToString(row["event_code"], CultureInfo.InvariantCulture) ?? string.Empty;
            if (!OptionalModuleEnabledForEvent(eventCode))
            {
                const string reason = "Suppressed because optional module is disabled.";
                db.Transaction((connection, transaction) =>
                {
                    db.Execute(connection, transaction, "UPDATE notifications SET delivery_status='FAILED',failed_reason=? WHERE id=?", reason, row["id"]);
                    db.Execute(connection, transaction, "UPDATE notification_outbox SET processed_at=CURRENT_TIMESTAMP,last_error=?,locked_at=NULL WHERE id=?", reason, row["outbox_id"]);
                });
                skipped++;
                continue;
            }

            try
            {
                await DeliverAsync(row, cancellationToken);
                db.Transaction((connection, transaction) =>
                {
                    db.Execute(connection, transaction, "UPDATE notifications SET delivery_status='SENT',sent_at=CURRENT_TIMESTAMP,failed_reason=NULL WHERE id=?", row["id"]);
                    db.Execute(connection, transaction, "UPDATE notification_outbox SET processed_at=CURRENT_TIMESTAMP,attempts=attempts+1,last_error=NULL,locked_at=NULL WHERE id=?", row["outbox_id"]);
                });
                sent++;
            }
            catch (Exception exception)
            {
                var attempts = Convert.ToInt32(row["attempts"] ?? 0, CultureInfo.InvariantCulture) + 1;
                var permanent = exception is PermanentDeliveryException || attempts >= options.NotificationMaxAttempts;
                var message = exception.Message.Length > 1000 ? exception.Message[..1000] : exception.Message;
                db.Transaction((connection, transaction) =>
                {
                    db.Execute(connection, transaction, "UPDATE notifications SET delivery_status=?,failed_reason=? WHERE id=?", permanent ? "FAILED" : "PENDING", message, row["id"]);
                    db.Execute(connection, transaction, "UPDATE notification_outbox SET attempts=?,last_error=?,available_at=datetime('now','+5 minutes'),processed_at=?,locked_at=NULL WHERE id=?",
                        attempts, message, permanent ? DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) : null, row["outbox_id"]);
                });
                if (permanent) failed++; else retried++;
            }
        }
        return new { processed = rows.Count, sent, failed, retried, skipped };
    }

    private async Task DeliverAsync(Dictionary<string, object?> row, CancellationToken cancellationToken)
    {
        var channel = Convert.ToString(row["channel"], CultureInfo.InvariantCulture)!;
        if (channel == "IN_APP") return;
        var url = channel == "EMAIL" ? options.EmailWebhookUrl : options.SmsWebhookUrl;
        var token = channel == "EMAIL" ? options.EmailWebhookToken : options.SmsWebhookToken;
        if (string.IsNullOrWhiteSpace(url)) throw new PermanentDeliveryException($"{channel} delivery webhook is not configured.");
        var idField = row["recipient_internal_user_id"] is not null ? "recipient_internal_user_id" : "recipient_public_user_id";
        var recipientId = Convert.ToString(row[idField], CultureInfo.InvariantCulture)!;
        var destination = channel == "EMAIL"
            ? Convert.ToString(db.Scalar(row["recipient_internal_user_id"] is not null ? "SELECT email FROM users WHERE id=?" : "SELECT email FROM public_users WHERE id=?", recipientId), CultureInfo.InvariantCulture)
            : Convert.ToString(db.Scalar(row["recipient_internal_user_id"] is not null ? "SELECT phone FROM users WHERE id=?" : "SELECT mobile FROM public_users WHERE id=?", recipientId), CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(destination)) throw new PermanentDeliveryException(channel == "EMAIL" ? "Recipient has no email address." : "Recipient has no mobile number.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.NotificationTimeoutMs);
        var client = httpClientFactory.CreateClient(nameof(NotificationService));
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new
            {
                notificationId = row["id"],
                eventCode = row["event_code"],
                to = destination,
                title = row["title"],
                message = row["message"],
                grievanceId = row["grievance_id"]
            })
        };
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.SendAsync(request, timeout.Token);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"{channel} provider returned HTTP {(int)response.StatusCode}.");
    }

    private sealed class PermanentDeliveryException(string message) : Exception(message);
}
