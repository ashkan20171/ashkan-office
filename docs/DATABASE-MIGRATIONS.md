# SQLite / EF Core migration adoption – Ashkan Office

## Scope of this release

Version 11 adds EF Core design-time tooling and a repeatable migration-generation script. It deliberately does **not** claim that a baseline migration has already been generated or applied. This delivery environment does not contain the .NET 10 SDK, so generating and compiling a trustworthy migration snapshot here is not possible.

The runtime startup remains on `EnsureCreatedAsync()` in this release. Do not switch it to `MigrateAsync()` until a generated migration has been reviewed and the existing-database adoption procedure below has been tested on a copy.

## Generate the initial migration on a .NET 10 development machine

Open PowerShell in the repository root:

```powershell
.\tools\Generate-EfCoreMigration.ps1 -MigrationName InitialCreate
```

The script restores and builds the API before invoking `dotnet ef`. The design-time factory creates `OfficeDbContext` directly; it does not start the web host, call `EnsureCreated`, or seed demo data.

Review the generated files under `backend/src/Ashkan.Office.Api/Data/Migrations`. Confirm all Identity tables, application tables, indexes, unique constraints, foreign keys, delete behaviors, and SQLite table-rebuild operations. Commit the generated migration and model snapshot to source control.

## Fresh database

After the migration is reviewed and committed, change the startup initializer to `await db.Database.MigrateAsync();` and verify that a brand-new empty database is created correctly. Run the full API integration suite before deployment.

## Existing database created by EnsureCreated

An `EnsureCreated` database normally has the application schema but no `__EFMigrationsHistory` entry. Running `Migrate` directly against it can attempt to create tables that already exist. **Do not run `Migrate` blindly and do not delete the database.**

1. Stop the API and make two independent copies of the SQLite database. Keep one untouched rollback copy.
2. Restore the second copy into an isolated test environment. Run `PRAGMA integrity_check;` and record the result.
3. Compare the existing schema with the generated `InitialCreate` migration: every table, column, nullability, default, index, unique constraint, foreign key, and Identity object must match. Compare `sqlite_master` and `PRAGMA table_info/index_list/foreign_key_list` output; account for SQLite provider-generated naming.
4. If there are schema differences, do not baseline. Create a follow-up migration that safely upgrades the copied database, test it, and only then plan production rollout.
5. Only after an exact schema match is established, adopt the existing schema as the initial migration baseline by recording the generated migration ID in `__EFMigrationsHistory` on the test copy. This is a controlled baseline operation, not a schema migration; it must be documented and backed up. Do not copy a guessed migration ID or execute an unreviewed SQL statement.
6. Start the migration-enabled build against the test copy. Verify `GetPendingMigrationsAsync()` is empty, run application smoke tests, create a new backup, stop the API, and test restore.
7. Repeat the proven procedure during a maintenance window with a verified rollback plan.

## Operational requirements

- Never test migration adoption against the only copy of production data.
- Back up the SQLite file and attachment storage together; the database alone does not contain uploaded file bytes.
- Ensure no process is writing to the database during offline copy/restore operations.
- Keep the existing `EnsureCreated` startup behavior until the baseline and rollout are verified.
- Run `dotnet build`, migration script generation, fresh-database migration tests, existing-database baseline tests, and API integration/security tests on the target .NET 10 environment.

## Version 15 – non-destructive baseline inspection

Before generating or adopting an initial migration, create an inspection snapshot from a **copy** of the real database. Stop the API during the maintenance window if possible, and ensure the attachment directory is separately backed up. On Windows with `sqlite3.exe` available:

```powershell
.\tools\Prepare-MigrationBaseline.ps1 `
  -DatabasePath .\backend\src\Ashkan.Office.Api\App_Data\ashkan-office.db `
  -OutputDirectory .\artifacts\migration-baseline
```

The script uses SQLite's `.backup` command (so WAL data is included), runs `PRAGMA integrity_check`, exports the schema, records the table list and SHA-256, and reports whether `__EFMigrationsHistory` exists. It does not modify the source database, create a migration, or write migration history. Keep the report, snapshot, and schema export together as review evidence. Compare this evidence with the generated EF Core migration before any baseline adoption. This is a preparation/inspection step, not proof that the current schema matches the EF model.

### Version 15 release gate

- [ ] Verify the snapshot integrity is `ok`.
- [ ] Review every table and schema object against the generated `InitialCreate` migration.
- [ ] Review column definitions, indexes, unique constraints, foreign keys, defaults, and Identity tables.
- [ ] Generate migrations using the .NET 10 SDK and review both `Up()` and `Down()`.
- [ ] Test a fresh database and an existing `EnsureCreated` database copy independently.
- [ ] Only after passing both tests, plan the controlled startup change to `MigrateAsync()`.

Do not baseline a live database solely because the table names appear to match. Do not remove `EnsureCreatedAsync()` until these release gates have been completed.
