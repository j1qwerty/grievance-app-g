# .NET Backend Conversion Skill

## Skill Name

`dotnet-convert-skill`

## Purpose

Convert an existing backend written in any language or framework into a production-ready .NET backend while preserving its externally observable behavior.

The converted backend must be created in:

```text
backend-dotnet/
```

inside the same repository. The original backend must remain unchanged and available for comparison, fallback, and migration.

This skill is analysis-first and interactive. It must inspect the existing backend, identify compatibility requirements, recommend suitable improvements, and obtain user approval before implementation decisions that could affect architecture, behavior, data, migrations, or deployment.

---

## Primary Objectives

- Preserve all existing API endpoints and client-facing behavior.
- Preserve all existing environment-variable names and `.env` usage.
- Preserve the existing database schema and stored-data compatibility.
- Preserve authentication and authorization behavior.
- Select an appropriate .NET architecture after analyzing the project.
- Improve implementation quality without introducing unnecessary abstractions.
- Keep the original backend and its commands documented.
- Build and fix compilation errors before delivery.
- Never run tests, start the application, apply migrations, seed data, or modify the database without user approval.

---

## Non-Negotiable Compatibility Rules

Unless the user explicitly approves a change, preserve:

- Endpoint routes
- HTTP methods
- Route parameters
- Query parameters
- Request headers
- Response headers
- Request-body formats
- Response-body formats
- Status codes
- Pagination formats
- Sorting and filtering behavior
- Validation behavior and validation error shapes
- File upload and download behavior
- Streaming behavior
- Webhook contracts
- Callback contracts
- Authentication flows
- Authorization decisions
- Token claims and claim names
- Cookie names and settings
- API-key behavior
- Error response formats
- Date, time, timezone, decimal, enum, and null-handling behavior
- Existing integration contracts

Do not introduce a mandatory `ApiResponse<T>` wrapper when the original API does not use one. Response standardization is allowed only when it preserves the existing contract or when the user explicitly approves a contract change.

---

## Phase 1: Analyze the Existing Backend

Before asking implementation questions or creating `backend-dotnet/`, inspect only the files needed to understand the backend.

Analyze:

- Framework and runtime
- Application entry points
- API routes and handlers
- Controllers, services, repositories, and modules
- Request and response models
- Validation rules
- Authentication and authorization
- Roles, permissions, policies, and ownership checks
- Database provider and connection handling
- Database models, schema, migrations, constraints, indexes, triggers, views, and seed data
- Background jobs and scheduled tasks
- Queues, events, and message brokers
- Caching
- File storage
- Email, SMS, payments, notifications, and external integrations
- AI or ML integrations
- WebSockets, Server-Sent Events, or streaming endpoints
- Environment variables
- Existing scripts and commands
- Docker and deployment configuration
- Logging and error handling
- Existing tests
- Existing documentation

Produce a concise analysis summary containing:

1. Detected architecture and project structure
2. API contract inventory
3. Database and migration summary
4. Authentication and authorization summary
5. Environment-variable inventory
6. External service inventory
7. Existing command inventory
8. Compatibility risks
9. Serious security issues, if any
10. Recommended .NET architecture and implementation approach

Do not begin conversion until the required user decisions are confirmed.

---

## Phase 2: Ask Questions and Provide Recommendations

Ask only questions that were not already answered by the user.

For every question:

- Explain what was detected.
- Present realistic options.
- Recommend the best option for the current codebase.
- Explain the trade-offs briefly.
- Wait for user approval when the decision affects architecture, contracts, data, migrations, authentication, or deployment.

### Mandatory Decisions

#### 1. Target .NET Version

Recommend a currently supported .NET release based on:

- Production maturity
- Hosting environment
- Required libraries
- Deployment constraints
- Long-term support requirements

Do not hardcode a version without reviewing the project and asking the user.

#### 2. Migration Compatibility Level

After reading the code, recommend one of these approaches and ask the user to approve it:

**Strict compatibility**

- Preserve all public behavior exactly.
- Limit improvements to internal implementation.
- Do not intentionally change API contracts.

**Compatible modernization**

- Preserve all existing public contracts.
- Improve internal architecture, validation, security, logging, resilience, and maintainability where compatibility is unaffected.
- Apply this only after user approval.

**Approved contract improvement**

