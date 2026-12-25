# Ashkan Office — Phase 3 (React + ASP.NET Core + SQLite)

Persian-first office automation application. This delivery retains the existing React/Vite UI and adds an ASP.NET Core Web API backend using SQLite and ASP.NET Core Identity.

## Stack
- Frontend: React + Vite + Lucide
- Backend: ASP.NET Core Web API (.NET 10)
- Data: SQLite + Entity Framework Core 10
- Authentication: ASP.NET Core Identity, JWT access tokens, rotating refresh tokens
- API documentation: Swagger/OpenAPI in Development

## Run the frontend
```bash
npm install
cp .env.example .env
npm run dev
```
Windows PowerShell:
```powershell
Copy-Item .env.example .env
```

## Run the API
Install the .NET 10 SDK, then:
```bash
cd backend/src/Ashkan.Office.Api
dotnet restore
dotnet run
```
Swagger: `https://localhost:7001/swagger`  
Health: `https://localhost:7001/health`

The SQLite database `ashkan-office.db` is created automatically on first startup and seeded with roles, departments, and a demo administrator.

### Demo account
- Email: `admin@ashkan-office.test`
- Password: `Admin1234!`

Change the demo password immediately before exposing the service to any network.

## Implemented API
| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Public | Sign in, issue JWT and refresh token |
| POST | `/api/auth/refresh` | Public | Rotate refresh token |
| POST | `/api/auth/logout` | Authenticated | Revoke refresh token |
| GET | `/api/auth/me` | Authenticated | Current user |
| GET/POST | `/api/departments` | Authenticated / Admin | List/create departments |
| GET/POST | `/api/users` | Admin | List/create users |
| PATCH | `/api/users/{id}/active?active=true` | Admin | Enable/disable user |
| GET/POST | `/api/letters` | Authenticated | Search/list and create correspondence |
| GET | `/api/letters/{id}` | Related user / Admin / Manager | Details plus full action history |
| POST | `/api/letters/{id}/refer` | Related user / Admin / Manager | Refer to exactly one user or department |
| POST | `/api/letters/{id}/accept` | Current assignee / Admin / Manager | Accept and start review (note required) |
| POST | `/api/letters/{id}/complete` | Current assignee / Admin / Manager | Complete correspondence (note required) |
| POST | `/api/letters/{id}/return` | Current assignee / Admin / Manager | Return to originator (note required) |
| PATCH | `/api/letters/{id}/status` | Admin / Manager | Administrative status override |
| GET/POST | `/api/tasks` | Authenticated | List/create tasks |
| PATCH | `/api/tasks/{id}` | Authenticated | Update task status/progress |
| GET | `/api/dashboard/summary` | Authenticated | Dashboard KPIs |
| GET | `/api/audit` | Admin | Audit events |

Enums are serialized as strings (e.g. `Incoming`, `Registered`, `Urgent`).

## Database entities
- Identity users and roles
- Departments with parent/child hierarchy
- Letters with number, type, status, priority, assignee, department assignment and due date
- Immutable correspondence action history (creator, referral target, action, note and UTC timestamp)
- Tasks with status, progress, assignee and due date
- Hashed refresh tokens with expiry/revocation
- Audit log entries

## Configuration and security notes
- Set `Jwt__Key` through environment variables or user secrets in every non-local environment. Never deploy the sample key.
- Configure `Cors__Origins` to only trusted frontend origins.
- HTTPS is enabled. For local development, trust the ASP.NET Core development certificate (`dotnet dev-certs https --trust`).
- Refresh tokens are stored as SHA-256 hashes and rotated on refresh.
- Password policy requires at least 10 characters, upper/lowercase, digit, and non-alphanumeric character.
- SQLite is suitable for local/small deployments. For high concurrency or multi-instance production deployments, review a server database strategy.
- The current bootstrap uses `EnsureCreated` for first-run development. Before production, replace it with reviewed EF Core migrations and a controlled migration deployment.
- File storage, digital signatures, advanced workflow designer, and remaining module integrations remain later-phase work.

## Frontend API helper
`src/lib/api.js` provides a reusable fetch client and auth/letters/tasks/dashboard API functions. The existing screen prototype still uses in-memory demo data; replace those local state handlers module-by-module with these API methods during the integration pass.

## Build
```bash
# Frontend
npm run build

# Backend
cd backend/src/Ashkan.Office.Api
dotnet build
```

