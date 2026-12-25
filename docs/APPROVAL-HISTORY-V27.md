# Ashkan Office — Phase 27: Approval History

## Delivered
- Letter details now request the approval-step history from `GET /api/letters/{id}/approvals`.
- Approval steps are ordered by sequence and displayed as a visual timeline.
- Persian labels distinguish Pending, Approved, Rejected, and Cancelled decisions.
- Approver name, step number, available decision/creation timestamp, and decision comment are shown.
- Approval-history loading failures are isolated from the main letter, department, and attachment requests; the rest of the detail page remains usable.
- Existing approval inbox and decision endpoints are unchanged.

## Notes and limitations
- This phase consumes the approval-history endpoint introduced in Phase 25; it does not add database tables or API endpoints.
- The endpoint response is expected to contain an array (or an `items`/`steps` array) with `sequence`, `approverName`, `decision`, `comment`, `createdAtUtc`, and `decidedAtUtc` fields.
- No frontend build, backend build, or live API test is claimed unless run in an environment with the required dependencies and .NET SDK.
