# Department-scoped roles (v23)

Global Identity roles answer what a user can do across the application. Department-scoped roles describe the user's responsibility inside one specific department.

| Role | Intended responsibility |
|---|---|
| DepartmentManager | Department lead |
| DeputyManager | Deputy department lead |
| Supervisor | Team supervisor |
| Member | Standard department member |
| Viewer | Read-oriented department member |

## API

All routes require the `Users.Manage` policy.

- `GET /api/departments/{departmentId}/members/{userId}/role`
- `PUT /api/departments/{departmentId}/members/{userId}/role` body: `{ "roleName": "Supervisor" }`
- `DELETE /api/departments/{departmentId}/members/{userId}/role`

A user must be active and have a primary or secondary membership in the selected department. The assignment is unique per user and department. Assignment changes record actor and UTC timestamp.

## Important limitation

This version stores and manages scoped role assignments; it does not yet automatically translate these roles into authorization claims or enforce them on every letter/task query. That enforcement is a separate security phase and must be covered by integration tests before production use.

## Existing database upgrade

`EnsureCreated` does not add tables to an existing database. Back up the database, create a reviewed migration using the .NET 10 SDK against a copy, test both fresh and existing databases, then deploy. Never delete the production SQLite file to resolve a missing-table error.
