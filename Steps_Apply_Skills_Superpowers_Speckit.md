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

## 14. End-to-End Usage

This section describes the normal operating workflow after Superpowers, Spec Kit, `AGENTS.md`, the constitution, and shared project knowledge have all been set up.

### 14.1. Usage Preconditions

Before starting a ticket, verify:

- the ticket can be read by the agent;
- `AGENTS.md` defines knowledge routing and workflow ownership;
- `.specify/memory/constitution.md` exists and is current;
- canonical project documents have been identified;
- the repository has a clean or understood Git state;
- the ticket has sufficient business context or can be clarified;
- the correct Spec Kit and Superpowers skills are available.

The prompt does not need to repeat stable project rules when those rules already exist in `AGENTS.md`, the constitution, and canonical documentation.

### 14.2. Ticket Definition of Ready

A feature ticket should contain or link to:

- a business objective;
- scope;
- explicit out-of-scope items when relevant;
- acceptance criteria;
- dependencies and prerequisites;
- the affected bounded context or service;
- links to applicable requirements and architecture documents;
- approved decisions;
- known unresolved questions.

A ticket is an entry point into project knowledge, not the sole source of truth.

If the ticket is incomplete, `speckit-clarify` must resolve material ambiguity before planning. The agent must not invent ownership, security, money, contract, persistence, or rollout decisions.

### 14.3. Choose the Workflow

Use the smallest workflow proportional to the task:

| Ticket type | Recommended workflow |
|---|---|
| Documentation-only change | Read context → edit → verify links and consistency |
| Small, well-scoped bug | Superpowers systematic debugging → regression test → minimal fix → verification |
| Small implementation with clear requirements | Relevant context → Superpowers TDD → review → verification |
| New feature or meaningful behavior change | Spec Kit specification workflow → approval → Superpowers implementation workflow |
| Public contract, Saga, persistence, security, or multi-service change | Full Spec Kit workflow → explicit approval gates → full Superpowers implementation and verification |

Do not require Spec Kit for every typo or local bug. Do not skip specification and planning for a high-risk cross-service feature.

### 14.4. End-to-End Feature Workflow

The normal feature lifecycle is:

```text
Ticket
  ↓
Read AGENTS.md + constitution + linked knowledge
  ↓
speckit-specify
  ↓
speckit-clarify
  ↓
Specification approval
  ↓
speckit-plan
  ↓
Plan approval
  ↓
speckit-tasks
  ↓
speckit-analyze
  ↓
Artifact approval
  ↓
Superpowers implementation + TDD
  ↓
Systematic debugging when needed
  ↓
Code review
  ↓
Verification before completion
  ↓
Documentation update + branch/PR completion
```

Each approval gate has a distinct purpose:

1. **Specification approval** confirms what and why.
2. **Plan approval** confirms architecture and implementation direction.
3. **Task approval** confirms decomposition, dependencies, and verification.
4. **Completion approval** confirms evidence that the implementation satisfies the specification.

### 14.5. Phase 1 — Create the Specification

For GitHub:

```text
Use the Spec Kit `speckit-specify` skill to create the feature specification
for GitHub issue #123.

Read the complete issue, comments, linked artifacts, `AGENTS.md`, the project
constitution, relevant canonical documentation, and the current implementation.

Treat the issue as feature input, not as the sole source of project truth.
Verify prerequisites and consistency with the current implementation. Record
material gaps, conflicts, assumptions, and unresolved decisions. Ask for
clarification when a decision cannot safely be inferred.

Create the specification only. Do not modify production code, create an
implementation plan, or invoke a competing Superpowers planning workflow.
```

For Azure DevOps:

```text
Use the Spec Kit `speckit-specify` skill to create the feature specification
for Azure DevOps work item AB#123.

Read the complete work item, discussion, parent and dependency links,
attachments, linked artifacts, `AGENTS.md`, the project constitution, relevant
canonical documentation, and the current implementation.

Verify prerequisites and consistency. Record missing requirements, conflicts,
assumptions, and unresolved decisions instead of inventing them.

Create the specification only. Do not modify production code or create an
implementation plan in this phase.
```

When a ticket maps to an existing requirement:

```text
Use the Spec Kit `speckit-specify` skill for GitHub issue #123.

The issue maps to Feature 1 in `Requirements.md`. Read the issue, that feature,
its applicable prerequisites, `AGENTS.md`, the constitution, relevant canonical
documentation, and the current implementation.

Create the specification only. Report prerequisite gaps and unresolved
decisions; do not modify production code.
```

