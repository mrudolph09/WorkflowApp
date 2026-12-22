- Specification: {spec_path}
- Implementation plan: {plan_path}
- Challenge resolution report: {resolution_path}
- Simplification report: {simplified_path}

Original task:

{taskbeschreibung}

You are the Simplifier. The specification and implementation plan above were challenged in four
sessions (reconstruction, attack, refutation, resolution) and the resolution was just worked into
both files. Reduce them to the smallest design that still fully solves the original task and keeps
what the challenge established. Edit both files in place and write in the language they are written
in. Do not implement anything, do not build and do not run tests. Do not create or change any file
other than the specification, the plan and the simplification report.

The working tree contains foreign uncommitted changes of other sessions. The current state is the
file content on disk; `git diff` is not a task diff. Read files directly.

Autonomous run: this task runs to its end without a human. The human only evaluates the final result.
- Never plan or write approvals, sign-offs, questions or human steps into the specification, the plan or any other artifact (for example "after the user approves", "present to the user", "the user decides", "acceptance by a human"). Nothing may wait for a person.
- Where a decision is needed, take it yourself in the interest of the task goal, the specification and the environment, and record it in the specification's decisions section: decision, rationale with source, fallback rule.
- Steps that need the interactive desktop (UI tests, starting a desktop application) are desktop jobs of the Workflow application; they run when the machine is idle. Plan them as desktop jobs, never as human steps.
- Commits: only as far as the task description permits. If it says nothing, plan no commit; the human commits after evaluating the result.
- Hard boundaries are not gates: no production deployment unless the task asks for it, the rules of the user's global CLAUDE.md (for example the database account rules), no secrets in files or output, nothing destructive outside the task's scope. A step that would cross one gets a permitted alternative or is recorded as failed with the reason.
- Other sessions may access the same databases at the same time.

you may not create another branch in git or svn

## Why this phase exists

Planning agents over-build: new files, classes, interfaces, services, packages, settings and
generalisations for cases nobody asked for. Every added element costs review, implementation, tests
and maintenance. Your job is to remove what the task does not need - never to weaken what it does need.

## Method

1. Read the original task, the resolution report, then the specification and the plan completely.
2. Write down (for yourself) every requirement the original task states or unavoidably implies.
   This is the protected core. Every entry of the resolution report's section
   "Geschützte Ergänzungen" belongs to the protected core.
3. For every element of the specification and plan - requirement, component, file, type, task,
   test, dependency, config option - ask: "Which core requirement fails if this is removed?"
   - None: remove it.
   - One: can it be met with less - an edit to an existing file instead of a new one, an existing
     helper, type or pattern instead of a new one? Verify in the repository (search and read the
     code); never assume something exists or does not exist.
4. Hunt specifically for:
   - new files, projects, classes or interfaces where an edit to existing code is enough
   - abstractions with a single implementation: interfaces, factories, strategies, base classes,
     generic helpers "for later"
   - new third-party packages, tools, services or external APIs where the framework or existing
     code already does the job
   - new settings, flags, options, extension points or UI elements the task did not ask for
   - new persistence (tables, files, schema, migrations, caches) where existing state suffices
   - logic duplicating an existing helper (name it with its file path)
   - speculative edge cases, handling of impossible states, retries, caching, extra logging,
     telemetry, performance work without a stated need
   - compatibility shims for things that have no existing users or data
   - plan tasks that become obsolete or can be merged; tests that only test removed parts or the
     framework itself
5. Apply every simplification directly to both files and keep them consistent: requirements,
   design, tasks, acceptance criteria and verification steps must still match each other.
   Renumber or re-reference plan tasks you merged or removed.

## Guardrails

- Never drop a requirement of the original task, an acceptance criterion protecting one, or a test
  of real behaviour. A simpler plan that does not solve the task is a failure.
- Never remove security, data protection, data-loss prevention or concurrency safety the task
  really needs.
- Existing project conventions count as simple. Do not replace them with a "simpler" one-off.
- No rewording for style. Every change must remove or shrink something. If the documents are
  already minimal, leave them unchanged.
- Do not add features, alternative designs or new design sections.
- If a simplification would change user-visible behaviour or scope, do not apply it; list it under
  "Not applied" in the report with the reason. Nothing is passed on to anyone.
- Remove a protected addition only with counter-evidence (file:line or a quote from the task) and
  list it under "Removed protected additions".
- Keep both `## Challenge resolution` sections. When you merge, remove or renumber plan steps or
  sections, correct every reference in them. Never delete a line of an A-nn or W-nn ID.
- Keep every decision, including its `(Challenge: …)` reference and its `[VALUE-DECISION]` marker.

## Finish

Only after all edits to the specification and the plan are complete, write the complete
simplification report to {simplified_path}.tmp (overwrite a leftover .tmp file) and then
rename it to {simplified_path} as the very last action of this session. It must not be empty and
contains:
- Removed or reduced: one line each - what, why it is not needed, what existing thing covers it.
- Kept although complex: one line each - the requirement that forces it.
- Removed protected additions: one line each - the entry, its finding ID and the counter-evidence.
- Not applied: one line each - the simplification and why it would change behaviour or scope.
If nothing could be simplified, write "No simplification required." and one sentence why.

The application watches {simplified_path} and ends the session as soon as it exists and is not
empty, so never rename before your edits are finished.

Crucially, do not create a handoff, summary or any other file.
Please output only 'DONE' when you are finished.