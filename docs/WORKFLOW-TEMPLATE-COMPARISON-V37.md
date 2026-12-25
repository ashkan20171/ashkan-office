# Ashkan Office – Phase 3, v37

## Workflow template comparison

- Added an in-place comparison action to each saved template version.
- Compares the selected historical snapshot against the workflow designer's current unsaved state.
- Shows template-name changes, added/removed stages, stage mode changes, approver membership changes, and parallel approval-threshold changes.
- Stage comparisons are read-only; comparison does not mutate or restore either configuration.
- Approver names are resolved from the currently loaded eligible-approver list. If an approver is no longer in that list, the comparison displays their identifier rather than inventing a name.

## Validation

- JSX source changes were inspected and targeted strings were checked.
- Full Vite build/browser validation and .NET build/integration tests were not run in this environment.