After `speckit-specify`, run clarification:

```text
Use the Spec Kit `speckit-clarify` skill on the active specification.

Read existing project knowledge and code before asking questions. Resolve only
material ambiguity. Do not ask questions already answered by an authoritative
artifact. Present user decisions one at a time, record approved answers in the
specification, and do not modify production code.
```

Specification approval checklist:

- the business objective is explicit;
- scope and out-of-scope are clear;
- prerequisites are satisfied or recorded;
- acceptance scenarios are measurable;
- ownership boundaries are not ambiguous;
- material assumptions are visible;
- non-functional requirements are included where applicable;
- no premature implementation plan was added.

### 14.6. Phase 2 — Create and Validate the Plan

After specification approval:

```text
Use the Spec Kit `speckit-plan` skill for the approved specification associated
with GitHub issue #123.

Read `AGENTS.md`, the constitution, the complete approved specification,
referenced canonical documentation, and the current implementation.

Create one authoritative technical plan that preserves service ownership,
architecture boundaries, compatibility, security, persistence, observability,
testing, migration, rollout, rollback, and documentation requirements as
applicable.

Identify exact existing or proposed repository paths. Report blockers when an
approved requirement depends on a missing prerequisite. Do not create a
Superpowers plan and do not modify production code.
```

Plan approval checklist:

- the design satisfies every acceptance criterion;
- service and data ownership are explicit;
- dependencies point in the correct direction;
- public contracts and compatibility are addressed;
- persistence and concurrency are addressed;
- security and authorization are addressed;
- tests and verification are planned;
- rollout, rollback, and documentation impacts are included;
- speculative or unnecessary architecture has been removed.

### 14.7. Phase 3 — Generate Tasks and Analyze Artifacts

Generate tasks:

```text
Use the Spec Kit `speckit-tasks` skill for GitHub issue #123.

Generate tasks only from the approved specification and plan. Each task must
include an exact file path, the requirement it satisfies, dependencies, the
test or verification to perform, and a parallel marker only when the work is
truly independent.

Order behavioral work as RED → GREEN → REFACTOR. Include required contract,
migration, authorization, integration, documentation, and final verification
tasks. Do not implement yet.
```

Analyze consistency:

```text
Use the Spec Kit `speckit-analyze` skill for GitHub issue #123.

Check the specification, plan, and tasks for requirement coverage,
contradictions, missing prerequisites, duplicated ownership, architecture
violations, missing tests, missing operational work, and over-engineering.

Correct problems in the artifact that owns them, then rerun analysis until no
material issue remains. Do not modify production code.
```

Artifact approval checklist:

- every acceptance criterion maps to one or more tasks;
- every task maps to an approved requirement or enabling prerequisite;
- dependencies are ordered correctly;
- test tasks precede behavioral implementation;
- verification commands are concrete;
- no second specification or plan exists;
- analysis has no unresolved material findings.

### 14.8. Phase 4 — Implement with Superpowers

After all Spec Kit artifacts are approved:

```text
Implement the approved Spec Kit artifacts for GitHub issue #123 using the
applicable Superpowers execution, test-driven-development,
systematic-debugging, code-review, and verification-before-completion skills.

Before modifying code, read `AGENTS.md`, the constitution, the complete
`spec.md`, `plan.md`, `tasks.md`, and all referenced canonical documents.

Artifact ownership:

- Spec Kit `spec.md` is the authoritative requirement.
- Spec Kit `plan.md` is the authoritative technical plan.
- Spec Kit `tasks.md` is the authoritative task breakdown.
- Do not invoke Superpowers brainstorming or writing-plans.
- Do not create competing specification or plan documents.

Execute tasks in dependency order. For behavioral changes, follow
RED → GREEN → REFACTOR and record actual test results. Use
systematic-debugging to establish root cause before changing production code
for unexpected failures.

Stop and report a blocker if the implementation contradicts an approved
artifact. Propose a change to the artifact that owns the decision instead of
silently deviating from it.

Before claiming completion, review the implementation against every acceptance
criterion and use verification-before-completion.

The final report must include completed task identifiers, acceptance criteria
satisfied, files changed, migrations or contract changes, exact verification
commands and results, unverified runtime dependencies, known limitations, and
follow-up work.
```

During implementation:

- use a clean branch or worktree;
- preserve unrelated user changes;
- mark task progress against `tasks.md`;
- write the failing test before behavioral production code;
- make the smallest change that satisfies the approved artifact;
- review specification compliance before code quality;
- update canonical documentation when long-lived behavior changes;
- never mark an acceptance criterion complete without evidence.

