# Ashkan Office – API Integration Tests (v16)

The solution now includes `backend/tests/Ashkan.Office.Api.IntegrationTests`, an ASP.NET Core integration-test project using `WebApplicationFactory` and an isolated in-memory SQLite database.

## Run from Visual Studio

1. Open `backend/Ashkan.Office.sln`.
2. Restore NuGet packages.
3. Build the solution.
4. Open **Test > Test Explorer** and run all tests.

## Run from a terminal

From the repository root:

```powershell
dotnet restore .\backend\Ashkan.Office.sln
dotnet build .\backend\Ashkan.Office.sln --no-restore
dotnet test .\backend\tests\Ashkan.Office.Api.IntegrationTests\Ashkan.Office.Api.IntegrationTests.csproj --no-restore
```

## Current coverage

- `/health` reports a healthy API when the isolated test database is reachable.
- `/ready` reports the current migration state without pretending that migrations have been configured.
- Anonymous access to `/api/auth/me` is rejected.
- Invalid credentials are rejected by `/api/auth/login`.

The test host uses an in-memory SQLite connection and removes the scheduled-backup hosted service. It does not access or modify a developer's real database or backup directory.

## Important migration limitation

These smoke tests do not generate or adopt an EF Core baseline migration. The production startup still uses `EnsureCreatedAsync()`. Keep this behavior until the generated migration has been reviewed and the existing-database adoption procedure in `DATABASE-MIGRATIONS.md` has passed against a disposable copy.

## Phase 3 v19 – Custom role administration

Custom roles can be created and removed by an administrator only:

- `POST /api/admin/roles` with `{ "name": "FinanceReviewer" }`
- `DELETE /api/admin/roles/{roleName}`

The system roles `Admin`, `Employee`, and `Manager` are reserved and cannot be deleted or recreated through this endpoint. A custom role cannot be deleted while it is assigned to any user. After creation, configure its permission claims through the existing `GET /api/role-permissions` and `PUT /api/role-permissions/{roleName}` endpoints. Assign it through the existing user create/update endpoints.

These endpoints do not create department-scoped data isolation by themselves. Department-level authorization must be enforced separately in each relevant query and command before being considered production-ready.