## Phase 3 integration update
- Added a real sign-in screen backed by `POST /api/auth/login`.
- Added refresh-token restoration for the current browser session and server-side logout/revocation.
- The dashboard summary cards and latest correspondence list now load from the API/SQLite database.
- New correspondence is submitted to `POST /api/letters`; it is no longer added only to local React state.
- Added a shared API client with consistent network and HTTP error handling.

### Verification status
The React JSX was syntax-transpiled successfully with the installed TypeScript compiler. A full Vite production build could not be run because npm dependency installation did not complete in this execution environment. The .NET SDK is not installed in this environment, so the API has not been compiled or integration-tested here. Run the build commands above on a machine with Node.js dependencies and the .NET 10 SDK before deployment.


## Phase 3 — Version 2: Correspondence workflow
- Added department-level assignment for correspondence. A letter can be assigned to an individual or to one department (exactly one target per referral).
- Added a persistent `LetterAction` history with actor, action, note, optional target and UTC timestamp.
- Added accept, complete and return actions; action notes are required and recorded. Returning a letter clears the current assignment so it goes back to the originator's queue.
- Restricted list/detail visibility to the creator, the assigned user, members of the assigned department, or Admin/Manager roles. Administrative status override is now Admin/Manager-only.
- Replaced the placeholder letter detail screen with API-backed details, department referral, workflow actions and action history.
- Added audit entries for create, refer and workflow state changes.

### Database upgrade note
This project still uses `EnsureCreated` for local development. `EnsureCreated` does not evolve an existing database schema. If you already have an older `ashkan-office.db`, back it up and remove it before the first run of this development build to recreate the schema with `LetterActions` and department assignment. This resets local demo data. For any database containing real records, do not delete it: create and review EF Core migrations first.

### Version 2 verification
The source package can be statically inspected, but a full React/Vite build and .NET compile could not be run in this environment because npm dependencies are not installed and the .NET 10 SDK is unavailable. The new API workflow therefore still requires local build and integration testing before production use.


## Phase 3 – Version 3

This increment connects the task board, user directory, and department directory to the ASP.NET Core API. Task status changes are persisted, task visibility is scoped to the creator/assignee for non-admin users, and task updates/deletion enforce ownership or managerial privileges. Admin user management now returns role membership and supports profile/role updates and activation controls. Department endpoints support update/delete with safeguards against deleting departments that still have members or child departments.

### Important deployment note
The application currently initializes SQLite with `EnsureCreated`. Since this increment does not include a generated EF Core migration, do not treat it as a production schema upgrade. Back up the database before testing schema changes. Before production, create and review EF Core migrations and configure secrets outside `appsettings.json`.

### Verification
Static source checks and ZIP integrity are performed for this package. A full Vite build, `dotnet build`, and live SQLite/API integration tests require npm dependencies and the .NET 10 SDK; these checks must be run in the target development environment.

## Phase 3 – Version 4 updates

- Added letter attachment metadata and protected file storage under `App_Data/letter-attachments` (outside `wwwroot`), with random server-side filenames.
- Added authenticated attachment list/upload/download/delete endpoints. Access follows the letter visibility rules; deletion is limited to the uploader or privileged users.
- Upload limit: 15 MB. Allowed extensions: PDF, PNG, JPG/JPEG, DOCX, XLSX and TXT. Files are never served as static public assets.
- Added attachment upload/list/download UI to letter details.
- Added an Admin-only activity log page backed by `GET /api/audit`.
- Added audit events for attachment upload and deletion.

### Important deployment notes

The project currently initializes SQLite with `EnsureCreated`. Adding `LetterAttachments` changes the schema; for an existing database, create and apply an EF Core migration before deploying this version. Do not delete a production database to apply schema changes. Configure a persistent, backed-up attachment directory and enforce antivirus/content scanning at the deployment boundary before accepting untrusted files. Extension allowlisting is not a substitute for malware scanning or content validation. Configure HTTPS, secrets, and database backups before production use.


## Phase 3 – Version 5: Notification Center

- Added per-user persistent notifications backed by SQLite.
- Letter referrals notify the selected active user or active members of the destination department.
- Task creation notifies the assigned user when the assignee differs from the creator.
- Added authenticated endpoints: `GET /api/notifications`, `PATCH /api/notifications/{id}/read`, and `POST /api/notifications/read-all`.
- Added a server-backed notification popover with unread indicator and mark-as-read actions.

