
namespace Grievance.Api.Endpoints;

public static class LookupDashboardEndpoints
{
    public static void MapLookupDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var lookups = app.MapGroup("/api/v1/lookups").WithTags("Lookups");
        lookups.MapGet("/public", PublicLookups);
        lookups.MapGet("/internal", InternalLookups);

        var system = app.MapGroup("/api/v1/system").WithTags("System");
        system.MapGet("/modules", ModuleFlags);

        var dashboard = app.MapGroup("/api/v1/dashboard").WithTags("Dashboard");
        dashboard.MapGet("/internal", InternalDashboard);
        dashboard.MapGet("/public", PublicDashboard);

        var notifications = app.MapGroup("/api/v1/notifications").WithTags("Notifications");
        notifications.MapGet("/", NotificationList);
        notifications.MapGet("/unread-count", UnreadCount);
        notifications.MapPatch("/{id}/read", ReadNotification);
        notifications.MapPatch("/read-all", ReadAll);

        var profile = app.MapGroup("/api/v1/profile").WithTags("Profile");
        profile.MapPut("/", UpdateProfile);
        profile.MapPut("/password", ChangePassword);

        app.MapPost("/api/v1/webhooks/notifications/delivery", NotificationDeliveryWebhook).WithTags("Notifications");
    }

    private static IResult ModuleFlags(HttpContext context, AuthService auth, IDb db)
    {
        auth.RequireInternal(context);
        return ApiResults.Ok(new
        {
            legalManagement = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement),
            complianceManagement = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement)
        });
    }

    private sealed record PublicLookupPayload(
        IReadOnlyList<Dictionary<string, object?>> Jurisdictions,
        IReadOnlyList<Dictionary<string, object?>> Categories,
        IReadOnlyList<Dictionary<string, object?>> Priorities);

    private static async Task<IResult> PublicLookups(IDb db, ICacheService cache, CancellationToken cancellationToken)
    {
        var payload = await cache.GetOrCreateAsync(
            "lookups:public:v1",
            _ => Task.FromResult(new PublicLookupPayload(
                db.All("SELECT id,code,name,unit_type AS unitType,parent_id AS parentId FROM jurisdiction_units WHERE is_active=1 ORDER BY sort_order,name"),
                db.All("SELECT id,parent_id AS parentId,name,code,level,public_label AS publicLabel FROM categories WHERE is_active=1 ORDER BY level,name"),
                db.All("SELECT id,name,code,sla_hours AS slaHours,warning_hours AS warningHours FROM priorities WHERE is_active=1 ORDER BY sort_order"))),
            TimeSpan.FromMinutes(10),
            cancellationToken);
        return ApiResults.Ok(new { jurisdictions = payload.Jurisdictions, categories = payload.Categories, priorities = payload.Priorities });
    }

    private static IResult InternalLookups(HttpContext context, AuthService auth, IDb db, AdminPolicy policy)
    {
        var actor = auth.RequireInternal(context);
        var admin = policy.Load(actor.Sub);
        var organizationWhere = admin.IsProtected ? "1=1" : "organization_id=?";
        object?[] organizationValues = admin.IsProtected ? [] : [admin.OrganizationId];
        var organizations = admin.IsProtected
            ? db.All("SELECT id,name,code FROM organizations WHERE is_active=1 ORDER BY name")
            : db.All("SELECT id,name,code FROM organizations WHERE id=? AND is_active=1", admin.OrganizationId);
        var jurisdictions = db.All($"SELECT id,parent_id AS parentId,code,name,unit_type AS unitType FROM jurisdiction_units WHERE is_active=1 AND {organizationWhere} ORDER BY sort_order,name", organizationValues);
        var categories = db.All($"SELECT id,parent_id AS parentId,name,code,level FROM categories WHERE is_active=1 AND {organizationWhere} ORDER BY level,name", organizationValues);
        var priorities = db.All($"SELECT id,name,code,sla_hours AS slaHours,warning_hours AS warningHours FROM priorities WHERE is_active=1 AND {organizationWhere} ORDER BY sort_order", organizationValues);

        var designationRows = admin.IsProtected
            ? db.All("SELECT d.id,d.name,d.code,d.rank_level AS rankLevel,d.manager_designation_id AS managerDesignationId,d.scope_type AS scopeType,m.rank_level AS managerRankLevel FROM designations d LEFT JOIN designations m ON m.id=d.manager_designation_id WHERE d.is_active=1 ORDER BY d.rank_level DESC")
            : db.All("SELECT d.id,d.name,d.code,d.rank_level AS rankLevel,d.manager_designation_id AS managerDesignationId,d.scope_type AS scopeType,m.rank_level AS managerRankLevel FROM designations d LEFT JOIN designations m ON m.id=d.manager_designation_id WHERE d.is_active=1 AND d.organization_id=? AND d.rank_level<=? ORDER BY d.rank_level DESC", admin.OrganizationId, admin.RankLevel);
        var designations = designationRows.Select(row =>
        {
            var item = new Dictionary<string, object?>(row, StringComparer.Ordinal);
            var managerRank = item.Remove("managerRankLevel", out var rankValue) && rankValue is not null ? Convert.ToInt32(rankValue, CultureInfo.InvariantCulture) : (int?)null;
            if (!admin.IsProtected && managerRank is not null && managerRank > admin.RankLevel) item["managerDesignationId"] = null;
            return item;
        }).ToList();

        var roleRows = db.All($"SELECT id,organization_id,code,name,is_protected,is_active FROM roles WHERE is_active=1 AND {organizationWhere} ORDER BY name", organizationValues);
        var roles = roleRows.Where(row => policy.CanManageRole(admin, row)).Select(row => new Dictionary<string, object?>
        {
            ["id"] = row["id"],
            ["name"] = row["name"],
            ["code"] = row["code"]
        }).ToList();
        var statuses = new[] { "OPEN", "ASSIGNED", "IN_PROGRESS", "MORE_INFO_REQUIRED", "TRANSFERRED", "ESCALATED", "RESOLVED", "UNDER_REVIEW", "CLOSED", "REOPENED", "REJECTED" };
        return ApiResults.Ok(new { organizations, jurisdictions, designations, categories, priorities, roles, statuses });
    }

    private sealed record QueryScope(string Where, object?[] Values);

    private static QueryScope GrievanceScope(Actor actor)
    {
        var where = new List<string>();
        var values = new List<object?>();
        if (!actor.IsProtected)
        {
            if (actor.OrganizationId is null) where.Add("0=1");
            else { where.Add("g.organization_id=?"); values.Add(actor.OrganizationId); }
        }

        if (actor.Has("CASE_VIEW_STATE"))
        {
            // State-level access is still constrained to the actor's organisation unless protected.
        }
        else if (actor.Has("CASE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            where.Add("g.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("CASE_VIEW_ASSIGNED"))
        {
            where.Add("g.current_assignee_id=?");
            values.Add(actor.Sub);
        }
        else
        {
            where.Add("0=1");
        }
        return new QueryScope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static QueryScope LegalCaseScope(Actor actor, bool legalManagementEnabled, string alias = "lc")
    {
        var where = new List<string>();
        var values = new List<object?>();
        if (!actor.IsProtected)
        {
            if (actor.OrganizationId is null) where.Add("0=1");
            else { where.Add($"{alias}.organization_id=?"); values.Add(actor.OrganizationId); }
        }
        if (actor.Has("CASEMGMT_VIEW_STATE") || (legalManagementEnabled && actor.Has("LEGAL_VIEW_STATE")) )
        {
            // State-level access is constrained to the actor's organisation unless protected.
        }
        else if ((actor.Has("CASEMGMT_VIEW_JURISDICTION") || (legalManagementEnabled && actor.Has("LEGAL_VIEW_JURISDICTION"))) && actor.JurisdictionId is not null)
        {
            where.Add($"{alias}.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (legalManagementEnabled && actor.Has("LEGAL_VIEW_ASSIGNED"))
        {
            where.Add($"EXISTS (SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id={alias}.id AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1)");
            values.Add(actor.Sub);
        }
        else if (actor.Has("CASEMGMT_VIEW_ASSIGNED"))
        {
            where.Add($"({alias}.current_assignee_id=? OR {alias}.created_by_internal_user_id=?)");
            values.Add(actor.Sub);
            values.Add(actor.Sub);
        }
        else
        {
            where.Add("0=1");
        }
        return new QueryScope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static QueryScope ComplianceScope(Actor actor)
    {
        var where = new List<string>();
        var values = new List<object?>();
        if (!actor.IsProtected)
        {
            if (actor.OrganizationId is null) where.Add("0=1");
            else { where.Add("o.organization_id=?"); values.Add(actor.OrganizationId); }
        }
        if (actor.Has("COMPLIANCE_VIEW_STATE"))
        {
            // State-level access is constrained to the actor's organisation unless protected.
        }
        else if (actor.Has("COMPLIANCE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            where.Add("o.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("COMPLIANCE_VIEW_ASSIGNED"))
        {
            where.Add("EXISTS (SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id=o.legal_case_id AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1)");
            values.Add(actor.Sub);
        }
        else
        {
            where.Add("0=1");
        }
        return new QueryScope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static List<Dictionary<string, object?>> Trend(IDb db, QueryScope scope, bool monthly)
    {
        var format = monthly ? "%Y-%m" : "%Y-%m-%d";
        var cutoff = monthly ? "date('now','start of month','-11 months')" : "date('now','-6 days')";
        var bucketName = monthly ? "month" : "day";
        var rows = db.All($"""
            WITH scoped AS (SELECT g.* FROM grievances g WHERE {scope.Where}),
            activity AS (
              SELECT strftime('{format}',created_at) AS bucket,COUNT(*) AS created,0 AS resolved,0 AS escalated
              FROM scoped WHERE date(created_at)>={cutoff} GROUP BY strftime('{format}',created_at)
              UNION ALL
              SELECT strftime('{format}',resolved_at) AS bucket,0 AS created,COUNT(*) AS resolved,0 AS escalated
              FROM scoped WHERE resolved_at IS NOT NULL AND date(resolved_at)>={cutoff} GROUP BY strftime('{format}',resolved_at)
              UNION ALL
              SELECT strftime('{format}',h.created_at) AS bucket,0 AS created,0 AS resolved,COUNT(*) AS escalated
              FROM grievance_history h JOIN scoped g ON g.id=h.grievance_id
              WHERE h.event_type LIKE '%ESCALAT%' AND date(h.created_at)>={cutoff} GROUP BY strftime('{format}',h.created_at)
            )
            SELECT bucket,SUM(created) AS created,SUM(resolved) AS resolved,SUM(escalated) AS escalated
            FROM activity WHERE bucket IS NOT NULL GROUP BY bucket ORDER BY bucket
            """, scope.Values);
        return rows.Select(row => new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [bucketName] = row["bucket"],
            ["created"] = row["created"],
            ["resolved"] = row["resolved"],
            ["escalated"] = row["escalated"]
        }).ToList();
    }

    private static IResult InternalDashboard(HttpContext context, AuthService auth, IDb db, AppOptions options)
    {
        var actor = auth.RequireInternalAny(context,
            "CASE_VIEW_ASSIGNED", "CASE_VIEW_JURISDICTION", "CASE_VIEW_STATE",
            "CASEMGMT_VIEW_ASSIGNED", "CASEMGMT_VIEW_JURISDICTION", "CASEMGMT_VIEW_STATE",
            "LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE",
            "COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_VIEW_JURISDICTION", "COMPLIANCE_VIEW_STATE");
        var hasGrievances = actor.Has("CASE_VIEW_ASSIGNED") || actor.Has("CASE_VIEW_JURISDICTION") || actor.Has("CASE_VIEW_STATE");
        var legalManagementEnabled = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement);
        var complianceManagementEnabled = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement);
        var hasCoreCaseManagement = actor.Has("CASEMGMT_VIEW_ASSIGNED") || actor.Has("CASEMGMT_VIEW_JURISDICTION") || actor.Has("CASEMGMT_VIEW_STATE");
        var hasLegalManagementAccess = legalManagementEnabled &&
            (actor.Has("LEGAL_VIEW_ASSIGNED") || actor.Has("LEGAL_VIEW_JURISDICTION") || actor.Has("LEGAL_VIEW_STATE"));
        // Case & Hearing is core; only access supplied solely by the optional adviser module depends on its flag.
        var hasLegalCases = hasCoreCaseManagement || hasLegalManagementAccess;
        var hasHearings = (hasCoreCaseManagement &&
            (actor.Has("HEARING_VIEW") || actor.Has("CASEMGMT_VIEW_ASSIGNED") || actor.Has("CASEMGMT_VIEW_JURISDICTION") || actor.Has("CASEMGMT_VIEW_STATE"))
            || (hasLegalManagementAccess && actor.Has("HEARING_VIEW")));
        var hasCompliance = complianceManagementEnabled &&
            (actor.Has("COMPLIANCE_VIEW_ASSIGNED") || actor.Has("COMPLIANCE_VIEW_JURISDICTION") || actor.Has("COMPLIANCE_VIEW_STATE"));

        var emptyRows = new List<Dictionary<string, object?>>();
        var metrics = new Dictionary<string, object?>();
        var byStatus = emptyRows;
        var byCategory = emptyRows;
        var byPriority = emptyRows;
        var monthlyTrend = emptyRows;
        var weeklyTrend = emptyRows;
        var resolutionTime = emptyRows;
        var jurisdictionPerformance = emptyRows;
        var districtData = emptyRows;
        var officerPerformance = emptyRows;
        var recent = emptyRows;
        var workload = emptyRows;

        if (hasGrievances)
        {
            var scope = GrievanceScope(actor);
            metrics = db.One($"""
                SELECT COUNT(*) AS total,
                  SUM(CASE WHEN g.status='OPEN' THEN 1 ELSE 0 END) AS open,
                  SUM(CASE WHEN g.status='ASSIGNED' THEN 1 ELSE 0 END) AS assigned,
                  SUM(CASE WHEN g.status='IN_PROGRESS' THEN 1 ELSE 0 END) AS inProgress,
                  SUM(CASE WHEN g.status='RESOLVED' THEN 1 ELSE 0 END) AS resolved,
                  SUM(CASE WHEN g.status='CLOSED' THEN 1 ELSE 0 END) AS closed,
                  SUM(CASE WHEN g.status='TRANSFERRED' THEN 1 ELSE 0 END) AS transferred,
                  SUM(CASE WHEN g.escalation_level>0 THEN 1 ELSE 0 END) AS escalated,
                  SUM(CASE WHEN julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS slaBreached,
                  SUM(CASE WHEN julianday(g.sla_due_at)>=julianday('now') AND julianday(g.sla_due_at)<=julianday('now','+' || COALESCE(p.warning_hours,?) || ' hours') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS nearBreach
                FROM grievances g JOIN priorities p ON p.id=g.priority_id WHERE {scope.Where}
                """, new object?[] { options.SlaWarningHours }.Concat(scope.Values).ToArray()) ?? new Dictionary<string, object?>();
            byStatus = db.All($"SELECT g.status AS name,COUNT(*) AS value FROM grievances g WHERE {scope.Where} GROUP BY g.status ORDER BY value DESC", scope.Values);
            byCategory = db.All($"SELECT c.name,COUNT(*) AS value FROM grievances g JOIN categories c ON c.id=g.category_id WHERE {scope.Where} GROUP BY c.id ORDER BY value DESC LIMIT 8", scope.Values);
            byPriority = db.All($"SELECT p.name,COUNT(*) AS value FROM grievances g JOIN priorities p ON p.id=g.priority_id WHERE {scope.Where} GROUP BY p.id,p.name ORDER BY value DESC", scope.Values);
            monthlyTrend = Trend(db, scope, true);
            weeklyTrend = Trend(db, scope, false);
            resolutionTime = db.All($"""
                SELECT name,COUNT(*) AS value FROM (
                  SELECT CASE
                    WHEN julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at)<=3 THEN '0-3 days'
                    WHEN julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at)<=7 THEN '4-7 days'
                    WHEN julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at)<=14 THEN '8-14 days'
                    WHEN julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at)<=30 THEN '15-30 days'
                    ELSE '30+ days' END AS name,
                    julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at) AS resolutionDays
                  FROM grievances g WHERE {scope.Where} AND g.status IN ('RESOLVED','CLOSED') AND COALESCE(g.resolved_at,g.closed_at) IS NOT NULL
                ) AS bucketed
                GROUP BY name ORDER BY MIN(resolutionDays)
                """, scope.Values);
            jurisdictionPerformance = db.All($"""
                SELECT j.name AS jurisdictionName,COUNT(g.id) AS total,
                  SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS resolved,
                  SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
                  ROUND(100.0*SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END)/NULLIF(COUNT(g.id),0),1) AS resolutionRate,
                  ROUND(100.0*SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') AND julianday(COALESCE(g.resolved_at,g.closed_at))<=julianday(g.sla_due_at) THEN 1 ELSE 0 END)/NULLIF(SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END),0),1) AS slaComplianceRate
                FROM jurisdiction_units j JOIN grievances g ON g.jurisdiction_id=j.id
                WHERE {scope.Where} GROUP BY j.id,j.name ORDER BY total DESC LIMIT 10
                """, scope.Values);
            districtData = db.All($"""
                SELECT j.name AS jurisdictionName,COUNT(g.id) AS count,
                  SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS resolved,
                  SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending
                FROM jurisdiction_units j JOIN grievances g ON g.jurisdiction_id=j.id
                WHERE j.unit_type='DISTRICT' AND {scope.Where}
                GROUP BY j.id,j.name ORDER BY count DESC LIMIT 10
                """, scope.Values);
            if (actor.Has("CASE_VIEW_STATE") || actor.Has("CASE_VIEW_JURISDICTION"))
            {
                var userWhere = actor.IsProtected ? "1=1" : "u.organization_id=?";
                var userValues = actor.IsProtected ? Array.Empty<object?>() : new object?[] { actor.OrganizationId };
                var jurisdictionUsersWhere = actor.Has("CASE_VIEW_STATE") || actor.JurisdictionId is null
                    ? "1=1"
                    : "u.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)";
                var jurisdictionValues = actor.Has("CASE_VIEW_STATE") || actor.JurisdictionId is null ? Array.Empty<object?>() : new object?[] { actor.JurisdictionId };
                officerPerformance = db.All($"""
                    SELECT u.full_name AS officer,COUNT(g.id) AS assigned,
                      SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
                      SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS disposed,
                      SUM(CASE WHEN g.escalation_level>0 THEN 1 ELSE 0 END) AS escalated,
                      ROUND(100.0*SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END)/NULLIF(COUNT(g.id),0),1) AS resolutionRate
                    FROM users u LEFT JOIN grievances g ON g.current_assignee_id=u.id AND {scope.Where}
                    WHERE u.is_active=1 AND {userWhere} AND {jurisdictionUsersWhere}
                      AND (?=1 OR NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1))
                    GROUP BY u.id ORDER BY pending DESC,disposed DESC,u.full_name LIMIT 10
                    """, scope.Values.Concat(userValues).Concat(jurisdictionValues).Concat(new object?[] { actor.IsProtected ? 1 : 0 }).ToArray());
                var workloadScope = actor.IsProtected ? "1=1" : "u.organization_id=?";
                var workloadValues = actor.IsProtected ? Array.Empty<object?>() : new object?[] { actor.OrganizationId };
                workload = db.All($"""
                    SELECT u.id,u.full_name AS name,d.name AS designation,COUNT(g.id) AS pending
                    FROM users u JOIN designations d ON d.id=u.designation_id
                    LEFT JOIN grievances g ON g.current_assignee_id=u.id AND {scope.Where} AND g.status NOT IN ('CLOSED','REJECTED')
                    WHERE u.is_active=1 AND {workloadScope}
                      AND (?=1 OR NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1))
                    GROUP BY u.id ORDER BY pending DESC,u.full_name LIMIT 10
                    """, scope.Values.Concat(workloadValues).Concat(new object?[] { actor.IsProtected ? 1 : 0 }).ToArray());
            }
            recent = db.All($"SELECT g.id,g.reference_no AS referenceNo,g.title,g.status,g.sla_due_at AS slaDueAt,g.created_at AS createdAt,c.name AS categoryName,j.name AS jurisdictionName FROM grievances g JOIN categories c ON c.id=g.category_id JOIN jurisdiction_units j ON j.id=g.jurisdiction_id WHERE {scope.Where} ORDER BY g.updated_at DESC LIMIT 8", scope.Values);
        }

        Dictionary<string, object?>? legalMetrics = null;
        Dictionary<string, object?>? hearingMetrics = null;
        if (hasLegalCases)
        {
            var scope = LegalCaseScope(actor, legalManagementEnabled);
            legalMetrics = db.One($"""
                SELECT COUNT(*) AS total,SUM(CASE WHEN status IN ('OPEN','ACTIVE') THEN 1 ELSE 0 END) AS active,
                  SUM(CASE WHEN status IN ('CLOSED','DISPOSED','COMPLETED') THEN 1 ELSE 0 END) AS disposed
                FROM legal_cases lc WHERE {scope.Where}
                """, scope.Values) ?? new Dictionary<string, object?>();
            if (hasHearings)
                hearingMetrics = db.One($"""
                    SELECT COUNT(*) AS total,SUM(CASE WHEN h.status IN ('SCHEDULED','ADJOURNED') AND julianday(h.scheduled_at)>=julianday('now') THEN 1 ELSE 0 END) AS upcoming,
                      SUM(CASE WHEN h.status='COMPLETED' THEN 1 ELSE 0 END) AS completed,
                      SUM(CASE WHEN h.mode='ONLINE' THEN 1 ELSE 0 END) AS online
                    FROM case_hearings h JOIN legal_cases lc ON lc.id=h.legal_case_id WHERE {scope.Where}
                    """, scope.Values) ?? new Dictionary<string, object?>();
        }

        Dictionary<string, object?>? complianceMetrics = null;
        if (hasCompliance)
        {
            var scope = ComplianceScope(actor);
            complianceMetrics = db.One($"""
                SELECT COUNT(*) AS total,
                  SUM(CASE WHEN o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') THEN 1 ELSE 0 END) AS active,
                  SUM(CASE WHEN julianday(o.due_date)<julianday('now') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') THEN 1 ELSE 0 END) AS overdue,
                  SUM(CASE WHEN o.status='ESCALATED' THEN 1 ELSE 0 END) AS escalated,
                  SUM(CASE WHEN o.contempt_candidate=1 AND o.contempt_review_status IN ('FLAGGED','UNDER_REVIEW') THEN 1 ELSE 0 END) AS contemptCandidates
                FROM compliance_obligations o WHERE {scope.Where}
                """, scope.Values) ?? new Dictionary<string, object?>();
        }

        return ApiResults.Ok(new
        {
            modules = new { grievances = hasGrievances, legalCases = hasLegalCases, hearings = hasHearings, compliance = hasCompliance },
            metrics, byStatus, byCategory, byPriority, monthlyTrend, weeklyTrend, resolutionTime,
            jurisdictionPerformance, districtData, officerPerformance, recent, workload,
            legalMetrics, hearingMetrics, complianceMetrics
        });
    }

    private static IResult PublicDashboard(HttpContext context, AuthService auth, IDb db)
    {
        var actor = auth.RequirePublic(context);
        var metrics = db.One("SELECT COUNT(*) AS total,SUM(CASE WHEN status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,SUM(CASE WHEN status='RESOLVED' THEN 1 ELSE 0 END) AS resolved,SUM(CASE WHEN status='CLOSED' THEN 1 ELSE 0 END) AS closed,SUM(CASE WHEN status='REOPENED' THEN 1 ELSE 0 END) AS reopened FROM grievances WHERE public_user_id=?", actor.Sub) ?? new();
        var recent = db.All("SELECT id,reference_no AS referenceNo,title,status,updated_at AS updatedAt FROM grievances WHERE public_user_id=? ORDER BY updated_at DESC LIMIT 6", actor.Sub);
        return ApiResults.Ok(new { metrics, recent });
    }

    private static IResult NotificationList(HttpContext context, AuthService auth, IDb db)
    {
        var actor = auth.RequireActor(context);
        var (page, pageSize, offset) = RequestHelpers.Pagination(context.Request.Query);
        var field = actor.IsInternal ? "recipient_internal_user_id" : "recipient_public_user_id";
        var visibility = NotificationVisibilityFilter(db, "n");
        var channel = context.Request.Query.Value("channel")?.Trim().ToUpperInvariant();
        var where = $"n.{field}=? AND {visibility}";
        var countValues = new List<object?> { actor.Sub };
        if (!string.IsNullOrWhiteSpace(channel))
        {
            if (channel is not ("IN_APP" or "EMAIL" or "SMS"))
                throw AppException.Validation(new { channel = new[] { "Expected IN_APP, EMAIL, or SMS." } });
            where += " AND n.channel=?";
            countValues.Add(channel);
        }
        var total = db.Long($"SELECT COUNT(*) FROM notifications n WHERE {where}", countValues.ToArray());
        var listValues = new List<object?>(countValues) { pageSize, offset };
        var items = db.All($"SELECT n.id,n.event_code AS eventCode,n.title,n.message,n.channel,n.delivery_status AS deliveryStatus,n.read_at AS readAt,n.sent_at AS sentAt,n.delivered_at AS deliveredAt,n.created_at AS createdAt,n.grievance_id AS grievanceId FROM notifications n WHERE {where} ORDER BY n.created_at DESC LIMIT ? OFFSET ?", listValues.ToArray());
        return ApiResults.Paginated(items, total, page, pageSize);
    }

    private static async Task<IResult> NotificationDeliveryWebhook(HttpContext context, AppOptions options, INotificationService notifications, IDb db, CancellationToken cancellationToken)
    {
        var supplied = context.Request.Headers["X-Webhook-Token"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(supplied))
        {
            var authHeader = context.Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                supplied = authHeader[7..].Trim();
        }
        var expectedTokens = new[] { options.EmailWebhookToken, options.SmsWebhookToken }
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToArray();
        if (expectedTokens.Length > 0 && (string.IsNullOrWhiteSpace(supplied) || !expectedTokens.Any(t => Crypto.FixedTimeEquals(t!, supplied))))
            throw AppException.Unauthorized("Invalid notification webhook token.");

        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var notificationId = body.OptionalString("notificationId", 100);
        var deliveryId = body.OptionalString("noticeDeliveryId", 100);
        var status = body.Enum("status", "SENT", "DELIVERED", "FAILED");
        var externalRef = body.OptionalString("externalRef", 250);
        var failedReason = body.OptionalString("failedReason", 1000);

        if (string.IsNullOrWhiteSpace(notificationId) && string.IsNullOrWhiteSpace(deliveryId))
            throw AppException.Validation(new { notificationId = new[] { "Provide notificationId or noticeDeliveryId." } });

        var updatedNotification = !string.IsNullOrWhiteSpace(notificationId) && notifications.RecordDeliveryReceipt(notificationId, status, externalRef, failedReason);
        var updatedNoticeDelivery = false;
        if (!string.IsNullOrWhiteSpace(deliveryId))
        {
            var delivery = db.One("SELECT id,notice_recipient_id FROM notice_deliveries WHERE id=?", deliveryId);
            if (delivery is not null)
            {
                db.Execute(
                    "UPDATE notice_deliveries SET status=?,delivered_at=CASE WHEN ?='DELIVERED' THEN COALESCE(delivered_at,CURRENT_TIMESTAMP) ELSE delivered_at END,sent_at=CASE WHEN ? IN ('SENT','DELIVERED') THEN COALESCE(sent_at,CURRENT_TIMESTAMP) ELSE sent_at END,failure_reason=?,external_ref=COALESCE(?,external_ref) WHERE id=?",
                    status, status, status, failedReason, externalRef, deliveryId);
                db.Execute(
                    "UPDATE notice_recipients SET status=?,delivered_at=CASE WHEN ?='DELIVERED' THEN COALESCE(delivered_at,CURRENT_TIMESTAMP) ELSE delivered_at END,failure_reason=? WHERE id=?",
                    status, status, failedReason, delivery["notice_recipient_id"]);
                updatedNoticeDelivery = true;
            }
        }
        if (!updatedNotification && !updatedNoticeDelivery)
            throw AppException.NotFound("Notification or delivery record not found.");
        return ApiResults.Ok(new { updatedNotification, updatedNoticeDelivery, status }, "Delivery receipt recorded.");
    }

    private static IResult UnreadCount(HttpContext context, AuthService auth, IDb db)
    {
        var actor = auth.RequireActor(context);
        var field = actor.IsInternal ? "recipient_internal_user_id" : "recipient_public_user_id";
        var visibility = NotificationVisibilityFilter(db, "n");
        return ApiResults.Ok(new { count = db.Long($"SELECT COUNT(*) FROM notifications n WHERE n.{field}=? AND n.read_at IS NULL AND {visibility}", actor.Sub) });
    }

    private static string NotificationVisibilityFilter(IDb db, string alias)
    {
        var filters = new List<string>
        {
            $"COALESCE({alias}.failed_reason, '') <> 'Suppressed because optional module is disabled.'"
        };
        if (!OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement))
            filters.Add($"substr({alias}.event_code,1,6) <> 'LEGAL_'");
        if (!OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement))
            filters.Add($"substr({alias}.event_code,1,11) <> 'COMPLIANCE_'");
        return string.Join(" AND ", filters);
    }

    private static IResult ReadNotification(string id, HttpContext context, AuthService auth, IDb db)
    { var actor = auth.RequireActor(context); var field = actor.IsInternal ? "recipient_internal_user_id" : "recipient_public_user_id"; if (db.Execute($"UPDATE notifications SET read_at=CURRENT_TIMESTAMP,delivery_status='READ' WHERE id=? AND {field}=?", id, actor.Sub) == 0) throw AppException.NotFound("Notification not found."); return ApiResults.Ok(new { id, read = true }); }

    private static IResult ReadAll(HttpContext context, AuthService auth, IDb db)
    { var actor = auth.RequireActor(context); var field = actor.IsInternal ? "recipient_internal_user_id" : "recipient_public_user_id"; return ApiResults.Ok(new { updated = db.Execute($"UPDATE notifications SET read_at=CURRENT_TIMESTAMP,delivery_status='READ' WHERE {field}=? AND read_at IS NULL", actor.Sub) }); }

    private static async Task<IResult> UpdateProfile(HttpContext context, AuthService auth, IDb db, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequireInternal(context); var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var fullName = body.RequiredString("fullName", 2, 150); var email = body.Email("email"); var phone = body.OptionalString("phone", 10);
        if (!string.IsNullOrEmpty(phone) && (phone.Length != 10 || phone.Any(c => !char.IsDigit(c)))) throw AppException.Validation(new { phone = new[] { "Must contain exactly 10 digits." } });
        db.Execute("UPDATE users SET full_name=?,email=?,phone=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", fullName, string.IsNullOrWhiteSpace(email) ? null : email, string.IsNullOrWhiteSpace(phone) ? null : phone, actor.Sub);
        audit.Write(context, "PROFILE_UPDATE", "USER", actor.Sub); return ApiResults.Ok(new { id = actor.Sub, fullName, email, phone });
    }

    private static async Task<IResult> ChangePassword(HttpContext context, AuthService auth, IDb db, PasswordService passwords, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequireInternal(context); var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var current = body.RequiredString("currentPassword", 8, 100); var next = body.RequiredString("newPassword", 10, 100);
        var row = db.One("SELECT password_hash FROM users WHERE id=?", actor.Sub) ?? throw AppException.NotFound();
        if (!passwords.Verify(Convert.ToString(row["password_hash"], CultureInfo.InvariantCulture)!, current)) throw AppException.Conflict("Current password is incorrect.");
        db.Execute("UPDATE users SET password_hash=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", passwords.Hash(next), actor.Sub); audit.Write(context, "PASSWORD_CHANGE", "USER", actor.Sub); return ApiResults.Ok(null, "Password changed successfully.");
    }
}
