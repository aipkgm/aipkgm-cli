# Agent model

This page refines how `aipkgm` should model agent artifacts beyond the current `kind = agent` and `agentScope` fields.

It separates three concerns that should not be collapsed into a single property:

1. placement of the artifact in the repository
2. role of the agent in the agent ecosystem
3. applicability of the agent to parts of the project

This page should be read with one product rule in mind: agent modeling should stay canonical-first, and target-specific adaptation should happen as late as possible, ideally at deployment time.

## Current implemented model

The current implementation supports:

- `kind = agent`
- `agentScope = global | additional`
- `agentRole = primary | subagent`
- `appliesTo = [<pattern>, ...]`

Current meaning of `agentScope`:

- `global` means a reserved root-level agent file installed at repository root
- `additional` means an agent artifact installed under the target's `agents/` namespace

Reserved global agent file names currently supported:

- `agents.md`
- `claude.md`
- `gemini.md`

`agentScope` participates in installation semantics. `agentRole` and `appliesTo` are currently declarative metadata carried through validation and package/bundle round-trip.

## Problem statement

The current model is sufficient to decide where an agent artifact goes, but it is not sufficient to express:

- whether an agent is the primary entry point or a specialized sub-agent
- whether an agent applies to the whole repository or only to part of the project structure
- whether an agent is general-purpose or constrained to a domain such as frontend, infra, docs, or tests

If these concerns are all pushed into `agentScope`, the field becomes ambiguous and hard to validate.

There is a second risk as well: if target-specific filenames are treated as canonical source conventions, the model starts reflecting client ecosystems instead of defining its own stable package vocabulary.

## Recommended conceptual model

Keep `kind = agent`, but separate the dimensions explicitly.

Also keep a strong boundary between:

- canonical agent intent, which belongs in package metadata
- target-specific projection, which belongs in deployment mapping

## Canonical source standard

For agents specifically, the canonical-first rule is:

- `AGENTS.md` is the canonical authored shape for the repository-wide primary agent artifact
- `<name>.agent.md` is the canonical authored shape for additional or specialized agents
- `agents.md`, `claude.md`, and `gemini.md` are deployment aliases, not preferred canonical source names

This is the intended authoring convention for agent artifacts. It gives the project one stable authoring convention while still supporting multiple target ecosystems.

### Why `AGENTS.md` is the right canonical name

It is stronger than an internal ad hoc name such as `global.agent.md` because it aligns with an emerging open standard:

- `AGENTS.md` is explicitly positioned as a cross-tool format
- the standard presents itself as working across multiple coding agents and tools
- GitHub Copilot is listed in that ecosystem, which makes it a materially stronger candidate than a project-local convention

This also keeps filename semantics narrow:

- filename expresses canonical placement intent
- metadata expresses role and applicability
- deployment profile expresses target-specific projection

### 1. Placement

Field:

- `agentScope`

Purpose:

- answers where the artifact belongs physically in the repository/package model

Important nuance:

- this should describe canonical placement semantics such as global vs additional
- it should not become a proxy for target-specific filenames

Values:

- `global`
- `additional`

Examples:

- `AGENTS.md` at repository root -> `agentScope = global`
- `agents/reviewer.agent.md` -> `agentScope = additional`

Long-term preference:

- canonical metadata should say “global primary agent” or “additional agent”
- canonical source content should preferably use `AGENTS.md` or `<name>.agent.md`
- the installer should decide whether that becomes `agents.md`, `claude.md`, `gemini.md`, or another target-specific file

### 2. Role

Field:

- `agentRole`

Purpose:

- answers what the agent is in the orchestration model

Recommended initial values:

- `primary` — main general-purpose agent entry point
- `subagent` — specialized or delegated agent intended to be invoked for narrower tasks

Examples:

- `AGENTS.md` used as the main repository-wide agent contract -> `agentRole = primary`
- `agents/reviewer.agent.md` used only for review or diagnostics -> `agentRole = subagent`

### 3. Applicability

Field:

- `appliesTo`

Purpose:

- answers where in the project structure the agent is intended to apply

Recommended shape:

- array of repo-relative glob-like patterns

Examples:

- `['**']` for whole-repository usage
- `['src/web/**']` for frontend specialization
- `['docs/**', 'README.md']` for documentation workflows
- `['tests/**', 'src/**']` for testing or quality agents

## Why these dimensions should stay separate

`global`, `specialized`, and `subagent` are not mutually exclusive concepts.

An agent can be:

- global and primary
- global and specialized
- additional and primary inside a target namespace
- additional and specialized as a sub-agent

Likewise, “depends on project structure” is not a placement concern. It is an applicability concern.

