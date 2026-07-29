# Applying Superpowers and Spec Kit to a Project

> Vietnamese version: [Steps_Apply_Skills_Superpowers_Speckit_vi.md](Steps_Apply_Skills_Superpowers_Speckit_vi.md)

## 1. Purpose

This document defines how to introduce Superpowers and Spec Kit into an existing project, with specific guidance for `ESoft.Solution.V2`.

The process is designed to:

- help coding agents understand the project's existing knowledge;
- reuse the Markdown documentation already in the repository;
- prevent competing specifications, plans, and task lists;
- establish clear ownership between the project, Spec Kit, and Superpowers;
- apply TDD, systematic debugging, code review, and evidence-based verification;
- validate the workflow on a small pilot before scaling it across the project.

This process can be called a **Project Skill Onboarding Process** or an **AI Development Workflow Integration Process**:

```text
Discover
→ Audit knowledge
→ Route context
→ Install skills
→ Assign ownership
→ Pilot
→ Validate
→ Standardize
→ Scale
```

## 2. Overall Model

Applying skills to a project involves three layers:

```text
Project knowledge
→ Workflow framework
→ Individual skills
```

### 2.1. Project Knowledge

Project knowledge includes:

- requirements;
- architecture;
- service and bounded-context boundaries;
- business rules;
- API and message contracts;
- architecture decisions;
- testing strategy;
- security and operations;
- build, test, and deployment instructions.

This knowledge belongs to the project. It should not be owned exclusively by either Superpowers or Spec Kit.

### 2.2. Workflow Frameworks

- Spec Kit manages specification-driven development.
- Superpowers manages engineering discipline during design, implementation, testing, debugging, review, verification, and delivery.

### 2.3. Individual Skills

Examples include:

- brainstorming;
- writing plans;
- test-driven development;
- systematic debugging;
- code review;
- verification before completion;
- worktree isolation;
- subagent-driven development.

## 3. Integration Principle

Do not run the complete Spec Kit workflow and the complete Superpowers workflow for the same feature.

Both systems can:

- clarify requirements;
- create specifications;
- design solutions;
- create implementation plans;
- break work into tasks;
- execute tasks.

Without explicit ownership, the repository may accumulate:

- two specifications;
- two implementation plans;
- two task lists;
- artifacts under both `.specify/` and `docs/superpowers/`;
- conflicting documents;
- repeated clarification and planning loops;
- unnecessary time and token overhead.

The primary rule is:

> Spec Kit is the source of truth for feature specifications, plans, and tasks. Superpowers is the execution, TDD, debugging, review, and verification mechanism.

## 4. Responsibility Matrix

| Responsibility | Owner |
|---|---|
| Shared project knowledge | Project |
| Agent routing rules | `AGENTS.md` |
| Project constitution | Spec Kit |
| Feature requirements | Spec Kit |
| Requirements clarification | Spec Kit |
| Feature technical plan | Spec Kit |
| Feature task breakdown | Spec Kit |
| Cross-artifact consistency analysis | Spec Kit |
| Worktree or branch isolation | Superpowers |
| Test-driven implementation | Superpowers |
| Systematic debugging | Superpowers |
| Task execution discipline | Superpowers |
| Code review | Superpowers |
| Verification before completion | Superpowers |
| Development branch completion | Superpowers |
| Architecture decisions | Project ADRs |
| Current implementation | Source code, tests, migrations, and configuration |

When a feature already has Spec Kit artifacts, do not use Superpowers to create a competing specification or implementation plan.

## 5. Existing Knowledge in ESoft.Solution.V2

The repository already contains valuable documentation:

```text
README.md
Requirements.md
Requirements_vi.md
TestStrategy.md
docs/architecture/
docs/contracts/
docs/development/
docs/implementations/
docs/operations/
docs/security/
ServiceManagerment/docs/
ServiceManagerment/STEPS-TO-BUILD/
tests/ESoft.Web.Playwright/
```

These documents can provide context to both Spec Kit and Superpowers. The tools do not permanently train on this content; agents read it as task context.

