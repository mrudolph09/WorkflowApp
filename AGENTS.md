# Agentic SDLC and Spec-Driven Development

Kiro-style Spec-Driven Development on an agentic SDLC

## Repository Overview

**Workflow** is a Windows desktop app (WPF, .NET 8, C# 12) that drives AI coding agents through a fixed five-phase pipeline per task. Each task gets its own tab with an embedded terminal: a ConPTY session rendered in WebView2. The app launches the agent CLI in that terminal, pastes the phase prompt, and treats the phase as finished when its artifact files appear on disk. The UI is German-only.

### Phase pipeline (`Workflow/Models/PhaseCatalog.cs`)

| Phase          | UI label        | Launcher                   | Prompt                     | Completion rule     |
|----------------|-----------------|----------------------------|----------------------------|---------------------|
| Specification  | Spezifikation   | `yo`                       | `initial_prompt.md`        | `FilesExist`        |
| Simplifier     | Vereinfachen    | `yo`                       | `simplifier_prompt.md`     | `FilesExist`        |
| Review         | Review          | `codex --yolo --no-daemon` | `review_prompt.md`         | `FilesExist`        |
| ResolveReview  | Review umsetzen | `yo`                       | `resolve_review_prompt.md` | `AllContentChanged` |
| Implementation | Implementierung | `yo`                       | `implementation_prompt.md` | `FilesExist`        |

The implementation phase can optionally run in **subtask mode**: the plan is split into ordered subtasks, which are tracked in a ledger in a separate repo and each run in a fresh agent session. The spec for this mode is `.kiro/specs/workflow-extension/`.

### Layout

| Path                      | Contents                                                                                       |
|---------------------------|------------------------------------------------------------------------------------------------|
| `Workflow/`               | The app (MVVM with CommunityToolkit.Mvvm, MaterialDesignThemes + MahApps.Metro)                |
| `Workflow/Services/`      | Orchestrator, artifact watcher, auto-answer, desktop jobs, task state/recovery, Codex updater  |
| `Workflow/Models/`        | Phase catalog, task/subtask state, ledger, scheduler, paths, open-gate items                   |
| `Workflow/Terminal/`      | ConPTY session and shell locator (Win32 P/Invoke under `Native/`)                              |
| `Workflow/Prompt/`        | Phase prompt templates (`*.md`), copied to `bin\` at build                                     |
| `Workflow/Assets/`        | `autoanswer.rules.json`, terminal web assets, icon                                             |
| `Workflow/verify.ps1`     | Full automated gate (build + tests + contract checks); a skipped check is NOT a passed check   |
| `Workflow.Tests/`         | xUnit + Xunit.StaFact tests with hand-written fakes in `Fakes/`                                |
| `tools/GenerateIcon/`     | One-off generator for `workflow.ico`                                                           |
| `docs/`, `plans/`         | Superpowers specs/plans/reviews and planning-with-files history                                |
| `.kiro/specs/`            | Kiro spec `workflow-extension` (requirements, design, tasks)                                   |
| `deliver.bat`             | Builds Release and robocopies it to `C:\Program Files\Workflow` (elevated)                     |

### Build, test, deploy

- `dotnet build Workflow.sln` / `dotnet test Workflow.Tests`. The `Workflow/.roslyn` file, imported by `Directory.Build.props`, sets `AnalysisMode=All` with **warnings as errors**. Suppressions are listed in `Directory.Build.props` along with their reasons.
- Every build increments `Workflow/build.number`. The window shows the resulting version `1.0.N`. There is no installer; the app is deployed by copying files with `deliver.bat`.
- Don't use `ConfigureAwait(false)` (CA2007 is suppressed): WPF continuations must resume on the UI thread.

### Not source: never commit

Top-level folders whose names start with `WF_` or `Workflow_` (any capitalization, for example `WF_QUEUE/` or `workflow_border/`) are per-feature evidence and scratch folders: copied sources, logs, `.trx` files, patches. The same goes for `*.stackdump` crash files. Keep all of these out of commits.

## Project Memory
Project memory keeps persistent guidance (steering, specs notes, component docs) so Codex honors your standards each run. Treat it as the long-lived source of truth for patterns, conventions, and decisions.

- Use `.kiro/steering/` for project-wide policies: architecture principles, naming schemes, security constraints, tech stack decisions, api standards, etc.
- Use local `AGENTS.md` files for feature or library context (e.g. `src/lib/payments/AGENTS.md`): describe domain assumptions, API contracts, or testing conventions specific to that folder. Codex auto-loads these when working in the matching path.
- Specs notes stay with each spec (under `.kiro/specs/`) to guide specification-level workflows.

## Project Context

### Paths
- Steering: `.kiro/steering/`
- Specs: `.kiro/specs/`

### Steering vs Specification

**Steering** (`.kiro/steering/`) - Guide AI with project-wide rules and context
**Specs** (`.kiro/specs/`) - Formalize development process for individual features

### Active Specifications
- Check `.kiro/specs/` for active specifications
- Use `$kiro-spec-status [feature-name]` to check progress

## Development Guidelines
- Think in English, generate responses in English. All Markdown content written to project files (e.g., requirements.md, design.md, tasks.md, research.md, validation reports) MUST be written in the target language configured for this specification (see spec.json.language).

## Minimal Workflow
- Phase 0 (optional): `$kiro-steering`, `$kiro-steering-custom`
- Discovery: `$kiro-discovery "idea"` — determines action path, writes brief.md + roadmap.md for multi-spec projects
- Phase 1 (Specification):
  - Single spec: `$kiro-spec-quick {feature} [--auto]` or step by step:
    - `$kiro-spec-init "description"`
    - `$kiro-spec-requirements {feature}`
    - `$kiro-validate-gap {feature}` (optional: for existing codebase)
    - `$kiro-spec-design {feature} [-y]`
    - `$kiro-validate-design {feature}` (optional: design review)
    - `$kiro-spec-tasks {feature} [-y]`
  - Multi-spec: `$kiro-spec-batch` — creates all specs from roadmap.md in parallel by dependency wave
- Phase 2 (Implementation): `$kiro-impl {feature} [tasks]`
  - Without task numbers: autonomous mode (subagent per task + independent review + final validation)
  - With task numbers: manual mode (selected tasks in main context, still reviewer-gated before completion)
  - `$kiro-validate-impl {feature}` (standalone re-validation)
- Progress check: `$kiro-spec-status {feature}` (use anytime)

## Skills Structure
Skills are located in `.agents/skills/kiro-*/SKILL.md`
- Each skill is a directory with a `SKILL.md` file
- Use `/skills` to inspect currently available skills
- Invoke a skill directly with `$kiro-<skill-name>`
- `kiro-review` — task-local adversarial review protocol used by reviewer subagents
- `kiro-debug` — root-cause-first debug protocol used by debugger subagents
- `kiro-verify-completion` — fresh-evidence gate before success or completion claims
- **If there is even a 1% chance a skill applies to the current task, invoke it.** Do not skip skills because the task seems simple.

## Collaboration Modes (Optional)
Enable collaboration modes in `~/.codex/config.toml` to let Codex choose focused execution modes for longer tasks:

```toml
[features]
collaboration_modes = true
```

## Multi-Agent (Experimental)
If multi-agent is available, use it to parallelize independent research and validation within skills. Enable in `~/.codex/config.toml`:

```toml
[features]
multi_agent = true
```

Skills with "Parallel Research" sections list independent work items that benefit from sub-agent spawning when this feature is active.

## Development Rules
- 3-phase approval workflow: Requirements → Design → Tasks → Implementation
- Human review required each phase; use `-y` only for intentional fast-track
- Keep steering current and verify alignment with `$kiro-spec-status`
- Follow the user's instructions precisely, and within that scope act autonomously: gather the necessary context and complete the requested work end-to-end in this run, asking questions only when essential information is missing or the instructions are critically ambiguous.

## Steering Configuration
- Load entire `.kiro/steering/` as project memory
- Default files: `product.md`, `tech.md`, `structure.md`
- Custom files are supported (managed via `$kiro-steering-custom`)
