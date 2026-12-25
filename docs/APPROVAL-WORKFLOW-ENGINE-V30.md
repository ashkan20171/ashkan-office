# Approval Workflow Engine – v30

## Scope
Version 30 extends letter approval submission with sequential and parallel modes.

- Sequential (default): one approver per sequence, activated in order.
- Parallel: all selected approvers share sequence 1 and are notified together.
- Parallel quorum: `RequiredApprovals` is validated between 1 and the selected approver count. Once quorum is reached, remaining pending members of that parallel group are cancelled.
- A rejection cancels all remaining pending steps for the letter.
- Existing records remain sequential through additive SQLite defaults (`Mode=Sequential`, `RequiredApprovals=1`).

## API
`POST /api/letters/{letterId}/approvals/submit` accepts `approverIds`, `note`, optional `mode` (`Sequential` or `Parallel`), and optional `requiredApprovals`. Omitting mode preserves sequential behavior.

## Database compatibility
Startup applies additive SQLite column patches and replaces the old unique `(LetterId, Sequence)` index with `(LetterId, Sequence, ApproverId)` so parallel group members can share a sequence. Existing approvals keep their sequence and receive safe defaults.

## Verification
Static source review and ZIP integrity checks only. Run the backend integration tests and frontend production build in an environment with the .NET SDK and npm dependencies before deployment.