Do not assume that every Markdown file is current. A document may:

- match the current implementation;
- describe an intention that was never implemented;
- be a historical implementation plan;
- be partially implemented;
- be outdated;
- conflict with code or another document.

Source code, tests, migrations, and runtime configuration provide evidence of the current implementation. Requirements and architecture documents describe intent and constraints. When they conflict, the agent must report the conflict instead of silently choosing one.

## 6. Recommended Knowledge Structure

Do not reorganize all existing documentation immediately. Start by using `AGENTS.md` to route agents to the current locations.

A possible long-term structure is:

```text
/
├─ AGENTS.md
├─ README.md
├─ docs/
│  ├─ knowledge/
│  │  ├─ project-overview.md
│  │  ├─ architecture.md
│  │  ├─ domain-glossary.md
│  │  ├─ business-rules.md
│  │  ├─ integration-contracts.md
│  │  ├─ testing-strategy.md
│  │  └─ operations.md
│  ├─ decisions/
│  │  └─ ADR-0001-example.md
│  └─ superpowers/
│     ├─ specs/
│     └─ plans/
├─ .specify/
│  └─ memory/
│     └─ constitution.md
└─ specs/
   └─ <feature>/
      ├─ spec.md
      ├─ plan.md
      └─ tasks.md
```

Storage rules:

- long-lived shared knowledge belongs under `docs/`;
- architecture decisions belong in ADRs;
- stable engineering principles belong in the constitution;
- feature requirements, plans, and tasks belong in Spec Kit artifacts;
- do not duplicate the same information in multiple documents;
- feature artifacts should link to canonical project documents.

## 7. Step-by-Step Application Process

### Step 1 — Install and Verify Superpowers

In the Codex App:

1. Open **Plugins**.
2. Open the **Coding** category.
3. Find **Superpowers**.
4. Select `+` to install it.
5. Close and reopen the project task.

Verification prompt:

```text
List the currently available Superpowers skills. Do not modify any files.
```

Expected skills include:

- `brainstorming`;
- `writing-plans`;
- `test-driven-development`;
- `systematic-debugging`;
- `verification-before-completion`;
- `requesting-code-review`.

Do not continue until Codex recognizes Superpowers.

### Step 2 — Create an Isolated Integration Branch

Do not initialize the workflow directly on the main branch:

```powershell
git switch -c codex/integrate-speckit-superpowers
git status
```

Completion criteria:

- the integration branch is active;
- the working tree is clean;
- all setup changes can be reviewed and reverted independently.

### Step 3 — Audit Existing Knowledge

Do not move, rename, or delete documentation yet.

Use this prompt:

```text
Audit the existing knowledge in this repository.

First read all relevant Markdown files, then compare them with the current
source code, tests, migrations, and configuration.

Do not modify production code, and do not move or delete documentation.

Classify the documents as:

1. current requirements;
2. architecture and service boundaries;
3. integration or API contracts;
4. business rules;
5. testing strategy;
6. operations and security;
7. architecture decisions;
8. historical implementation plans;
9. outdated, unverified, or conflicting documentation.

For every document, report:

- its scope;
- proposed status: Current, Draft, Historical, Superseded, or
  Needs Verification;
- whether it can be treated as a source of truth;
- any conflict with code or other documents;
- its proposed canonical location.

Code, tests, migrations, and runtime configuration are evidence of the current
implementation. Do not automatically assume that code is correct and
documentation is wrong. Report conflicts for a user decision.
```

Save the proposed report as:

```text
docs/knowledge-audit.md
```

The user should review this report before documentation is reorganized.

### Step 4 — Create `AGENTS.md`

Create `AGENTS.md` at the repository root:

