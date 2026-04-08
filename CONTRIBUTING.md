# Contributing

Thank you for considering a contribution to AI Package Manager.

## Project direction

This project is currently centered on three ideas:

- a minimal canonical manifest for AI development artifacts
- a strict and inspectable `.aipkg` package format
- target adapters that stay separate from the core model

Please keep those boundaries in mind when proposing changes.

## External standards

When a practical standard already exists, prefer following it instead of inventing a parallel format.

At the moment, canonical `skill` artifacts follow the Agent Skills specification at `https://agentskills.io/specification`.

## Good contribution areas

Contributions are especially welcome in these areas:

- manifest modeling and validation
- package read, write, and inspect behavior
- deterministic install and update behavior
- tests and golden files
- documentation and examples
- target adapters that do not leak platform-specific concerns into the manifest model

## Before you implement

If you plan to add or change behavior:

1. review `README.md`
2. review `.github/copilot-instructions.md`
3. review the relevant notes under `.github/docs`
4. prefer small, explicit changes

## Implementation expectations

- keep the CLI entry points thin
- keep manifest models independent from serialization attributes
- keep the manifest model independent from GitHub-specific layouts
- treat `.aipkg` as a package container, not as a target-specific install script
- avoid speculative abstractions or plugin systems
- add or update tests when behavior changes
- update documentation when public behavior or formats change

## Development notes

- main code lives in `src/aipkgm`
- tests live in `tests/aipkgm.Tests`
- command documentation lives in `docs/commands`
- internal product and architecture notes live in `.github/docs`

## Pull requests

When opening a pull request, try to include:

- the problem being solved
- the chosen approach
- any manifest or CLI behavior changes
- tests or validation added
- documentation updates made

Keeping changes focused and reviewable will help the project accept contributions more easily.
