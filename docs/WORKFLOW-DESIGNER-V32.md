# Ashkan Office – Phase 32: Visual Workflow Designer

## Scope
This release adds a graphical multi-stage approval designer to the letter details view. It uses the multi-stage submit contract already exposed by the approvals API.

## Capabilities
- Add and remove up to 10 approval stages.
- Configure each stage as sequential (exactly one approver) or parallel (one or more approvers).
- Configure a per-stage parallel approval threshold.
- Select eligible approvers with cross-stage duplicate prevention.
- Preview the ordered stages and their modes before submission.
- Submit all stages in one request through `submitApprovalStages`.
- Validate stage completeness, unique approvers, the 30-person total limit, and parallel thresholds in the client; the API remains authoritative and validates again.

## API contract
`POST /api/letters/{letterId}/approvals/submit`

```json
{
  "stages": [
    { "approverIds": ["..."], "mode": "Sequential" },
    { "approverIds": ["...", "..."], "mode": "Parallel", "requiredApprovals": 2 }
  ],
  "note": "Review and approve"
}
```

The existing API enforces 1–10 stages, 1–10 approvers per stage, at most 30 unique approvers overall, one approver in each sequential stage, and a valid threshold for each parallel stage.

## Notes
- Eligible approvers must first be loaded from the existing permission-checked endpoint.
- This UI is available only while the letter has no approval steps; submitted workflows are immutable in this release.
- No database schema change is introduced.
- Runtime verification requires the project's npm dependencies and .NET SDK; those builds are not represented as completed by this source-only packaging step.