```md
# ESoft Solution Agent Instructions

## Required context

Before designing or implementing a change, read:

1. `README.md`
2. `Requirements.md` or `Requirements_vi.md`
3. Relevant documents under `docs/architecture/`
4. Relevant documents under `docs/contracts/`
5. Relevant operational, security, and testing documents
6. The active Spec Kit feature artifacts, when present

For ServiceManagerment changes, also read relevant documents under
`ServiceManagerment/docs/`.

## Sources of truth

Source code, tests, migrations, and runtime configuration describe the current
implementation.

Requirements and architecture documents describe intended behavior and
constraints.

When documentation and implementation conflict:

- report the conflict;
- do not silently choose one;
- determine which artifact must be updated;
- include the approved documentation update in the task.

## Workflow ownership

Spec Kit owns:

- constitution;
- feature requirements;
- requirements clarification;
- feature plan;
- feature tasks;
- consistency analysis.

Superpowers owns:

- worktree isolation;
- test-driven implementation;
- systematic debugging;
- implementation discipline;
- code review;
- verification before completion;
- finishing the development branch.

When an active Spec Kit feature exists:

- its `spec.md`, `plan.md`, and `tasks.md` are authoritative;
- do not create competing Superpowers specs or plans;
- do not use Superpowers brainstorming or writing-plans unless explicitly asked;
- use Superpowers to implement, test, review, and verify its tasks.

## Architecture constraints

Preserve service ownership and bounded-context boundaries.

Changes to integration contracts, saga transitions, persistence, authentication,
authorization, or multiple services require an approved specification and plan.

Business-logic changes require regression tests.

## Completion

Before reporting completion:

1. verify behavior against the active specification;
2. run relevant tests and builds;
3. verify integration and migration impacts;
4. update affected documentation;
5. report commands executed and actual results.
```

Review it:

```powershell
git diff -- AGENTS.md
```

After approval:

```powershell
git add AGENTS.md docs/knowledge-audit.md
git commit -m "docs: define shared agent knowledge workflow"
```

### Step 5 — Install Spec Kit

Spec Kit uses `uv` and `specify`.

Install `uv` on Windows:

```powershell
winget install --id astral-sh.uv -e
```

Restart the terminal and verify it:

```powershell
uv --version
```

Install a pinned Spec Kit release:

```powershell
uv tool install specify-cli --from git+https://github.com/github/spec-kit.git@vX.Y.Z
```

Replace `vX.Y.Z` with the selected release.

Verify the installation:

```powershell
specify --version
```

Prefer a pinned release over installing directly from `main`.

### Step 6 — Initialize Spec Kit

Run this only on the integration branch:

```powershell
specify init --here --force --integration codex --integration-options="--skills"
```

The repository already contains files, so `--force` may be required. Inspect every change:

```powershell
git status --short
git diff
```

Review:

- `.specify/`;
- Codex skills or prompts created by the initializer;
- whether any existing file was overwritten;
- whether every change is within the expected scope.

Stage only reviewed files:

```powershell
git add .specify
git add <other-reviewed-integration-files>
git commit -m "chore: initialize Spec Kit for Codex"
```

Avoid `git add .` until every change has been reviewed.

### Step 7 — Create the Project Constitution

Use the following prompt:

```text
Create the project constitution for this existing .NET 8 solution.

Before writing it, read:

- `AGENTS.md`
- `README.md`
- `Requirements.md`
- `TestStrategy.md`
- `docs/architecture/`
- `docs/contracts/`
- `docs/security/`
- `docs/operations/`

The constitution must establish these principles:

1. Respect bounded-context and service ownership boundaries.
2. Domain and Application layers must not depend on Infrastructure.
3. Integration-contract changes require compatibility and rollout analysis.
4. Saga changes require transition, retry, idempotency, failure, and
   compensation analysis.
5. Business behavior must be developed or changed with regression tests.
6. Database migrations are service-owned and must include deployment and
   rollback considerations.
7. Existing shared documentation must be referenced rather than duplicated.
8. Spec Kit owns feature specification, plan, and task artifacts.
9. Superpowers owns TDD, systematic debugging, review, and verification during
   implementation.
10. No completion claim is allowed without relevant build and test evidence.

If existing documents conflict, report the conflict before finalizing the
constitution.
```

Review:

```text
.specify/memory/constitution.md
```