### Database upgrade note
This project currently initializes the database with EF Core `EnsureCreated`. `EnsureCreated` does not evolve an existing database when new tables are added. Back up the SQLite database before testing this version. For an existing installation, a proper baseline EF Core migration and a reviewed upgrade migration must be generated/applied before using notifications; do not delete the existing database to work around this.

### Verification
- Frontend JSX transpilation: passed.
- API client JavaScript syntax check: passed.
- .NET build and SQLite integration tests: not run in this environment because the .NET SDK is unavailable.

## Phase 3 – Version 6

### Reporting API

The API now exposes spreadsheet-compatible UTF-8 CSV exports (including a UTF-8 BOM for Excel):

- `GET /api/reports/letters.csv?fromUtc=2026-01-01&toUtc=2026-12-31`
- `GET /api/reports/tasks.csv?fromUtc=2026-01-01&toUtc=2026-12-31`

Both endpoints require the `Reports.Read` policy (Admin or Manager). CSV fields are quoted and formula-leading values are neutralized to reduce spreadsheet formula injection risk. Date filters are inclusive by calendar day and interpreted as UTC.

### Authorization policies

Centralized policies are registered in `Program.cs`: `Reports.Read` (Admin/Manager), `Users.Manage` (Admin), `Departments.Manage` (Admin), and `Letters.Manage` (Admin/Manager). Existing controller-specific authorization remains in place; policies can be applied incrementally to endpoints as the permission matrix is finalized.

### Database upgrade note

This version intentionally does **not** switch the existing database bootstrap from `EnsureCreated` to `Migrate`: no generated baseline migration is included, and switching without a verified baseline can prevent existing installations from starting. Back up the SQLite database before upgrades. The next database-hardening task is to generate and verify an EF Core baseline migration against a copy of the real database, then replace `EnsureCreated` with `Migrate`.


## Phase 3 – Version 7: Role-based permissions

- Added a permission catalog: `Reports.Read`, `Users.Manage`, `Departments.Manage`, `Letters.Manage`, and `Tasks.Manage`.
- Permissions are stored as ASP.NET Core Identity role claims and copied into newly issued access tokens.
- Added administrator-only endpoints: `GET /api/role-permissions` and `PUT /api/role-permissions/{roleName}`. The API validates requested permissions against the catalog and prevents removing permissions from the built-in `Admin` role.
- Management APIs now use permission policies instead of hard-coded role checks where applicable. Task creation and deletion require `Tasks.Manage`; users can still work with tasks according to the existing ownership checks.
- After changing role permissions, users must sign in again or obtain a new access token for the changes to take effect. Existing JWTs retain their original claims until expiry.

### Database upgrade note

The application currently bootstraps SQLite with `EnsureCreated`; it does not yet have a generated, production-safe EF Core migration history. This version uses the existing Identity role-claims table and does not add a new database entity. For a production rollout, back up the SQLite file, generate and review EF Core migrations from the current model, and switch startup to `MigrateAsync` only after a baseline migration strategy has been chosen for existing databases. Do not delete an existing database to apply this version.

### Verification

Static source checks and ZIP integrity can be performed in this delivery environment. A full `dotnet build`, Vite production build, and API/SQLite integration tests require the .NET SDK and npm dependencies and must be run on the development machine before deployment.

## Phase 3 – Version 8: Role permission administration UI

- Added an administrator-facing permission matrix to the Users & Roles screen.
- The matrix loads the server-side permission catalog and current role claims from `GET /api/role-permissions`.
- Administrators can enable/disable catalog permissions per role and persist the complete selection through `PUT /api/role-permissions/{roleName}`.
- The built-in `Admin` role is displayed as protected/read-only in the UI, matching the API safeguard that prevents removing its full permission set.
- After saving a role's permissions, the UI refreshes the matrix and reminds the administrator that users need a newly issued access token for changed claims to take effect.
- No database schema change was introduced in this increment; role permissions continue to use ASP.NET Core Identity role claims.

### Version 8 verification
- React JSX syntax transpilation with the installed TypeScript compiler: passed (zero diagnostics).
- API client JavaScript syntax check: passed.
- Full Vite production build: not run because project dependencies are not installed in this environment.
- .NET build and live API/SQLite authorization tests: not run because the .NET SDK is unavailable in this environment.

## Phase 3 – Version 9

