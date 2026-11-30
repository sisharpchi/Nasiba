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

## GitHub Actions Plan

| Check | When | Evidence |
| --- | --- | --- |
| OpenSpec | On documentation or specification changes and on `main` | `validate --all --strict` with pinned OpenSpec 2.2.0 |
| Flutter | Once the mobile project and toolchain exist | Formatting checks, analysis, tests, and pickup verification on a pilot device |
| .NET 10 | Once the backend exists | Restore, build, and tests, including integration coverage for inventory, online payment and refund events, pickup timing, and concurrent orders |
| React | Once the landing page exists | Lockfile-based install, lint, test, build, and browser smoke test |
| Pilot release | When a pilot build is ready | Field checks for both offer types and release approval |

Add each check by its exact job name to the GitHub ruleset once the job runs successfully. Use test fixtures without real credentials or customer data.
