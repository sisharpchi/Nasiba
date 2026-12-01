---
name: OpenSpec task
about: Track one task in a Nasiba change
title: ""
labels: ""
assignees: ""
---

## OpenSpec Change and Task Group

For example, launch-nasiba-mvp · G2 · 2.2.

## Outcome

What will a customer or another role be able to do when this issue is complete?

## Dependencies and Owner

- Name the responsible role and link each prerequisite issue. State which work can proceed independently.
- For a pending decision, give its D-number, owner and the step it blocks. For field verification, name the branch activity and the evidence needed.

## Delivery

- Suggested branch: `<type>/<task-name>`, for example `feat/branch-pickup-windows`
- Start from current `main`. Push the branch and open a PR describing the purpose, changes and evidence in English.
- Use `Refs #N` for partial work. Use `Closes #N` and tick the OpenSpec task in the PR that verifies every criterion. After green CI and resolved reviews, squash-merge, verify issue closure and automatic branch deletion, then update local `main`.

## Acceptance Criteria

- [ ] Describe the action, input and observable outcome for each relevant OpenSpec scenario.
- [ ] Identify the evidence needed for closure, such as a named CI job, two-device pickup result, reviewed mockup or redacted trial-shift record.
