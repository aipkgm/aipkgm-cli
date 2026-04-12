# Artifact taxonomy and roadmap

This page is the current reference for how `aipkgm` models, discovers, packages, and installs AI artifacts.

It has two purposes:

1. Describe the current implementation precisely.
2. Track the next design steps without mixing roadmap items with already supported behavior.

## Current supported artifact kinds

The current manifest and packaging model supports four artifact kinds:

| Kind | Manifest value | Typical shapes discovered today | Current install namespace |
|------|----------------|----------------------------------|---------------------------|
| Instruction | `instruction` | `*.instructions.md`, `copilot-instructions.md`, `copilot.instructions.md`, files under `instructions/` | `<target-root>/instructions/` |
| Agent | `agent` | `*.agent.md`, files under `agents/` | `<target-root>/agents/` |
| Skill | `skill` | a directory containing `SKILL.md`, or `*.skill.md` | `<target-root>/skills/` |
| Prompt | `prompt` | `*.prompt.md`, files under `prompts/` | `<target-root>/prompts/` |

Known installer target roots today are:

- `copilot` -> `.github`
- `cursor` -> `.cursor`
- `cline` -> `.cline`
- any other valid target name -> `.ai/<target>`

## Current metadata model

`aipkgm` currently exposes two explicit subtype-like metadata dimensions: `instructionScope` and `agentScope`.

For the more detailed conceptual model of agents, including the proposed future fields `agentRole` and `appliesTo`, see [docs/concepts/agents.md](agents.md).

| Field | Applies to | Supported values | Meaning |
|-------|------------|------------------|---------|
| `instructionScope` | `instruction` only | `global`, `additional` | Distinguishes reserved repository-wide instruction files from supplementary instruction files |
| `agentScope` | `agent` only | `global`, `additional` | Distinguishes reserved repository-root agent files from namespaced agent artifacts |

Current inference rules:

- `.github/copilot-instructions.md` and `.github/copilot.instructions.md` infer `instructionScope = global`
- `*.instructions.md` files and files under an `instructions/` folder infer `instructionScope = additional`
- `agents.md`, `claude.md`, and `gemini.md` at repository root infer `agentScope = global`
- `*.agent.md` files and files under an `agents/` folder infer `agentScope = additional`

There is no equivalent metadata today for `skill` or `prompt`.

## Current discovery rules

Discovery uses a mix of directory heuristics and filename heuristics.

### Instruction

- Any file inside a path segment named `instructions`
- Any file named `copilot-instructions.md`
- Any file named `copilot.instructions.md`
- Any file ending with `.instructions.md`

### Agent

- `agents.md` at repository root
- `claude.md` at repository root
- `gemini.md` at repository root
- Any file inside a path segment named `agents`
- Any file ending with `.agent.md`

### Skill

- Any directory containing `SKILL.md` is registered as a directory-level skill artifact
- Any file ending with `.skill.md`

Important detail: when a skill directory is detected, files under that directory are skipped from file-level discovery. The directory itself becomes the artifact.

### Prompt

- Any file inside a path segment named `prompts`
- Any file ending with `.prompt.md`

### Unknown

Anything not matching the rules above is grouped under `unknown` in discover output.

## Current limitations

The current model is intentionally small, but it now has a few modeling gaps.

### 1. Skills and prompts still have no explicit scope metadata

`instructionScope` and `agentScope` capture the distinction between reserved root files and namespaced artifacts. An equivalent distinction does not exist yet for skills or prompts.

### 2. Agent artifacts still mix two operational shapes

The current `agent` kind is used for both namespaced agent definition documents and reserved root-level files. The distinction now exists in metadata, but both operational shapes still share the same top-level kind:

- namespaced agent assets installed under `agents/`
- reserved root-level agent files intended for a specific runtime or client

### 3. Global agent files are modeled, but only at repository root

The following root-level files are recognized as first-class global variants:

- `agents.md`
- `claude.md`
- `gemini.md`

At the moment they are recognized only when they live at repository root during discovery.

### 4. Discovery remains conservative for reserved root files

Discovery now infers agent placement metadata for known root files, but unknown future root-level conventions remain intentionally unclassified.

## Recommended direction

The simplest evolution path is to keep the four top-level artifact kinds stable and add a small amount of explicit metadata where the current model is missing detail.

### Recommendation

Keep:

- `instruction`
- `agent`
- `skill`
- `prompt`

Add a new metadata axis for agent artifacts named `agentScope`.

Initial candidate values:

- `global` — reserved root-level agent file for a target runtime or client
- `additional` — agent artifact installed under the target's `agents/` namespace