The constitution should contain stable principles, not requirements or implementation details for a specific feature.

### Step 8 — Connect Spec Kit to Shared Knowledge

Include an equivalent rule in the constitution:

```md
## Shared project knowledge

All specifications and implementation plans must be consistent with:

- `README.md`
- `Requirements.md`
- `TestStrategy.md`
- relevant documents under `docs/architecture/`
- relevant documents under `docs/contracts/`
- relevant documents under `docs/security/`
- relevant documents under `docs/operations/`
- applicable architecture decision records

Feature specifications must reference these documents rather than duplicate
their content.

If a feature changes shared architecture, business rules, or integration
contracts, updating the corresponding shared document is part of the feature's
definition of done.
```

Feature creation prompt:

```text
Before creating or updating the feature specification, read `AGENTS.md`,
`.specify/memory/constitution.md`, and all relevant project documents.

Reference shared documentation instead of copying it.

If the requirement conflicts with current project knowledge, report the
conflict during clarification.
```

### Step 9 — Select a Pilot Feature

Do not begin with:

- a large Saga change;
- authentication or authorization;
- a multi-service integration-contract change;
- a multi-service database migration;
- a solution-wide refactor.

A suitable pilot should:

- stay within one bounded context;
- have a small scope;
- be testable;
- require no complex rollout;
- produce an observable result.

Examples:

- add a validation rule;
- add a small endpoint;
- add a Promotions business rule;
- fix a bug for which a regression test can be written.

### Step 10 — Generate Artifacts with Spec Kit

Use the following order:

```text
speckit-constitution
→ speckit-specify
→ speckit-clarify
→ speckit-plan
→ speckit-tasks
→ speckit-analyze
```

Depending on the integration, these operations may be exposed as commands or Codex skills.

Throughout the process, require the agent to read:

- `AGENTS.md`;
- `.specify/memory/constitution.md`;
- relevant shared project documentation;
- current source code;
- tests;
- migrations and configuration when applicable.

Implementation should begin only when:

- requirements are sufficiently clear;
- the plan respects the architecture;
- tasks include file paths and verification steps;
- analysis reports no unresolved material inconsistency.

### Step 11 — Implement with Superpowers

After the Spec Kit artifacts are approved, use:

```text
Implement the current Spec Kit feature using the appropriate Superpowers skills.

Before modifying code, read:

- `AGENTS.md`;
- `.specify/memory/constitution.md`;
- relevant shared project knowledge;
- `spec.md`;
- `plan.md`;
- `tasks.md`.

Rules:

- Spec Kit artifacts are the source of truth for requirements, plan, and tasks.
- Do not create another Superpowers specification or implementation plan.
- Use test-driven-development for behavioral changes.
- Use systematic-debugging when a test, build, or runtime execution fails.
- Perform a code review against the specification after implementation.
- Use verification-before-completion before claiming completion.
- If the specification or plan is wrong, stop and propose a change to the
  source artifact instead of silently deviating from it.
- Report the exact builds and tests executed and their actual results.
```

Execution workflow:

```text
Spec Kit artifacts
→ Superpowers worktree/isolation
→ test-driven-development
→ systematic-debugging when needed
→ requesting-code-review
→ verification-before-completion
→ finishing-development-branch
```

Do not invoke Superpowers `brainstorming` or `writing-plans` when Spec Kit already owns the specification and plan, unless the user explicitly requests replacement of those artifacts.

### Step 12 — Evaluate the Pilot

Verify:

- no second specification was created;
- no second implementation plan was created;
- the agent read `AGENTS.md` and the constitution;
- implementation follows `tasks.md`;
- service boundaries were preserved;
- tests were written and actually executed;
- verification includes evidence;
- shared documentation was updated when long-lived behavior changed;
- workflow overhead is reasonable for the feature.

The pilot succeeds when:

- there is one source for requirements, plan, and tasks;
- the implementation is tested;
- build and test results are reported accurately;
- knowledge conflicts are not ignored;
- process cost is proportional to risk.

### Step 13 — Standardize the Workflow

