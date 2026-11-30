# GitHub Issues, Pull Requests, and Releases

Nasiba's default branch is `main`. Use a short-lived branch per issue, such as `42-batch-offers`. Keep each PR focused on one outcome. If the issue needs multiple PRs, record their order in the issue. Link the issue from the corresponding task in `tasks.md` once assigned.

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
