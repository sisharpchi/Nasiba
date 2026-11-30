# OpenSpec Workflow

| Path | Purpose |
| --- | --- |
| docs/SPEC.md and docs/DECISIONS.md | Product scope, business rules, and decisions |
| openspec/changes/<change>/proposal.md | Why the change is needed, what changes, and its impact |
| openspec/changes/<change>/design.md | Workflows, exceptions, rules, and handover conditions |
| openspec/changes/<change>/specs/ | Proposed requirements and changes to existing requirements |
| openspec/changes/<change>/tasks.md | Issue groups, dependencies, owners, and verification |
| openspec/specs/ | Current behavior built from archived changes |

The MVP plan is in [launch-nasiba-mvp](../../openspec/changes/launch-nasiba-mvp/proposal.md). Active changes describe planned behavior. Archived specifications describe current behavior.

## Local Commands

Run these in PowerShell from the repository root. [OpenSpec CLI](https://github.com/Fission-AI/OpenSpec/blob/main/docs/cli.md)

```powershell
$env:OPENSPEC_TELEMETRY = '0'
npx --yes --package '@fission-ai/openspec@2.2.0' openspec list
npx --yes --package '@fission-ai/openspec@2.2.0' openspec validate --all --strict
```

Start a change by asking Codex in plain language or using `$openspec-propose` if the skill is installed locally. Review the proposal and split it into issues. Implement the assigned task group directly or use `$openspec-apply-change`. Run strict validation and use `$openspec-archive-change` once all groups are complete. The same workflow is available through Markdown and the CLI. [OpenSpec for Codex](https://github.com/Fission-AI/OpenSpec/blob/main/docs/supported-tools.md)

Use `### Requirement:`, `SHALL` or `MUST`, and `#### Scenario:` with `WHEN` and `THEN`. Describe an observable outcome for each important race condition, permission boundary, or cutoff. Identify test fixture values in the design document.
