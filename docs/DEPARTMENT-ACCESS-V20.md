# Department access boundaries – v20

This release tightens department boundaries using the existing `AppUser.DepartmentId` field; it deliberately does not add schema objects or change `EnsureCreatedAsync`.

## Enforced behavior

- Non-Admin/non-Manager users see only their own department in `GET /api/departments`.
- Non-privileged users can assign a letter to an active user in their own department only.
- Non-privileged users can refer a letter to their own department only.
- Non-privileged users can assign a task only to an active user in their own department.
- Admin and Manager retain cross-department assignment behavior.
- Existing letter visibility rules remain in force: creator, direct assignee, or member of the assigned department.

## Important scope limitation

This is a first enforcement pass, not a complete hierarchical organization-wide ACL engine. It does not grant parent departments access to child departments, does not add per-user multi-department memberships, and does not add a department foreign key to tasks. Existing task reads remain limited to creator/assignee for ordinary users. Review every future endpoint for equivalent server-side filtering; hiding UI elements is not authorization.

## Verification

Build and run the API integration tests with the repository's .NET 10 SDK. Exercise at least two users in different departments and verify cross-department assignment returns 400/403 and no records are exposed. Admin/Manager cross-department operations should continue to work. No database migration is required by these changes.

## Phase 3 v21 – Department hierarchy safeguards

- Added `GET /api/departments/tree` for a nested department-tree response.
- Department updates now reject parent assignments that would create a cycle, including indirect cycles.
- Existing flat department endpoint and current `DepartmentId` storage remain unchanged; no schema migration is required.
- Non-privileged users receive only their own department node from the tree endpoint. Admin and Manager can view the full tree.

The tree endpoint is an organizational visualization endpoint; it does not grant descendant data access to ordinary users. Letter/task authorization remains governed by the existing v20 rules until separately expanded and integration-tested.