This is the core reason not to overload `agentScope`.

## Target schema v2

This schema is now partially implemented:

- `agentRole` and `appliesTo` are supported in bundle/package metadata and round-trip through the CLI
- they are validated
- they are not inferred by `discover`
- they are not consumed by `add`

### Minimal v2 extension

```json
{
  "id": "reviewer-agent",
  "kind": "agent",
  "path": "artifacts/agents/reviewer.agent.md",
  "agentScope": "additional",
  "agentRole": "subagent",
  "appliesTo": [
    "src/**",
    "tests/**"
  ]
}
```

### Example: global primary agent

```json
{
  "id": "global-claude-agent",
  "kind": "agent",
  "path": "AGENTS.md",
  "agentScope": "global",
  "agentRole": "primary",
  "appliesTo": [
    "**"
  ]
}
```

### Example: specialized docs sub-agent

```json
{
  "id": "docs-agent",
  "kind": "agent",
  "path": "artifacts/agents/docs.agent.md",
  "agentScope": "additional",
  "agentRole": "subagent",
  "appliesTo": [
    "docs/**",
    "README.md"
  ]
}
```

## Validation rules for v2

Recommended rules:

1. `agentScope` stays valid only for `kind = agent`
2. `agentRole` is valid only for `kind = agent`
3. `appliesTo` is valid only for `kind = agent`
4. `agentScope = global` is allowed only for reserved root-level file names currently recognized by the installer
5. `appliesTo` must contain at least one non-empty pattern when present
6. duplicated `appliesTo` entries should be rejected
7. `agentRole = primary` should be allowed for both `global` and `additional`
8. `agentRole = subagent` should be allowed for both `global` and `additional`

Non-rule for now:

- do not require `appliesTo` on every agent yet; defaulting to repository-wide behavior is operationally simpler

## Discovery behavior for v2

Discovery should remain conservative.

Current behavior:

- continue inferring `agentScope`
- do not infer `agentRole`
- do not infer `appliesTo`

Preferred future direction:

- keep discovery limited to a small set of canonical conventions
- avoid expanding discovery every time a target ecosystem introduces another reserved file name
- treat target-specific root filenames as compatibility inputs or deployment aliases, not as the center of the package model
- prefer recognizing canonical source names such as `AGENTS.md` over accumulating more target-specific aliases

Reason:

- placement is structurally observable from file name and location
- role and applicability are author intent, not reliable filesystem signals

This means `discover` can keep producing a useful draft while leaving intent-level metadata for manual editing or future conventions.

## Installation behavior for v2

Installation should continue to depend only on placement metadata.

Current behavior:

- installer uses `agentScope`
- installer ignores `agentRole`
- installer ignores `appliesTo`

Reason:

- `agentRole` and `appliesTo` are semantic metadata for downstream consumers, not physical placement rules

This keeps installation deterministic and avoids coupling packaging to orchestration semantics.

This is also where target specialization should primarily live:

- canonical artifact metadata in the package
- target-specific filename/path mapping in installer profiles

For example:

- canonical source artifact `AGENTS.md`
- target profile honoring the open standard directly -> deploy as `AGENTS.md`
- target legacy alias profile -> deploy as `agents.md`
- target Claude-oriented profile -> deploy as `claude.md`
- target Gemini-oriented profile -> deploy as `gemini.md`

## Remaining implementation order

1. keep the model documented as the source of truth
2. decide which agent conventions are truly canonical and which are only deployment aliases
3. decide whether `discover` should ever emit defaults for `agentRole` or `appliesTo`
4. decide whether any runtime/consumer should interpret `appliesTo`
5. only then add behavior beyond round-trip and validation

## Recommended stance on naming

Short term:

- keep `agentScope` as implemented to avoid churn

Long term option:

- if the codebase later introduces a real notion of runtime or semantic scope, consider renaming `agentScope` to `agentPlacement`

That rename should only happen if the team feels the ambiguity is becoming operationally expensive.

## Open questions

- should `agentRole` be optional forever, or required once an artifact is explicitly declared as global?
- should `appliesTo = ['**']` be materialized explicitly by tooling, or stay implicit when omitted?
- should future specialized agent file names be modeled as installer-recognized reserved names, or kept as regular additional agents?
- should there ever be a distinction between `subagent` and `specialized`, or is `subagent` enough as the only non-primary role?
- should currently recognized root files such as `claude.md` and `gemini.md` remain part of discovery, or should they be demoted to deployment-time aliases of a canonical global agent artifact?
- should the project accept both `AGENTS.md` and `agents.md` as inputs during discovery, while treating `AGENTS.md` as the canonical authored form?
