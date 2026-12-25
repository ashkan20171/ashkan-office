# Approval Workflow Templates — v29

## What changed
- Added personal, reusable approval workflow templates.
- A template stores a name, an ordered list of approver user IDs, and an optional kickoff note.
- Letter creators can load their saved templates while setting up a new approval route.
- Applying a template re-checks every approver against the current eligible-approver list; stale/ineligible members are not silently submitted.
- API: `GET/POST /api/approval-templates` and `DELETE /api/approval-templates/{id}`.
- The API validates active users, eligibility (department manager/deputy/supervisor or system admin), unique IDs, and the 1–10 approver limit.

## Persistence and upgrade
The application currently uses `EnsureCreatedAsync` rather than a complete EF migration chain. Startup therefore applies an idempotent SQLite `CREATE TABLE IF NOT EXISTS` patch for `ApprovalWorkflowTemplates` and its unique owner/name index. Existing approval data is not modified.

## Security
Templates are private to their owner. System administrators can view and delete templates across owners. Creating a template requires an authenticated user and server-side validation of each approver. Templates are only presets; each letter's approval submission still passes through the existing letter-creator/admin authorization and approver validation.

## Verification limits
The archive can be structurally checked here, but frontend build, .NET build, and live SQLite/API integration tests require the project dependencies and runtime environment.
