# Codex, Skills, Plugins, and Tools

## Core Tooling

| Tool | How Nasiba uses it | Status |
| --- | --- | --- |
| Codex and AGENTS.md | Turn product ideas into specifications, plan, implement, test, and review | Primary workflow |
| OpenSpec CLI 2.2.0 | Requirement deltas, task plans, strict validation, and archiving | Runs via npx. Project configuration is versioned. |
| OpenSpec skills for Codex | Propose, apply, and archive changes. Plain prompts and the CLI also work. | Optional local setup |
| Graphify | Query a local knowledge graph of Nasiba source and planning documents | Project-scoped Codex skill. Generated outputs stay local. |
| GitHub Issues, PRs, and Actions | Divide work, review, capture verification evidence, and release | OpenSpec CI runs on PRs and pushes to `main`. Application checks ship with their projects. |
| Flutter plugin and Dart MCP | Analyzer, widget inspector, device hot reload, and package information | Tools are available in the Codex session for use once the Flutter project exists. |
| .NET agent skills and Microsoft Learn | Official .NET 10 and ASP.NET Core guidance, test runner, and MSBuild checks | Available in the Codex session |
| React skill and Playwright | Build and verify the landing page on mobile and desktop | Available in the Codex session |
| Figma or design skill | Produce offer cards and landing page mockups using the Nasiba design profile | Optional during design. Review the mockups against the profile. |

## Development Toolchain

The agreed application stack is recorded in [D02 and D09](../DECISIONS.md). The table records what is selected today and what each scaffold must pin when its work starts.

| Area | Baseline | Record when the scaffold lands |
| --- | --- | --- |
| Mobile | Flutter stable with its bundled Dart SDK. Local version check on December 1, 2026 reported Flutter 3.50.1 and Dart 3.14.0. | Resolve the Flutter version in D09. Pin Flutter for local development and CI, record the bundled Dart and Android build tool versions, and commit `pubspec.lock`. |
| Backend | .NET SDK 10.0.404 in [`backend/global.json`](../../backend/global.json), `net10.0`, and xUnit via VSTest. The `.NET 10` job installs the same SDK. | Record integration test services when tests begin to use them. |
| Landing page | React. | Resolve the React version in D09. Record the React and Node.js versions, package manager and version, build and test tools, and the committed lockfile. |
| OpenSpec CI | GitHub Actions `ubuntu-latest`, Node.js 24, OpenSpec CLI 2.2.0. The workflow pins `actions/checkout` and `actions/setup-node` to v7 commit SHAs. | Record the exact application check names and first passing PR runs in [issue #2](https://github.com/sisharpchi/Nasiba/issues/2). The workflow is the source for CI runner, action, and tool versions. |

To check a local installation, run `flutter --version`, `dotnet --list-sdks`, `node --version`, and `npm --version`. Use the project SDK pins once the scaffolds exist. See the [CI workflow](../../.github/workflows/ci.yml) and [verification policy](git-and-releases.md#github-actions).

## Local Verification

Run the same strict OpenSpec check as CI from the repository root.

```powershell
$env:OPENSPEC_TELEMETRY = '0'
npx --yes --package '@fission-ai/openspec@2.2.0' openspec validate --all --strict
```

Run each application command set from the directory containing its manifest or solution once the scaffold exists. The scaffold PR records any project-specific commands and required services or SDKs alongside the CI job.

**Flutter/Dart.** Use the Android SDK selected by the project for the debug build. Add a generated-file check when the project uses code generation.

```powershell
flutter pub get --enforce-lockfile
dart format --output=none --set-exit-if-changed .
flutter analyze
flutter test --coverage
flutter build apk --debug
```

**.NET 10.** Use the project SDK. Start any services required by the integration tests before running the test suite.

```powershell
dotnet restore
dotnet format --verify-no-changes --no-restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
```

**React.** The commands below illustrate the npm workflow. Use the frozen install command for the selected package manager and the scripts declared in `package.json`. Wire the browser smoke test to the production build. Include format and type checks when those tools are configured.

```powershell
npm ci
npm run format:check
npm run lint
npm run typecheck
npm test
npm run build
npm run test:smoke
```

## Skills by Task

- **Mobile.** Use the relevant Flutter/Dart skill, such as responsive layout, localization, or widget testing. Dart MCP provides diagnostics and device state.
- **Backend.** Use `dotnet:csharp-expert`, with `dotnet-aspnetcore:dotnet-webapi` and `dotnet-test:run-tests` as needed. For version-specific questions, use Microsoft Learn or official .NET documentation.
- **Landing page.** Use `react-expert`, and `web-design-guidelines` and Playwright as needed. Use the Figma tools when work depends on an existing or external Figma file.
- **Final review.** Use Codex to review against the specification and acceptance scenarios. Make verification reproducible locally and in CI.

Codex and OpenSpec cover the planning role that Superpowers served in Vasl. Record requirements, keep issues small, and capture test and review evidence.

## Local OpenSpec Skills

Node.js 22.20.0 or later and npm/npx are required. From the repository root:

```powershell
$env:OPENSPEC_TELEMETRY = '0'
npx --yes --package '@fission-ai/openspec@2.2.0' openspec init --tools codex --scope project --profile core --no-animation
```

With OpenSpec 2.2.0 and project scope, skills go into `.agents/skills/`. In Codex Desktop, select a skill from the Skills panel or continue with a plain prompt. Leave generated local skill files and personal plugin or MCP settings out of commits. Shared rules live in AGENTS.md and the OpenSpec configuration.

## Local Graphify

From the repository root, install the official `graphifyy` package through uv and register the project-scoped Codex skill:

```powershell
uv tool install graphifyy==0.9.110
graphify install --project --platform codex
```

In Codex, run `$graphify .` to build the graph and `$graphify . --update` after changing product or OpenSpec documents. The Graphify CLI can query the result from PowerShell:

```powershell
graphify query "reservation payment pickup QR"
graphify update .
```

`graphify update .` refreshes structural code relationships locally. The skill handles document extraction. The graph, report, HTML, and cache live under the ignored `graphify-out/` directory. `.graphifyignore` excludes generated builds, agent tooling, and sensitive file patterns. `.graphifyrc` keeps planning documents visible in queries. [Graphify documentation](https://github.com/Graphify-Labs/graphify)

Official references. [OpenSpec](https://github.com/Fission-AI/OpenSpec) · [Flutter AI tools](https://docs.flutter.dev/ai/get-started) · [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) · [React](https://react.dev/learn) · [Playwright](https://playwright.dev/docs/intro) · [GitHub Actions](https://docs.github.com/en/actions/concepts/workflows-and-actions/workflows)