This is now implemented and keeps the top-level taxonomy stable while giving discovery, packaging, and installation enough information to behave deterministically.

The next likely refinement is not a new top-level artifact kind, but an extension of the agent metadata model with:

- `agentRole` for orchestration semantics such as `primary` vs `subagent`
- `appliesTo` for project-structure applicability

This refinement is now represented in bundle/package metadata and documented in [docs/concepts/agents.md](agents.md). It is not yet inferred or consumed operationally.

## Proposed handling for global agent files

This section reflects the currently implemented target state.

| File shape | Kind | `agentScope` | Notes |
|------------|------|--------------|-------|
| `agents.md` at repository root | `agent` | `global` | Canonical root-level agent guidance file |
| `claude.md` at repository root | `agent` | `global` | Root-level file for Claude-oriented agent behavior |
| `gemini.md` at repository root | `agent` | `global` | Root-level file for Gemini-oriented agent behavior |
| `*.agent.md` | `agent` | `additional` when inferred | Existing namespaced agent artifact |
| files under `agents/` | `agent` | `additional` when inferred | Existing folder-based discovery path |

## Design constraints

Any implementation should preserve these constraints:

1. Existing packages using the current four kinds must remain valid.
2. Existing `instructionScope` behavior should not change.
3. Discover output should stay readable and manually editable.
4. The installer must remain deterministic for every `(kind, scope, target)` combination.
5. Unknown future root files should remain unclassified until explicitly modeled.

## Incremental plan

### Phase 1: Documentation and vocabulary

Goal: establish a stable terminology before changing schemas or code.

Tasks:

- Keep this page as the canonical artifact taxonomy reference.
- Add links to this page from command docs that describe discovery, bundling, and installation.
- Document current behavior separately from future proposals.
- Record every new supported filename pattern here before implementing it.

Exit criteria:

- one canonical page exists for taxonomy decisions
- command docs point to it
- roadmap items are clearly marked as proposed, not current

### Phase 2: Schema and domain model extension

Goal: make global agent variants representable in bundle and package metadata.

Tasks:

- add `agentScope` to the domain model and manifest JSON mapping
- update manifest validation rules so `agentScope` is only valid for `agent`
- update bundle schema and package schema under `.github/docs/schemas/`

Status: implemented.

### Phase 3: Discovery refinement

Goal: classify root-level agent files correctly.

Tasks:

- recognize `agents.md` at repository root as a global agent artifact
- recognize `claude.md` at repository root as a global agent artifact
- recognize `gemini.md` at repository root as a global agent artifact
- infer `agentScope = global` for those reserved root files
- infer `agentScope = additional` for `*.agent.md` and `agents/` entries

Open question:

- should `agents.md`, `claude.md`, and `gemini.md` be recognized only at repository root, or also under target roots such as `.github/` or `.ai/<target>/` during discovery?

Status: implemented for repository-root `agents.md`, `claude.md`, and `gemini.md`.

### Phase 4: Installer mapping

Goal: install agent artifacts to the right reserved location.

Tasks:

- define destination mapping for `agentScope = global`
- reserve collision-safe paths for global agent files, analogous to reserved global instruction files
- document fallback behavior for unknown targets

Implemented behavior:

- global agent files install to repository root
- additional agent files install to `<target-root>/agents/`
- the mapping is currently target-independent for global agent files

Status: implemented.

### Phase 5: Validation and tests

Goal: make the new model safe to maintain.

Tasks:

- add discovery tests for new root-level agent file shapes
- add bundle reader and manifest validator tests for new metadata
- add installation tests for target mapping behavior
- add round-trip package tests for new metadata preservation

Status: in progress.

## Documentation maintenance rules

Use these rules to keep docs synchronized with implementation changes:

1. Any change to artifact detection rules must update this page and `docs/commands/discover.md` in the same change.
2. Any change to artifact metadata must update this page, the relevant JSON schema, and packaging docs in the same change.
3. Any change to installation mapping must update this page and `docs/commands/add.md` in the same change.
4. New reserved root filenames must be listed explicitly in a dedicated section here.
5. Proposed concepts stay under a clearly marked proposal section until the code and tests exist.

## Decision log

### Accepted

- Keep the four top-level artifact kinds stable for now.
- Model agent placement with `agentScope` rather than a new top-level kind.
- Recognize `agents.md`, `claude.md`, and `gemini.md` as reserved global agent files.
- Install global agent files at repository root.

### Pending

- whether repository root and target root should both participate in discovery for global agent files
- whether `agentRole` should remain optional or become required for some agent shapes
- whether `appliesTo` should default implicitly to `['**']` or be written explicitly by tooling