### User-specific permissions
- Added `GET /api/users/{userId}/permissions` to inspect direct permission grants.
- Added `PUT /api/users/{userId}/permissions` to replace direct permission grants.
- Direct grants are stored as ASP.NET Core Identity user claims (`permission`) and are included in newly issued JWT access tokens.
- Direct grants are additive to role permissions; they do not deny permissions inherited from a role.
- The seeded Admin account's direct permission set is protected from modification.
- The user and role permission interfaces now expose per-user permission editing for authorized administrators.

### Important operational note
Permission changes affect newly issued access tokens. Users should sign out and sign in again (or obtain a fresh access token) after permission changes. This release does not introduce new database tables; Identity user claims are stored in the existing Identity schema. EF Core migrations and production database upgrade automation remain a separate required deployment task and have not been generated or executed in this environment.

## Phase 3 – Version 10: Database backup and operational safeguards

### Database backup API (Admin only)

- `GET /api/backups` lists retained database backups.
- `POST /api/backups` creates a consistent SQLite online backup, runs `PRAGMA integrity_check`, and retains the newest 14 backup files.
- `GET /api/backups/{fileName}` downloads a backup. File names are constrained to the generated backup naming pattern; arbitrary paths are rejected.
- Backups are stored outside the web root by default in `App_Data/Backups`. Override with `Storage:BackupDirectory`.
- Each successful backup is recorded in the audit log.

### Restore procedure

Restore is intentionally an offline operational procedure, not an HTTP endpoint. Stop the API, copy the selected backup over the configured SQLite database file after preserving a separate copy of the current database, then restart the API and verify `/health` and application data. Never overwrite a live database file while the application is running.

### Important database migration status

This release does **not** claim to introduce EF Core migrations. The current application still initializes the schema with `EnsureCreated`; converting an existing `EnsureCreated` database to migrations requires a carefully verified baseline migration and a tested upgrade against a copy of the real database. Do not replace `EnsureCreated` with `Migrate` until that baseline has been generated and validated with the .NET 10 SDK. Existing SQLite data must not be deleted to upgrade.

### Production checklist

- Replace the development JWT signing key using a secret store/environment variable.
- Restrict backup-directory filesystem permissions to the API service account and backup operators.
- Copy backups to a separate protected/off-host location; local retention alone is not disaster recovery.
- Test restore on a separate environment before production use.
- Run `dotnet build` and API integration/security tests with the .NET 10 SDK before deployment.

## Phase 3 – Version 11: EF Core migration readiness

- Added `OfficeDbContextFactory` so EF Core tooling can instantiate the SQLite context without starting the web host, running `EnsureCreated`, or executing demo seed logic.
- Added `tools/Generate-EfCoreMigration.ps1` to restore/build the .NET 10 API and scaffold a named migration into `Data/Migrations` on a development machine with the .NET 10 SDK.
- Added `docs/DATABASE-MIGRATIONS.md` with separate procedures for fresh databases and existing databases previously created with `EnsureCreated`. It explains why a baseline must be schema-verified before adding a migration-history row.
- Kept runtime startup on `EnsureCreatedAsync` intentionally. No generated baseline migration is included in this package because the .NET SDK is unavailable in the packaging environment; switching to `MigrateAsync` without a verified baseline could break existing installations.
- Enhanced `/health` to verify database connectivity and return HTTP 503 when SQLite cannot be reached. The response does not expose connection strings or exception details.

### Version 11 verification
- ZIP integrity: checked after packaging.
- Source review: design-time factory and migration procedure added.
- .NET build, migration scaffolding, and SQLite integration tests: not run because the .NET 10 SDK is unavailable in this environment.
- This is migration-readiness tooling, not a completed or applied EF Core migration. Generate and review the migration on a .NET 10 machine before enabling `MigrateAsync`.


## Phase 3 – Version 12

### Backup management UI
- Added an Admin-only backup management screen under **Settings**.
- Lists SQLite backups with filename, creation time, file size, and download action.
- Supports creating a new online SQLite backup and refreshes the list after creation.
- Uses the existing Admin-protected `/api/backups` endpoints; no restore-over-HTTP operation is exposed.
- The screen explicitly warns that uploaded attachment storage must be backed up separately.

### Safety notes
- Restore remains an offline maintenance operation. Stop the API before replacing a database file and validate the restored copy with `PRAGMA integrity_check`.
- Keep an untouched rollback copy. Never test restore against the only copy of organizational data.
- The backup retention policy remains 14 database files; it is not a substitute for off-site backup.

