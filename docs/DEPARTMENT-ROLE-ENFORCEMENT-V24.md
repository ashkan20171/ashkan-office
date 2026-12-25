# Department role enforcement – v24

## Changes
- Letter visibility and internal recipient validation recognize both the primary department and `UserDepartmentMemberships`.
- Task assignment permits an ordinary user to assign a task only to an active user who shares at least one of the actor's departments (primary or secondary). Admin and Manager retain global scope.
- The `Viewer` role is explicitly read-only for letter state transitions.
- Attachment deletion is allowed to the uploader, global privileged users, or a DepartmentManager/DeputyManager/Supervisor of the letter's assigned department.

## Important limitations
- This is not a complete ABAC/RBAC permission matrix. Refer, create, update, reporting, and all query paths still require a systematic authorization audit.
- Existing databases still use `EnsureCreated`; do not delete the database. Existing installations need a separately tested migration for the membership and department-role tables before relying on these features.
- Build and integration tests must be run with .NET 10 SDK against a disposable copy of the database before deployment.