- Identify weak or inconsistent contracts.
- Explain each proposed change and its client impact.
- Implement only explicitly approved breaking changes.
- Retain adapters or legacy routes when requested.

The recommended default should normally be compatible modernization, but the recommendation must be based on the actual codebase.

#### 3. Architecture Selection

Analyze the backend and recommend an architecture before implementation.

Possible recommendations include:

- Simple layered architecture
- Feature-based layered architecture
- Modular monolith
- Clean Architecture
- Vertical Slice Architecture
- CQRS for selected workflows
- Separate worker service
- Separate infrastructure project
- Separate AI project

Explain why the recommended architecture fits the project and ask for approval.

Do not impose full Clean Architecture on a small or simple backend.

#### 4. Database and Schema Strategy

Preserve the existing database provider by default unless the user requests a change.

Ask before changing:

- Database provider
- ORM strategy
- Naming conventions
- Schema ownership
- Stored procedures
- Views
- Triggers
- Database-specific features

#### 5. Migration Strategy

After examining the existing schema and migrations, ask the user to choose:

- Consolidate the current schema into one baseline migration
- Represent the existing schema directly and create no fresh migration history
- Convert and preserve the meaningful migration history
- Use another project-specific approach

Do not generate, apply, squash, or replace migrations before the user approves the strategy.

### Conditional Decisions

Ask only when detected or relevant:

- Caching strategy
- Background jobs
- Message broker
- File storage
- External-service adapters
- API versioning
- Docker support
- Health checks
- Rate limiting
- AI or ML project separation
- Multi-database support
- Observability platform
- Deployment target

---

## Phase 3: Create the Parallel .NET Backend

After approval, create:

```text
backend-dotnet/
```

Do not delete, rename, overwrite, or restructure the original backend.

A typical structure may be:

```text
backend-dotnet/
├── src/
│   ├── <Project>.Api/
│   ├── <Project>.Application/
│   ├── <Project>.Domain/
│   ├── <Project>.Infrastructure/
│   └── <Project>.Persistence/
├── tests/
├── docs/
├── <Project>.sln
├── appsettings.json
├── appsettings.Development.json
├── .env.example
├── Dockerfile
└── README.md
```

This structure is illustrative, not mandatory. Create only the projects justified by the approved architecture.

Examples:

- A small backend may need only `Api`, `Application`, and `Persistence`.
- A modular monolith may use feature modules inside fewer projects.
- A worker project should exist only when background processing requires it.
- An AI project should exist only when AI concerns are substantial enough to justify separation.
- A shared project should exist only when it contains genuinely shared, stable abstractions.

---

## Architecture and Abstraction Rules

Use abstractions only when they solve a real problem.

The following are not mandatory:

- Generic repository
- Repository factory
- Custom Unit of Work
- AutoMapper
- MediatR
- CQRS
- Shared kernel
- Base service classes
- Generic response wrappers
- Specification pattern

Entity Framework Core already provides repository-like and Unit of Work behavior. Do not wrap EF Core in generic repositories or a custom Unit of Work unless the project has a clear requirement, such as:

- Multiple data sources
- Complex transactional orchestration
- Strong domain isolation
- Reusable query specifications
- A tested abstraction already present in the original backend

Use explicit services, handlers, queries, or repositories when they improve clarity.

Prefer direct, maintainable code over ceremonial architecture.

---

## API Conversion Rules

For every original endpoint:

1. Record the original route, method, inputs, outputs, status codes, headers, and authorization behavior.
2. Implement the equivalent .NET endpoint.
3. Preserve serialization behavior.
4. Preserve validation behavior.
5. Preserve database effects and transaction boundaries.
6. Preserve side effects such as notifications, events, jobs, and audit entries.
7. Preserve idempotency behavior.
8. Preserve ordering, pagination, filtering, and search semantics.
9. Preserve file and streaming behavior.
10. Document any approved deviation.

Do not silently rename endpoints, DTO fields, enum values, headers, cookies, or claims.

---

## Environment and Configuration Rules

Preserve every existing environment-variable name.

Requirements:

- Keep the existing `.env` variable names unchanged.
- Create or update `.env.example` without real secrets.
- Map the same names into .NET configuration.
- Support environment-specific configuration.
- Keep secrets out of source control.
- Do not copy production secrets into documentation or committed files.
- Use strongly typed options where useful.
- Validate required configuration at startup without exposing secret values.

