# Ashkan Office — Multi-stage Approval Workflow (v31)

## What changed

- The approval submission endpoint now accepts an ordered `stages` array.
- Each stage has its own mode (`Sequential` or `Parallel`), approver list and parallel approval threshold.
- A sequential stage is represented by exactly one approver; define multiple sequential approvers as separate stages.
- A parallel stage can contain multiple approvers and has an independent threshold.
- Stage numbers are persisted in the existing `LetterApprovalSteps.Sequence` field; no new table or column is required.
- Only the first stage is notified on submission. The next stage is notified only after the current stage satisfies its approval rule.
- All pending approvers in the next stage are notified, not just the first row returned by the database.
- The legacy flat request (`approverIds`, `mode`, `requiredApprovals`) remains supported for compatibility.

## Request example

```json
{
  "note": "لطفاً طبق روال سازمان بررسی شود.",
  "stages": [
    { "mode": "Sequential", "approverIds": ["00000000-0000-0000-0000-000000000001"] },
    { "mode": "Parallel", "approverIds": ["00000000-0000-0000-0000-000000000002", "00000000-0000-0000-0000-000000000003"], "requiredApprovals": 2 },
    { "mode": "Sequential", "approverIds": ["00000000-0000-0000-0000-000000000004"] }
  ]
}
```

## Validation and limits

- 1–10 stages.
- 1–10 approvers per stage; 30 approvers maximum overall.
- Approver IDs must be unique across the workflow.
- Parallel threshold must be between 1 and the number of approvers in that stage.
- Sequential stages must contain exactly one approver.
- Every approver must be active and have an allowed organizational role or the global Admin role.
- Existing creator/Admin authorization and duplicate-submission protection remain enforced.

## Compatibility and verification

No schema change is introduced. Existing approval rows continue to use their existing sequence/mode/threshold fields. The browser API client exposes `submitApprovalStages` for clients that build multi-stage workflows. Full frontend/backend builds and integration tests must be run in a development environment with Node dependencies and the .NET SDK installed.
