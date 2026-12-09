using System.Globalization;

namespace Grievance.Persistence.Database;

public sealed class DatabaseCaseSeeder(IDb db, DatabaseSeeder seeder)
{
    private static readonly string[] Statuses = ["OPEN", "ASSIGNED", "IN_PROGRESS", "MORE_INFO_REQUIRED", "TRANSFERRED", "ESCALATED", "RESOLVED", "UNDER_REVIEW", "CLOSED", "REOPENED", "REJECTED"];
    private static readonly string[] Subjects =
    [
        "Road surface requires urgent repair", "Water supply interruption reported", "Street light remains non-functional",
        "Drainage blockage causing waterlogging", "Delay in land record correction", "Hospital service complaint",
        "Scholarship application remains pending", "Pension payment has not been credited", "Repeated electricity outage",
        "Public safety concern near residential area"
    ];

    public object Seed(int count = 1000)
    {
        seeder.Seed();
        var jurisdictions = db.All("SELECT id FROM jurisdiction_units WHERE unit_type='DISTRICT' AND is_active=1 ORDER BY id").Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToArray();
        var categories = db.All("SELECT id FROM categories WHERE is_active=1 ORDER BY id").Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToArray();
        var priorities = db.All("SELECT id,sla_hours FROM priorities WHERE is_active=1 ORDER BY sort_order").ToArray();
        var users = db.All("SELECT id,designation_id,jurisdiction_id FROM users WHERE is_active=1 AND id<>'USR_ADMIN' ORDER BY id").ToArray();
        if (jurisdictions.Length == 0 || categories.Length == 0 || priorities.Length == 0) throw new InvalidOperationException("Seed master data is incomplete.");

        var inserted = 0;
        db.Transaction((connection, transaction) =>
        {
            for (var index = 1; index <= count; index++)
            {
                var id = $"GRV_CASE_SEED_{index:D5}";
                if (db.One(connection, transaction, "SELECT id FROM grievances WHERE id=?", id) is not null) continue;
                var jurisdiction = jurisdictions[index % jurisdictions.Length];
                var category = categories[index % categories.Length];
                var priority = priorities[index % priorities.Length];
                var status = Statuses[index % Statuses.Length];
                var user = users.Length == 0 ? null : users[index % users.Length];
                var assigned = status is not ("OPEN" or "REJECTED") && user is not null;
                var assignee = assigned ? user!["id"] : null;
                var designation = assigned ? user!["designation_id"] : null;
                var created = DateTimeOffset.UtcNow.AddHours(-index * 2);
                var slaDue = created.AddHours(Convert.ToInt32(priority["sla_hours"], CultureInfo.InvariantCulture));
                var resolved = status is "RESOLVED" or "UNDER_REVIEW" or "CLOSED" ? created.AddHours(12).ToString("O", CultureInfo.InvariantCulture) : null;
                var closed = status == "CLOSED" ? created.AddHours(18).ToString("O", CultureInfo.InvariantCulture) : null;
                db.Execute(connection, transaction,
                    "INSERT INTO grievances (id,reference_no,organization_id,public_user_id,requester_name,requester_mobile,requester_email,requester_address,jurisdiction_id,category_id,priority_id,title,description,status,current_assignee_id,current_designation_id,sla_due_at,sla_breached_at,escalation_level,resolved_at,closed_at,created_at,updated_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                    id, $"UPGR-SEED-{index:D6}", "ORG_UP", "PUB_DEMO", $"Seed Citizen {index:D4}", $"98{index % 100000000:D8}", "citizen@example.com", "Uttar Pradesh", jurisdiction, category, priority["id"], Subjects[index % Subjects.Length], $"Synthetic grievance record {index} created by the .NET db:case_seed command for development load testing.", status, assignee, designation, slaDue.ToString("O", CultureInfo.InvariantCulture), slaDue < DateTimeOffset.UtcNow ? DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) : null, status == "ESCALATED" ? 1 : 0, resolved, closed, created.ToString("O", CultureInfo.InvariantCulture), created.ToString("O", CultureInfo.InvariantCulture));
                db.Execute(connection, transaction,
                    "INSERT INTO grievance_history (id,grievance_id,event_type,new_status,new_assignee_id,new_jurisdiction_id,new_category_id,internal_message,public_message,is_public_visible,actor_public_user_id,created_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                    $"HIST_CASE_SEED_{index:D5}", id, "CASE_CREATED", status, assignee, jurisdiction, category, "Synthetic development grievance created.", "Complaint submitted successfully.", 1, "PUB_DEMO", created.ToString("O", CultureInfo.InvariantCulture));
                inserted++;
            }
        });
        return new { requested = count, inserted, total = db.Long("SELECT COUNT(*) FROM grievances") };
    }
}
