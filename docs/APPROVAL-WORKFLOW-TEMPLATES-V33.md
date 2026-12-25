# Ashkan Office – Phase 3 / v33

## Reusable multi-stage approval templates

This release upgrades approval templates from a flat approver list to a reusable workflow definition.

### Included
- Persist up to 10 ordered stages per template.
- Each stage stores its mode (`Sequential` or `Parallel`), approver IDs, and parallel approval threshold.
- Validate unique approvers across the whole workflow (maximum 30), active users, and organizational approval eligibility on the server.
- Load a saved workflow into the visual designer and revalidate current approver eligibility before submission.
- Preserve legacy templates: a template without stage data is interpreted as a single sequential stage using its existing approver list.
- Additive SQLite schema patch for `WorkflowStagesJson`; existing template rows receive the default empty JSON array.

### API
`POST /api/approval-templates` accepts `name`, `stages`, `approverIds` (compatibility field), and `note`. Each stage contains `approverIds`, `mode`, and optional `requiredApprovals`.

`GET /api/approval-templates` returns both legacy `approverIds` and the structured `stages` array. Existing delete behavior is unchanged.

### Compatibility and validation
The schema update is additive and idempotent. Existing single-stage templates remain readable. Build and live API tests must be run in an environment with the .NET SDK, configured SQLite database, and frontend dependencies.
