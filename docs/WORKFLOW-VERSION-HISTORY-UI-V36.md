# Ashkan Office – Phase 3, v36

## Workflow template version history

- The workflow designer now loads a selected template's saved versions.
- Each version displays its number, name, change type, timestamp, and a compact stage summary.
- Users can restore a historical version after an explicit confirmation. The current configuration is archived as `BeforeRestore` before restoration.
- The versions endpoint returns parsed approver IDs and stage definitions for comparison in the UI.
- Restore validates that every historical approver is still active and has an eligible organizational role (or Admin). Invalid historical configurations are rejected with HTTP 409 rather than restored.

## API

`GET /api/approval-templates/{id}/versions` returns version metadata plus `approverIds` and `stages`.

`POST /api/approval-templates/{id}/versions/{versionId}/restore` restores a selected version and archives the current configuration first.

## Validation performed

- `node --check src/lib/api.js` passed.
- ZIP integrity checked with `unzip -t` after packaging.
- Full React build and .NET build/integration tests were not run in this environment (frontend dependencies and .NET SDK are unavailable).