When the existing deployment depends on a physical `.env` file, use a reliable `.env` loading approach without renaming variables.

Do not force nested .NET-style environment names when doing so would break the existing deployment. Internal options classes may map existing flat variable names to strongly typed settings.

Example:

```text
JWT_SECRET
DATABASE_URL
REDIS_URL
SMTP_HOST
```

These names must remain available to the converted backend.

---

## Database Compatibility Rules

Preserve:

- Database name expectations
- Schemas
- Table names
- Column names
- Primary keys
- Foreign keys
- Unique constraints
- Check constraints
- Indexes
- Relationships
- Delete behavior
- Default values
- Nullability behavior
- Seed data
- Views
- Triggers
- Stored procedures
- Generated values
- Existing data compatibility

Column and field types may be improved only when the improvement:

- Does not break existing stored data
- Does not change API behavior
- Does not change serialization
- Does not alter query semantics
- Does not break integrations
- Does not require unsafe implicit conversion
- Does not change expected precision, scale, range, timezone, or null behavior

Keep column names identical whenever external code, SQL, reports, migrations, or integrations depend on them.

If a type improvement carries risk, explain it and ask for approval.

Do not apply migrations, reset the database, seed data, or alter schema without explicit permission.

---

## Authentication and Authorization Rules

Preserve the original authentication and authorization behavior, including:

- Login and logout flows
- Access-token format
- Refresh-token behavior
- Token claims
- Claim names
- Token expiry
- Token issuer and audience
- Password hashing compatibility
- Cookie names and properties
- Session behavior
- API-key names and validation
- OAuth or OIDC behavior
- Roles
- Permissions
- Policy checks
- Ownership checks
- Multi-tenant boundaries
- Unauthorized and forbidden responses
- Authentication-related environment variables

Do not silently invalidate existing passwords, sessions, tokens, clients, or integrations.

If a serious security issue is detected, preserve current behavior until the user decides, unless continuing would expose secrets or cause an immediate unsafe action.

Clearly report serious issues such as:

- Plain-text or reversibly encrypted passwords
- Weak password hashing
- Hardcoded secrets
- Secrets written to logs
- Missing authorization on sensitive endpoints
- Trusting client-supplied roles or permissions
- Token validation bypasses
- Insecure refresh-token storage
- SQL injection
- Cross-tenant data exposure
- Sensitive fields returned by APIs
- Unsafe file uploads
- Insecure deserialization

Explain the risk, recommend a compatible improvement, and ask before changing externally observable behavior.

Never leak secrets, tokens, password hashes, internal stack traces, private keys, or unauthorized data through APIs or logs.

---

## Standard .NET Practices

Use project-appropriate standard practices, including:

- Dependency injection
- Async I/O
- Cancellation tokens where useful
- Strongly typed configuration
- Centralized exception handling
- Structured logging
- Request validation
- Correct HTTP semantics
- Proper database transactions
- Secure secret handling
- Environment-specific configuration
- OpenAPI documentation
- Health checks when operationally useful
- Resilience policies for unstable external services
- Clear boundaries between API, business logic, persistence, and integrations

Use Scalar for API documentation when compatible with the selected .NET version and project requirements. Use another OpenAPI UI or generator only when necessary, and document the reason.

Do not add libraries merely because they are common. Select packages based on detected requirements.

---

## Package Selection Rules

Potential packages may include:

- Entity Framework Core
- Dapper
- FluentValidation
- Serilog
- Scalar.AspNetCore
- Microsoft.AspNetCore.Authentication.JwtBearer
- Microsoft.Extensions.Caching.StackExchangeRedis
- Polly or Microsoft resilience packages
- Hangfire
- Quartz.NET
- RabbitMQ.Client
- Azure.Messaging.ServiceBus
- OpenTelemetry packages

Install only packages justified by the approved design.

Do not make AutoMapper, MediatR, repository libraries, or Unit of Work libraries mandatory.

---

## Command and Script Compatibility

Inventory all original backend commands, including:

- Development start
- Production start
- Build
- Type checking
- Linting
- Formatting
- Database migration
- Database seed
- Database reset
- Test
- Code generation
- Docker
- Worker startup

Preserve the original command documentation.

Add equivalent .NET commands without removing the original commands.

Update the repository README with separate sections such as:

