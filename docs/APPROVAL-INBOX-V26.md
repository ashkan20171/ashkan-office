# Approval Inbox – Phase 3 v26

## UI additions

- Added a dedicated sidebar entry: «کارتابل تأیید».
- The page loads the authenticated user's active approval step through `GET /api/approvals/pending`.
- Each item shows letter number, subject, sequence, and submission date.
- The approver must enter a non-empty decision comment before either action is enabled.
- Approve and reject actions call the existing approval endpoints and refresh the inbox after success.
- Rejection messaging explains that later pending steps are cancelled by the API.

## Existing backend contract

This version uses the approval endpoints introduced in v25; it does not add or alter database tables or API contracts.

## Verification

The archive structure and source changes were inspected. A full Vite production build and .NET integration test run were not performed in this environment because project dependencies and the .NET SDK are not installed here. Run `npm ci && npm run build`, then restore/build/test the backend solution in Visual Studio or with .NET 10 SDK before deployment.
