# Ashkan Office – Approval participant picker (v28)

## What changed
- Added `GET /api/letters/{letterId}/approvals/eligible-approvers`.
- The endpoint is restricted to the letter creator or an Admin and returns active users who hold a department manager, deputy manager, supervisor, or global Admin role.
- Added an ordered participant picker to the letter detail screen. The order in which people are selected becomes the sequential approval order.
- The picker supports up to ten unique participants and an optional submission note.
- Submission continues to use the existing approval workflow endpoint and existing database schema; no migration is introduced.

## API behavior
- Returns `404` when the letter does not exist.
- Returns `403` for users who are neither Admin nor the letter creator.
- Returns `409` if an approval flow has already been created for the letter.
- Returns only active, eligible approvers; final validation remains enforced by the submit endpoint.

## Validation notes
The source changes and ZIP integrity should be checked for this release. A full frontend build, backend build, and live API integration test require the project's Node.js dependencies, .NET SDK, and configured database, which may not be present in the packaging environment.