### Validation status
- API client JavaScript syntax checked with Node.js.
- React JSX transpilation checked with the globally available TypeScript compiler.
- Full Vite production build and .NET build/integration tests require the project dependencies and .NET 10 SDK and were not run in this environment.

## Phase 3 – Version 13: Full and scheduled backups

- Manual backups now create a ZIP archive containing a consistent SQLite online backup, every file under `App_Data/letter-attachments`, and a `manifest.json` with format/version metadata and the database integrity result.
- The API validates the SQLite snapshot with `PRAGMA integrity_check` before publishing the archive. A process-wide semaphore prevents overlapping backup jobs within one API process.
- The newest 14 full ZIP backups are retained. Older database-only `.db` backups remain listed and downloadable for compatibility.
- Optional scheduled backups use a hosted background service. Configure `BackupSchedule:Enabled` and `BackupSchedule:IntervalHours` in `appsettings.json` or environment variables (`BackupSchedule__Enabled`, `BackupSchedule__IntervalHours`). Scheduling is disabled by default; interval is clamped to 1–720 hours. The first scheduled run occurs after one interval.
- Scheduled and manual runs share the same backup service and audit event. Scheduled failures are logged by the host.

### Offline restore (Windows PowerShell)

1. Stop the ASP.NET Core API completely. Never restore over a live SQLite database.
2. Install the SQLite command-line utility (`sqlite3`) and ensure it is on `PATH`.
3. From the repository root, run:

```powershell
.\tools\Restore-AshkanOfficeBackup.ps1 -ArchivePath "C:\Backups\ashkan-office-full-....zip" -DatabasePath "backend\src\Ashkan.Office.Api\ashkan-office.db" -AttachmentsPath "backend\src\Ashkan.Office.Api\App_Data\letter-attachments"
```

The script validates the manifest and SQLite integrity before replacing anything, creates timestamped safety copies of the current database and attachments, and attempts rollback if replacement fails. Afterward start the API and verify `/health`, correspondence records, and attachment downloads. Keep the safety copies until verification is complete. Adapt paths to the actual `ConnectionStrings:OfficeDb` and attachment storage location used by the deployment.

### Operational notes

- Scheduling is per API process. Run only one API instance with scheduled backups enabled when using local SQLite storage; multiple instances require a distributed scheduler/lock and shared storage strategy.
- The archive is not encrypted. Store it in access-controlled storage and protect transport/downloads. Consider off-host copies for disaster recovery.
- Retention applies to full ZIP archives only; legacy `.db` backups are not automatically pruned by the new service.
- The restore script is an offline operator tool, not an HTTP endpoint. It requires the API to be stopped and the SQLite CLI installed.

### Version 13 verification

- Source-level checks and archive integrity checks are performed for this delivery.
- A full Vite build and .NET 10 compile/integration test require installing the frontend dependencies and .NET 10 SDK on the target machine; they are not claimed as passed in this environment.


## Phase 3 – Version 14: Production configuration and deployment readiness

- Startup now validates that `Jwt:Key` is present and contains at least 64 UTF-8 bytes. Production startup explicitly rejects the repository's `LOCAL_DEVELOPMENT_ONLY` signing key. Supply a unique value through a secret manager or `Jwt__Key`; never commit production secrets.
- The SQLite connection string is validated before service registration.
- `/health` reports basic API/database health without exposing connection strings or exception details.
- Added `/ready` to verify database connectivity and report migration readiness. If migrations are pending it returns HTTP 503. If no migrations have been configured yet, it reports `migrations: NotConfigured` rather than claiming the schema is migration-managed.
- Added `tools/Test-ProductionConfiguration.ps1` as a deployment preflight for JWT key, database connection string, and backup directory configuration.

### Migration safety remains unchanged
The application still uses `EnsureCreatedAsync()` at startup. No baseline migration has been generated, reviewed, or applied in this release. Do not switch to `MigrateAsync()` or baseline an existing database until the .NET 10 SDK is available and the schema comparison and adoption procedure in `docs/DATABASE-MIGRATIONS.md` has been completed against a disposable copy.

### Version 14 verification
- JavaScript/React source files are unchanged from v13.
- Static review of startup configuration and endpoint changes completed.
- .NET build, endpoint integration tests, and PowerShell execution were not run because the required .NET 10 SDK / Windows PowerShell runtime is unavailable in this packaging environment. Run `dotnet build backend/Ashkan.Office.sln` and `./tools/Test-ProductionConfiguration.ps1` on the target machine before deployment.