After the pilot:

- refine `AGENTS.md`;
- refine the constitution;
- standardize prompts;
- document build and test commands;
- fill missing project knowledge;
- mark historical or outdated documentation;
- define which tasks require Spec Kit;
- define which tasks require only selected Superpowers skills.

Recommended metadata for canonical documentation:

```md
---
status: current
owner: architecture
last-verified: YYYY-MM-DD
source-of-truth: true
---
```

Possible statuses:

- `Current`;
- `Draft`;
- `Implemented`;
- `Partially Implemented`;
- `Historical`;
- `Superseded`;
- `Needs Verification`.

### Step 14 — Scale Gradually

Apply the complete workflow to larger features only after the pilot is stable:

- message-contract changes;
- Saga transition or compensation changes;
- database migrations;
- authentication and authorization;
- multi-service features;
- architecture changes.

For large features, split the work into independent slices. Each slice should have its own specification, plan, tasks, and verification.

## 8. Workflow by Task Size

### 8.1. Small Tasks

Examples:

- typo correction;
- small configuration update;
- local rename;
- simple validation;
- small bug with a known scope.

Workflow:

```text
Superpowers systematic-debugging for bugs
→ regression test when behavior changes
→ minimal fix
→ verification-before-completion
```

Spec Kit, brainstorming, and a long implementation plan are unnecessary.

Prompt:

```text
This is a small change. Skip brainstorming, worktree setup, and formal
planning. Use systematic-debugging if root-cause investigation is needed,
add a regression test, make the smallest valid fix, and run
verification-before-completion.
```

### 8.2. Medium Tasks

Examples:

- a new endpoint;
- a business rule in one service;
- a MediatR use case;
- a repository implementation.

Possible workflow:

```text
Spec Kit specify/clarify/plan/tasks
→ Superpowers TDD
→ review
→ verification
```

If requirements are already precise and the scope is narrow, Superpowers alone may be sufficient.

### 8.3. Large or High-Risk Tasks

Examples:

- integration contracts;
- Saga changes;
- persistence;
- security;
- multiple bounded contexts.

Complete workflow:

```text
Spec Kit constitution
→ specify
→ clarify
→ plan
→ tasks
→ analyze
→ Superpowers isolation
→ TDD
→ debugging
→ review
→ verification
→ finish branch
```

## 9. ESoft.Solution.V2-Specific Rules

### 9.1. Integration Contracts

Specifications and plans must assess:

- compatibility with previous messages or APIs;
- versioning;
- existing queues;
- consumer rollout order;
- unfinished Saga state;
- Redis keys;
- migration, drain, or purge requirements;
- backward and forward compatibility.

### 9.2. Sagas

The design must cover:

- happy path;
- transition table;
- failure at each step;
- retry and redelivery;
- duplicate messages;
- idempotency;
- compensation;
- out-of-order events;
- persisted Saga state;
- integration tests.

### 9.3. Persistence

The plan must cover:

- database ownership by service;
- EF Core migrations;
- rollout order;
- backward compatibility;
- data migration;
- rollback;
- backup and restore considerations;
- post-deployment validation.

### 9.4. Layer Boundaries

Preserve the dependency direction:

```text
API → Application → Domain
Infrastructure → Application/Domain ports
```

Domain and Application must not directly depend on Infrastructure.

### 9.5. Verification

Depending on the scope, verification may include:

- targeted unit tests;
- service-level tests;
- solution build;
- integration tests;
- Playwright tests;
- API health checks;
- Swagger/OpenAPI verification;
- migration validation;
- RabbitMQ, Redis, and Saga-flow validation.

An agent must not claim completion merely because the code appears reasonable.

## 10. Using Existing Markdown Documentation

Existing documents remain valuable when they are accurate.

Do not:

- delete all historical plans;
- copy all project documentation into `.specify/`;
- assume every historical plan was implemented;
- keep important documents without a status.

Do:

