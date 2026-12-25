# Approval Workflow Template Versioning — v35

## Scope

- Every successful template edit stores the previous configuration as an immutable version before applying the new configuration.
- Versions retain the template name, approver IDs, complete multi-stage JSON, note, actor ID, change type, and UTC timestamp.
- Authorized template owners and administrators can list versions.
- Restoring a version first snapshots the current configuration (`BeforeRestore`) and then restores the selected historical configuration. This preserves a reversible audit trail.
- Version records are deleted automatically when their parent template is deleted.

## API

- `GET /api/approval-templates/{id}/versions`
- `POST /api/approval-templates/{id}/versions/{versionId}/restore`

Both endpoints enforce the same owner-or-admin access rule as template management. Restore targets must belong to the requested template.

## SQLite compatibility

Startup creates `ApprovalWorkflowTemplateVersions` and its unique `(TemplateId, VersionNumber)` index using idempotent `IF NOT EXISTS` statements. No manual migration command is required for this additive table.

## Quality notes

The duplicate `Update` action and duplicate `approvalTemplatesApi.update` property found in the prior source were removed. Runtime API and .NET compilation still need to be executed in an environment with the .NET SDK and configured database; the front-end production build requires installed npm dependencies.