## Phase 3 – Version 15: migration baseline preparation

- Added `tools/Prepare-MigrationBaseline.ps1` to create a consistent SQLite inspection snapshot using the SQLite CLI backup command.
- The script validates the copied database with `PRAGMA integrity_check`, exports the schema, records table names and SHA-256, and checks for `__EFMigrationsHistory`.
- Added a migration release gate and evidence-retention procedure to `docs/DATABASE-MIGRATIONS.md`.
- No migration is generated or applied by this release. Runtime remains on `EnsureCreatedAsync()` to protect existing installations until a baseline has been validated with the .NET 10 SDK.

## Phase 3 – Version 16: API integration test foundation

- Added `Ashkan.Office.Api.IntegrationTests` to the Visual Studio solution.
- Added isolated SQLite-backed smoke tests for health, readiness, anonymous authorization, and invalid login credentials.
- Added `docs/INTEGRATION-TESTS.md` with Visual Studio and CLI instructions.
- Tests intentionally use an in-memory database; they do not touch the developer's local SQLite database.
- EF Core migration adoption remains gated and the runtime still uses `EnsureCreatedAsync()`.


## Phase 3 – Version 17

- Added a user creation dialog to the Users & Roles module (name, email, personnel code, initial password, department, and initial role).
- Role choices are loaded from the server. Users with `Users.Manage` can read available roles; only administrators can change role permission definitions.
- Direct per-user permission assignment remains available through the existing permission catalog.
- The API rejects attempts by non-admin users to assign the `Admin` role and removes a newly created account if role assignment fails.
- New accounts are created inactive only if the existing API policy is changed; current behavior creates them active and requires a minimum 10-character password.


## Phase 3 – Version 18

- Added user profile editing (display name, department and role) in the user administration screen.
- Added administrator-managed password reset using ASP.NET Core Identity reset tokens and the configured password policy.
- Prevented users from deactivating their own account and prevented deactivation of the last active administrator.
- Enabled Identity default token providers for secure password reset token generation.
- Existing role-based and direct user permissions remain available.

### Validation notes
Frontend JavaScript syntax and JSX transpilation were checked during packaging. Backend compilation and live API/integration tests must be run with the .NET 10 SDK in Visual Studio before deployment.

### Phase 3 – Version 19

Adds administrator-only custom role lifecycle endpoints (`POST /api/admin/roles`, `DELETE /api/admin/roles/{roleName}`). Reserved system roles cannot be deleted, and roles assigned to users cannot be deleted. Configure permissions with the existing role-permissions API. Department-level row scoping remains a separate authorization task and is not implied by role creation.

## Phase 3 – Version 20: Department access boundaries

Version 20 applies server-side department boundaries to department listing and letter/task assignment using the existing user department field. Admin and Manager retain cross-department operations. See `docs/DEPARTMENT-ACCESS-V20.md` for enforced behavior, limitations, and verification scenarios. No schema migration is introduced.

### Phase 3 – Version 21
- Added a nested organizational department-tree endpoint (`GET /api/departments/tree`).
- Prevented direct and indirect department-parent cycles during department updates.
- Kept the existing database schema unchanged; no migration is required for these changes.

## Phase 3 – Version 22: Multiple department memberships

- Added `UserDepartmentMembership` to represent secondary department memberships while preserving `AppUser.DepartmentId` as the user's primary department for backward compatibility.
- Added `GET /api/users/{id}/departments` to inspect memberships and `PUT /api/users/{id}/departments` to replace the membership set. Both endpoints require the existing `Users.Manage` policy.
- Membership updates validate all department IDs, deduplicate input, cap the list at 30, and require the primary department to remain included. The API records who made the assignment and when.
- Added frontend API helpers `usersApi.departments` and `usersApi.replaceDepartments`.

### Database compatibility warning

This version adds a new table. The application still uses `EnsureCreated`, which will not add this table to an already-created SQLite database. Do not delete an existing database. Existing installations must wait for a reviewed EF Core migration/baseline adoption before using these endpoints. Fresh development databases created from this version will include the new table.

### Verification

