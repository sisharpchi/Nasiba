# Contributing to Nasiba

1. Use an OpenSpec change to record the goal, observable requirements, workflow, and tasks that can be picked up individually. [OpenSpec guide](docs/engineering/specs.md)
2. Use a GitHub issue for each independently tracked task and record its dependencies. Group related tasks in OpenSpec. Assign work to roles until team members are named. [GitHub workflow](docs/engineering/git-and-releases.md)
3. Complete the issue on a short-lived branch and submit a PR. Verify the acceptance scenarios and include the evidence in the PR. [Testing](docs/engineering/testing.md)
4. Squash merge once the required CI checks pass and open review findings are resolved. Archive the change through OpenSpec once all task groups are complete.

Start with OpenSpec for changes to product behavior. A regular issue is sufficient for a fix that restores specified behavior, a typo, or a tooling change. Link behavior and business decisions to the [decision log](docs/DECISIONS.md).
