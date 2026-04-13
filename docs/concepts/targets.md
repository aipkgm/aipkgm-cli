# Target model

This page defines what a deployment target should mean in `aipkgm`.

The immediate reason for this page is that a deployment target should be modeled as a single canonical string while still preserving enough structure to represent both product and host.

## Why this matters

The current implementation uses `target` for several different concerns at once:

- installer profile lookup
- install state identity
- destination root selection
- implied behavior expectations

That works only while a target is effectively synonymous with a single product and a single host.

That assumption no longer holds.

## Current implementation

Today the CLI models a target as a plain string.

Current built-in profiles:

- `github-copilot/vs-code` -> `.github`
- `github-copilot/visual-studio` -> `.github`
- `cursor/vs-code` -> `.cursor`
- `cline/vs-code` -> `.cline`
- any other valid `product/host` target -> `.ai/<product>/<host>`

This is operationally simple, but it hides an important distinction:

- two different targets can share the same repository root convention
- one product can expose different instruction models depending on host

## Verified product and host differences

The most important confirmed example is GitHub Copilot.

### GitHub Copilot in VS Code

Verified from GitHub documentation:

- repository-wide instructions via `.github/copilot-instructions.md`
- path-specific instructions via `.github/instructions/**/*.instructions.md`
- prompt files
- agent instructions support

More specifically:

- Copilot Chat in VS Code supports repository-wide instructions, path-specific instructions, and `AGENTS.md`
- Copilot cloud agent in the VS Code support matrix accepts repository-wide instructions, path-specific instructions, and agent instructions using `AGENTS.md`, `CLAUDE.md`, or `GEMINI.md`
- Copilot code review in the support matrix only guarantees repository-wide instructions

### GitHub Copilot in Visual Studio

Verified from GitHub documentation:

- repository-wide instructions via `.github/copilot-instructions.md`
- path-specific instructions via `.github/instructions/**/*.instructions.md`
- prompt files
- no documented agent-instruction support in Visual Studio Chat or Visual Studio code review

More specifically:

- Copilot Chat in Visual Studio supports repository-wide instructions and path-specific instructions
- Copilot code review in the support matrix only guarantees repository-wide instructions
- the Visual Studio documentation page for repository instructions describes only two repository instruction types, not agent instructions

### What this proves

This is enough to establish two facts:

1. `product` alone is not a sufficient key.
2. `product/host` is a better identity than a flat product name.

`github-copilot` behaves differently in VS Code and Visual Studio even though both products consume `.github/copilot-instructions.md`.

## Capabilities remain distinct from identity

Even when target identity is reduced to `product/host`, documented capabilities can still vary by usage context.

For example, GitHub Copilot documentation distinguishes support across chat, code review, and cloud-agent workflows. That variation matters for capability analysis, but it does not need to become part of the canonical target definition at this stage.

Therefore the model should separate:

- target identity
- target capabilities

## Recommended model

The recommended conceptual model is:

- target identity = `product/host`
- target capabilities = feature support documented for that target
- installer profile = path and file-name projection rules for a target identity

In other words:

- `product/host` should identify the deployment family
- capability flags should describe what that family can consume
- installer profiles should remain derived from that identity rather than from a flat alias string

## Proposed vocabulary

### Product

Examples:

- `github-copilot`
- `cursor`
- `cline`

### Host

Examples:

- `vs-code`
- `visual-studio`
- `github`
- `cli`
- `jetbrains`
- `xcode`
- `eclipse`

## Proposed target definition shape

At the conceptual level, a target should look like this:

```json
{
  "product": "github-copilot",
  "host": "vs-code"
}
```

In the current code direction, the canonical string form for this identity is:

```text
<product>/<host>
```

Example:

```text
github-copilot/vs-code
```

This is the exact normalized form suitable for storage, comparison, and status output.

For installer behavior, the profile derived from that identity would also carry mapping rules such as:

- repository root path
- global instruction projection strategy
- additional instruction namespace
- global agent projection strategy
- additional agent namespace
- prompt namespace
- supported instruction and agent forms

## Why install mapping must not be the target definition

Two targets may share the same install root and still not be equivalent.

Example:

- `github-copilot/vs-code`
- `github-copilot/visual-studio`

Both can reasonably project repository-wide instructions into `.github`, but they do not support the same set of repository instruction types.

That means `.github` is not the target identity. It is only one property of the target profile.

## Recommended decisions

### Decision 1

Do not treat flat names such as `copilot` as valid canonical target definitions.

### Decision 2

Define canonical target identity as a single `product/host` string.

This is the smallest change that correctly models the confirmed differences between GitHub Copilot in VS Code and GitHub Copilot in Visual Studio.

The normalized string representation should be `<product>/<host>`.

### Decision 3

Separate target identity from target capabilities.

This is necessary because support for `AGENTS.md`, path-specific instructions, and other artifact forms is not uniform across all documented contexts.

## Migration implications for the codebase

If the codebase adopts this model, the current flat `target` string will need to be split conceptually into at least two layers:

1. a user-facing target selector
2. an internal normalized target definition

Current code areas affected later:

- `add` target parsing and defaulting
- installer profile lookup
- install state persistence
- status and remove filtering by target
- docs that currently describe targets as a single name

Installation state should store the canonical normalized string, not an alternate or abbreviated form.

The current fallback convention `.ai/<target>` should also be reconsidered. It is fine as an implementation fallback, but it should not be treated as a canonical target model.

## Short-term recommendation

Before changing CLI syntax, the project should first adopt this conceptual model in documentation and internal design:

- canonical target identity: `product/host`
- installer mapping derived from a target profile, not from a raw string alone

This keeps the next code changes narrow and avoids hard-coding another round of ambiguous aliases.

## Open questions

- should `github-copilot/github` be modeled as an installable target, or only as a capability reference for repository-hosted workflows?
- should unknown targets require both `product` and `host`, or continue to allow a generic fallback profile?