JavaScript syntax and JSX transpilation checks should be run locally; this environment does not have the .NET 10 SDK, so C# compilation and API integration tests have not been executed. Run `dotnet build backend/Ashkan.Office.sln` and the integration test project on the development machine.

## Phase 3 – Version 23: Department-scoped roles

Adds per-user, per-department role assignments independently of global Identity roles.

- `GET /api/departments/{departmentId}/members/{userId}/role`
- `PUT /api/departments/{departmentId}/members/{userId}/role` with `{ "roleName": "DepartmentManager" }`
- `DELETE /api/departments/{departmentId}/members/{userId}/role`

Supported department roles: `DepartmentManager`, `DeputyManager`, `Supervisor`, `Member`, `Viewer`.
The target user must be active and already belong to the department. All endpoints require `Users.Manage`.

**Database note:** this adds `DepartmentUserRoles`. Existing databases created with `EnsureCreated` are not upgraded automatically. Do not delete the database; create and review an EF Core migration against a copy before deploying this version to an existing installation.

## Phase 3 – Version 24: Department-role enforcement
- Secondary department memberships are now considered when resolving letter visibility and valid internal recipients.
- Task assignment checks that the target belongs to at least one department the acting user belongs to (global Admin/Manager retains cross-department authority).
- A user explicitly assigned the `Viewer` department role cannot perform letter state transitions.
- Department managers, deputies, and supervisors can delete attachments belonging to letters assigned to their department; uploader and global privileged behavior is retained.
- This is an incremental enforcement step, not a complete permission matrix. Department-role checks for every operation and full integration/security tests remain required before production rollout.
## Phase 27 — Approval history

Letter details include a visual, sequence-ordered approval timeline with Persian decision states, approver information, timestamps, and comments. See `docs/APPROVAL-HISTORY-V27.md`.

### Approval participant selection (v28)
Letter creators and system administrators can load eligible approvers directly from a letter's detail page, select up to ten participants, arrange the sequential approval order by selection order, and submit the workflow with an optional note. The API validates eligibility again during submission. See `docs/APPROVAL-PARTICIPANT-PICKER-V28.md`.

### Approval workflow templates (v29)
Reusable personal approval templates are available in the letter approval setup. Templates preserve approver order and are revalidated against current permissions before use. See `docs/APPROVAL-WORKFLOW-TEMPLATES-V29.md`.


## Approval workflow engine (v30)
Supports sequential approvals and parallel approval groups with configurable quorum. See `docs/APPROVAL-WORKFLOW-ENGINE-V30.md` for API and SQLite compatibility notes.

### Multi-stage approval workflows (v31)

Approval submission supports ordered workflow stages. Each stage can be sequential (one approver) or parallel (multiple approvers with an independent threshold). Existing flat approval requests remain supported. See `docs/MULTI-STAGE-APPROVAL-WORKFLOW-V31.md` for the request contract and limits.

### Phase 32 – Visual approval workflow designer
The letter details screen now includes a multi-stage workflow designer. Build sequential and parallel stages, select eligible approvers, configure per-stage thresholds, preview the route, and submit the workflow in one request. See `docs/WORKFLOW-DESIGNER-V32.md` for validation rules and the API payload.

### Phase 3 v33 – reusable multi-stage approval templates

Approval templates now retain the complete ordered workflow (sequential/parallel stage type, approvers, and per-stage parallel threshold), can be loaded into the visual workflow designer, and are validated again by the API. Existing flat templates remain compatible. See `docs/APPROVAL-WORKFLOW-TEMPLATES-V33.md`.


## Phase 3 – Version 34

مدیریت الگوهای گردش تأیید: ویرایش، تکثیر و حذف الگوهای چندمرحله‌ای با اعتبارسنجی مجدد سمت سرور. جزئیات در `docs/APPROVAL-WORKFLOW-TEMPLATE-MANAGEMENT-V34.md` آمده است.

### Phase 3 – v36: Workflow template version history

The workflow designer includes a version-history panel with stage summaries and confirmed restore. Restores preserve the current configuration as a new historical snapshot and reject versions whose approvers are no longer active or eligible. See `docs/WORKFLOW-VERSION-HISTORY-UI-V36.md`.


## Phase 3 – v37

Workflow template history now includes a read-only comparison between a saved version and the current workflow designer state. It highlights stage additions/removals, mode changes, approver changes, and parallel approval threshold changes. See `docs/WORKFLOW-TEMPLATE-COMPARISON-V37.md`.
"# ashkan-office" 
