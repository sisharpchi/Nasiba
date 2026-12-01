# Working with Codex on Nasiba

Codex helps analyze the product, prepare OpenSpec changes, implement work through issues and pull requests, test, and review. The founder owns scope, commercial terms, and pilot decisions.

1. Read the [product specification](docs/SPEC.md), [decision log](docs/DECISIONS.md), and relevant OpenSpec change. If an issue exists, check its task group and acceptance criteria.
2. Update the relevant documents during planning. Keep implementation within the agreed task scope. If you find a requirements conflict, describe the user impact and record the correction in the relevant specification and decision entry.
3. Verify reservation, inventory, expiry, branch permissions, and payment behavior against the relevant OpenSpec scenarios. Where practical, write a test that exposes the missing behavior before implementation. Report the checks and tests you ran in the PR.
4. Tick completed task checkboxes in the same PR once you have verification evidence. State which scenarios still lack tests or device verification.
5. Keep personal data, tokens, point-of-sale credentials, and real customer information out of commits. Use synthetic data in UI examples.
6. Use a separate `<type>/<task-name>` branch for each task. Push it to `origin` and open a PR to `main` with the issue, purpose, changes, and verification evidence. Confirm that GitHub deletes the head branch after merge. [GitHub workflow](docs/engineering/git-and-releases.md)
7. Follow the authorization given for creating issues, pushing changes, opening or merging PRs, releasing, and publishing. Prepare drafts and tasks in the repository during local planning.

The stack is Flutter/Dart, .NET 10, and a React landing page. See [Codex and tooling](docs/engineering/tooling.md). Repository documentation, OpenSpec artifacts, and GitHub templates are in English. Product UI language is tracked separately in the [decision log](docs/DECISIONS.md).

## Graphify

For codebase questions, use `graphify query "<question>"` when `graphify-out/graph.json` is available. Use `graphify path` or `graphify explain` for focused questions. Verify decisions and requirements in their source files, particularly when the graph may be stale.

Use the `$graphify` skill for a full build or for changes to planning documents. Use `graphify update .` for a local AST refresh after source-code changes. See [local Graphify setup](docs/engineering/tooling.md#local-graphify).
