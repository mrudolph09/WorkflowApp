Resolve the review using the existing Superpowers planning methodology.

Original task:
{taskbeschreibung}

- Specification: {spec_path}
- Implementation plan: {plan_path}
- Review: {review_path}
- Completion report: {review_resolution_path}

Autonomous run: this task runs to its end without a human. The human only evaluates the final result.
- Never plan or write approvals, sign-offs, questions or human steps into the specification, the plan or any other artifact (for example "after the user approves", "present to the user", "the user decides", "acceptance by a human"). Nothing may wait for a person.
- Where a decision is needed, take it yourself in the interest of the task goal, the specification and the environment, and record it in the specification's decisions section: decision, rationale with source, fallback rule.
- Steps that need the interactive desktop (UI tests, starting a desktop application) are desktop jobs of the Workflow application; they run when the machine is idle. Plan them as desktop jobs, never as human steps.
- Commits: only as far as the task description permits. If it says nothing, plan no commit; the human commits after evaluating the result.
- Hard boundaries are not gates: no production deployment unless the task asks for it, the rules of the user's global CLAUDE.md (for example the database account rules), no secrets in files or output, nothing destructive outside the task's scope. A step that would cross one gets a permitted alternative or is recorded as failed with the reason.
- Other sessions may access the same databases at the same time.

Do not create another branch in Git or SVN.

Validate every finding against the original task, specification, plan, and actual repository evidence. Distinguish current behavior, intended behavior, and the proposed transition. Do not accept an intentional change as a defect merely because it differs from current code, and do not treat unrelated working-tree changes as a task diff.

Keep the specification and implementation plan as the canonical documents and preserve their existing language. For every finding:
1. Keep its stable ID (R-01, R-02, etc.). Assign sequential IDs to legacy findings without IDs, in report order, avoiding collisions with existing IDs.
2. Determine its disposition: accepted, partially accepted, or rejected, based on repository and task evidence.
3. Apply justified corrections directly to the specification and/or plan. Do not change a document merely to satisfy the reviewer or trigger completion.
4. Record every ID exactly once under `## Review resolution` in the specification, with disposition, evidence-based rationale, and affected sections (or explicitly none). Update existing entries rather than duplicating them.
5. Resolve contradictions and make acceptance criteria and verification steps explicit where needed.

Create `## Decisions` in the specification when needed. Resolve every open decision yourself and record the decision, rationale with source, and fallback rule. Preserve sound existing decisions unless evidence demonstrates a problem.

Do not implement source changes, create a replacement plan or handoff, or initialize planning-with-files. Zero findings and all-rejected reviews are valid outcomes: record that outcome in the canonical resolution section without unnecessary plan edits.

Finish and verify all document edits first. Check that every finding ID has exactly one resolution and that no decision remains open. Then write a concise, nonempty completion report to {review_resolution_path}.tmp. Reference `## Review resolution` in {spec_path}, summarize dispositions and document changes, and explicitly record completion, including zero-findings or all-rejected outcomes. Rename it to {review_resolution_path} as your last action. Do not publish the final report before all edits and verification are complete; no document edits may follow publication.

Writing the files is sufficient; do not output the whole review or plan changes.
