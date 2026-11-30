# GitHub Issues, Pull Requests, and Releases

Nasiba's default branch is `main`. Create a separate branch from the latest `main` for each task. Link the issue from the corresponding task in `tasks.md` once assigned.

## Branch, Push, and Review

1. Name the branch `<type>/<task-name>`. Use a short lowercase task name with hyphens. Choose a prefix that describes the work, such as `feat/online-payment-qr-pickup`, `fix/expired-pickup-qr`, `docs/task-branch-workflow`, `test/shared-inventory`, `chore/development-toolchain`, `refactor/payment-state`, or `ci/github-actions-checks`.
2. Push the task branch to `origin` and open a pull request into `main`. Keep each PR focused on one task. If a task needs multiple PRs, record their order in the issue.
3. Describe why the change is needed, what changed, and how it was verified. Use the PR template and note any outstanding checks.
4. After review and required checks, squash merge and confirm the head branch was deleted by GitHub's **Automatically delete head branches** setting. If GitHub retains the branch, check for other open PRs that still use it before removing it. [GitHub branch cleanup](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/configuring-pull-request-merges/managing-the-automatic-deletion-of-branches)

- Use Conventional Commits for PR titles, for example `feat: reserve offers for pickup`.
- Use `Closes #N` when the PR completes the issue. Use a regular reference for partial work. Attach verification evidence and UI screenshots when applicable.
- Proposed GitHub ruleset for `main`: require PRs, passing checks, and resolved review threads, and use squash merge. Assign reviewers by area once team members are named.
- The founder decides when to distribute the pilot build or publish the landing page. Record the OpenSpec change, verification evidence, active settings, and rollback action in the release notes.

## GitHub Actions

| Check | When | Evidence |
| --- | --- | --- |
| OpenSpec | Every PR targeting `main` and every push to `main` | The `OpenSpec` job in [CI](../../.github/workflows/ci.yml) runs `validate --all --strict` with OpenSpec 2.2.0. |
| Flutter/Dart | Add with the mobile project and pinned SDK | Locked dependencies, Dart formatting, generated-file checks where applicable, `flutter analyze`, `flutter test --coverage`, and an Android debug build. Device pickup checks remain part of pilot verification. |
| .NET 10 | Add with the backend solution and test projects | Restore with the project's SDK, `dotnet format --verify-no-changes`, Release build, and tests. Run inventory, payment and refund, pickup timing, and concurrency integration tests with their test dependencies as they are added. |
| React | Add with the landing page and lockfile | Frozen or immutable install using the repository's package manager, lint, formatting and type checks where applicable, tests, production build, and browser smoke test. |
| Pilot release | When a pilot build is ready | Field checks for both offer types and release approval |

Track the three application jobs in [issue #2](https://github.com/sisharpchi/Nasiba/issues/2). Each application PR that adds its entry point should add a working CI job for that project. Record the first passing PR run and exact job name before making that check required. Use test fixtures without real credentials or customer data.