- audit first;
- assign statuses;
- identify canonical documents;
- mark replaced documents as Historical or Superseded;
- link instead of copying;
- record the most recent verification date;
- include knowledge updates in the definition of done when long-lived behavior changes.

## 11. Anti-Patterns

### 11.1. Activating Every Skill for Every Task

Avoid:

```text
Use all Superpowers skills and implement this change.
```

This can make small tasks unnecessarily expensive and slow.

### 11.2. Two Specification Sources

Do not create both:

```text
specs/<feature>/spec.md
docs/superpowers/specs/<feature>-design.md
```

for the same feature.

### 11.3. Two Plan Sources

Do not allow both a Spec Kit `plan.md` and a Superpowers plan to control the same implementation.

### 11.4. Copying Shared Knowledge

Do not paste the complete architecture or business rules into every feature specification. Reference canonical documents and describe only feature-specific changes.

### 11.5. Treating Documentation as Infallible

Always compare documentation with code, tests, migrations, and configuration.

### 11.6. Initializing on the Main Branch

Do not run `specify init --force` on the main branch before reviewing the files it creates or overwrites.

### 11.7. Claiming Completion Without Evidence

Do not accept:

```text
The code should work.
```

Require:

- commands executed;
- actual results;
- tests that passed or failed;
- areas that were not verified;
- environment limitations, if any.

## 12. Application Checklist

### Before Installation

- [ ] Git working tree is clean.
- [ ] An integration branch has been created.
- [ ] Existing documentation has been identified.
- [ ] Build and test commands are known.
- [ ] A pilot scope has been selected.

### Knowledge

- [ ] Markdown documentation has been audited.
- [ ] Canonical documents have been identified.
- [ ] Outdated or conflicting documentation has been recorded.
- [ ] `AGENTS.md` has been created.
- [ ] Conflict-resolution rules have been defined.

### Superpowers

- [ ] The plugin is installed.
- [ ] Codex recognizes its skills.
- [ ] Skill usage is defined by task type.
- [ ] Verification is required before completion.

### Spec Kit

- [ ] `uv` is installed.
- [ ] `specify` is installed at a pinned version.
- [ ] Spec Kit was initialized on an isolated branch.
- [ ] Every generated file was reviewed.
- [ ] The constitution references shared knowledge.

### Pilot

- [ ] The pilot has a small scope.
- [ ] The specification has been clarified.
- [ ] The plan and tasks have been analyzed.
- [ ] Superpowers did not create competing artifacts.
- [ ] TDD, debugging, review, and verification were applied appropriately.
- [ ] Build and test evidence is available.

### After the Pilot

- [ ] Workflow overhead has been evaluated.
- [ ] `AGENTS.md` has been refined.
- [ ] The constitution has been refined.
- [ ] Prompts have been standardized.
- [ ] The next scaling scope has been selected.

## 13. Long-Term Operating Workflows

### Normal Feature

```text
Read AGENTS.md and shared knowledge
→ Spec Kit specify/clarify/plan/tasks/analyze
→ Superpowers TDD/debug/review/verification
→ update code and knowledge
→ finish branch or PR
```

### Small Bug

```text
Read relevant context
→ Superpowers systematic-debugging
→ regression test
→ minimal fix
→ verification
```

### Architecture Change

```text
Audit current state
→ Spec Kit specification and plan
→ create or update ADR
→ analyze consistency
→ Superpowers implementation and review
→ verification
→ update shared knowledge
```

## 14. Conclusion

Superpowers and Spec Kit can work effectively together when all agents and skills:

- read the same project knowledge;
- follow the same `AGENTS.md`;
- use a shared constitution;
- rely on one source for specifications, plans, and tasks;
- have clearly separated responsibilities;
- are validated through a small pilot;
- claim completion only with evidence.

Final model:

```text
Shared project knowledge + ADRs
                ↓
             AGENTS.md
                ↓
      Spec Kit constitution
                ↓
    Spec → Clarify → Plan → Tasks → Analyze
                ↓
   Superpowers TDD → Debug → Review → Verify
                ↓
 Code + Tests + Updated Knowledge + Delivery
```