```markdown
## Original Backend

Existing commands remain documented here.

## .NET Backend

Equivalent commands for `backend-dotnet/` are documented here.
```

Include a command mapping table where useful:

| Purpose | Original backend | .NET backend |
|---|---|---|
| Install or restore | Existing command | `dotnet restore` |
| Build | Existing command | `dotnet build` |
| Development run | Existing command | `dotnet run --project ...` |
| Format | Existing command | `dotnet format` |
| Tests | Existing command | `dotnet test` |
| Database update | Existing command | Approved EF or database command |

Do not remove or overwrite older backend instructions.

---

## Build and Error-Fixing Rules

The agent may run commands required to identify and fix conversion errors, including:

- `dotnet restore`
- `dotnet build`
- Compiler diagnostics
- Static analysis configured by the project
- Formatting checks
- Package compatibility checks
- Non-destructive project inspection commands

Continue fixing compilation and configuration errors until the solution builds, unless blocked by missing credentials, unavailable services, platform restrictions, or unresolved user decisions.

Do not repeatedly run unnecessary verification commands after each minor edit.

Before running any of the following, ask the user:

- Unit tests
- Integration tests
- End-to-end tests
- The API
- Background workers
- Scheduled-job processors
- Docker services
- Database migrations
- Database seeders
- Database resets
- Any command that modifies persistent data
- Any command that calls paid or production external services

At completion, tell the user what should be tested manually and ask whether they want the tests or application started.

---

## Documentation Requirements

Update the repository README and preserve all original backend instructions.

Create only documentation justified by the project. Recommended documents include:

```text
backend-dotnet/docs/API-ENDPOINTS.md
backend-dotnet/docs/ARCHITECTURE.md
backend-dotnet/docs/MIGRATION-NOTES.md
backend-dotnet/docs/SETUP.md
```

Document:

- Original-to-.NET endpoint mapping
- Approved architecture
- Environment-variable mapping
- Database compatibility decisions
- Migration strategy
- Authentication compatibility
- Command mapping
- External-service mapping
- Known limitations
- Approved deviations
- Serious security recommendations
- Manual verification steps

Do not document secrets.

---

## Prohibited Actions

Do not:

- Modify the original backend unless explicitly requested
- Create `backend-dotnet/` before architecture and compatibility approval
- Rename environment variables
- Introduce breaking API changes without approval
- Wrap all responses in a new format automatically
- Force Clean Architecture
- Force generic repositories
- Force a custom Unit of Work
- Force AutoMapper
- Force MediatR or CQRS
- Force a shared-kernel project
- Generate fresh migrations before migration strategy approval
- Apply migrations without permission
- Seed or reset the database without permission
- Run tests without permission
- Start the application without permission
- Start background workers without permission
- Expose secrets or sensitive data
- Replace the original README instructions
- Claim compatibility without comparing the converted behavior against the original contract

---

## Completion Checklist

Before delivery, confirm:

- [ ] `backend-dotnet/` exists in the same repository
- [ ] Original backend remains unchanged
- [ ] Approved architecture is implemented
- [ ] All detected endpoints are mapped
- [ ] Routes and HTTP methods are preserved
- [ ] Request and response contracts are preserved
- [ ] Status codes and error shapes are preserved
- [ ] Authentication and authorization behavior are preserved
- [ ] Environment-variable names are preserved
- [ ] Database schema and existing data remain compatible
- [ ] Migration strategy follows the user’s decision
- [ ] Existing commands remain documented
- [ ] Equivalent .NET commands are documented
- [ ] README contains both original and .NET instructions
- [ ] Serious security risks are documented with recommendations
- [ ] No unnecessary architecture abstractions were introduced
- [ ] `dotnet restore` succeeds
- [ ] `dotnet build` succeeds
- [ ] Tests were not run without permission
- [ ] Application was not started without permission
- [ ] Database was not modified without permission
- [ ] Manual verification steps are provided

---

## Final Response Format

After conversion, report:

1. What was analyzed
2. Architecture selected and why
3. Files and projects created
4. Endpoint compatibility status
5. Environment-variable compatibility status
6. Database and migration status
7. Authentication compatibility status
8. Commands added
9. Build result
10. Important security recommendations
11. Known limitations or approved deviations
12. Manual tests the user should perform
13. Ask whether the user wants tests run or the application started