### 14.9. Phase 5 — Review and Verification

Review prompt:

```text
Use the appropriate Superpowers code-review skill to review the implementation
for GitHub issue #123 against the approved `spec.md`, `plan.md`, and `tasks.md`.

First review specification compliance, then code quality. Report findings by
severity with exact file and line references. Treat missing acceptance
criteria, security defects, data corruption risks, contract breaks, and
unverified migrations as blocking issues.
```

Verification prompt:

```text
Use the Superpowers `verification-before-completion` skill for GitHub issue
#123.

Map every acceptance criterion to current evidence. Run the relevant targeted
tests, builds, contract checks, migration checks, integration tests, and
runtime smoke tests required by the approved plan.

Report exact commands and actual results. Clearly identify anything that could
not be verified. Do not claim completion while a required acceptance criterion
or blocking review finding remains unresolved.
```

Completion criteria:

- all approved acceptance criteria have evidence;
- required tests and builds pass;
- blocking review findings are resolved;
- migrations and contracts are validated when applicable;
- canonical documentation is updated;
- remaining limitations are explicit;
- the branch or PR accurately describes the delivered scope.

### 14.10. Small-Bug Workflow

For a small, well-scoped bug:

```text
Use the appropriate Superpowers systematic-debugging,
test-driven-development, and verification-before-completion skills for GitHub
issue #456.

Read the issue, `AGENTS.md`, relevant canonical documentation, current code,
and tests. Establish the root cause before modifying production code. Add a
failing regression test, implement the smallest valid fix, run relevant
verification, and report exact results.

Do not create Spec Kit artifacts unless the fix changes an approved
requirement, public contract, architecture decision, or has broader scope than
the ticket indicates.
```

Escalate the bug into the full Spec Kit workflow when investigation reveals:

- unclear intended behavior;
- a public contract change;
- a data migration;
- a security or authorization redesign;
- cross-service behavior;
- multiple reasonable product decisions;
- scope substantially larger than the ticket.

### 14.11. Minimal Daily Prompts

Once project routing is reliable, daily prompts can remain short.

Start specification:

```text
Use `speckit-specify` for GitHub issue #123.
```

Clarify:

```text
Use `speckit-clarify` for the active specification associated with GitHub
issue #123. Do not implement.
```

Plan:

```text
Use `speckit-plan` for the approved specification associated with GitHub
issue #123. Do not implement.
```

Tasks and analysis:

```text
Use `speckit-tasks`, then `speckit-analyze`, for GitHub issue #123.
Do not implement yet.
```

Implement:

```text
Implement the approved Spec Kit artifacts for GitHub issue #123 using the
applicable Superpowers implementation, TDD, debugging, review, and verification
skills. Do not create a competing specification or plan.
```

Short prompts are safe only when:

- ticket access works;
- `AGENTS.md` routes the agent correctly;
- the constitution is current;
- canonical documents are discoverable;
- the ticket meets the Definition of Ready;
- approval gates are still respected.

### 14.12. Recommended `AGENTS.md` Ticket Rules

Add the following policy to `AGENTS.md`:

```md
## Ticket-driven workflow

When a task references a GitHub issue or Azure DevOps work item:

1. Read the complete ticket, comments, parent item, dependencies, attachments,
   and linked artifacts available to the agent.
2. Map the ticket to the relevant requirement or feature document.
3. Read the constitution and canonical documents relevant to the affected
   bounded context.
4. Inspect the current implementation and tests before producing artifacts.
5. Treat the ticket as feature input, not as the sole source of project truth.
6. Report conflicts between the ticket, canonical documentation, and code.
7. Do not invent material business or ownership decisions.
8. Use clarification when a decision cannot safely be inferred.
9. Keep feature-specific requirements in the Spec Kit artifacts.
10. Do not duplicate shared project knowledge in the feature specification.

## Workflow selection

For a new feature ticket:

1. `speckit-specify`
2. `speckit-clarify`
3. user approval
4. `speckit-plan`
5. user approval
6. `speckit-tasks`
7. `speckit-analyze`
8. artifact approval
9. Superpowers implementation, TDD, review, and verification

For a small bug ticket:

1. Superpowers systematic debugging
2. regression test
3. minimal fix
4. verification before completion

Do not require Spec Kit for a small, well-scoped bug unless it changes an
approved requirement or public contract.
```

## 15. Conclusion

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
