# `aipkgm add`

> Install a package into a repository.

## Synopsis

```
aipkgm add --package <file.aipkg> [--path <directory> | --repository <name>] [--target <name>]
```

## Description

The `add` command installs artifacts from a `.aipkg` package into a repository. It reads the
package manifest, resolves target-specific destinations for the specified target, and copies artifacts
to those destinations.

The canonical reference for artifact kinds, metadata, and installation semantics is
[`docs/concepts/artifacts.md`](../concepts/artifacts.md).

The repository must be initialized with [`aipkgm init`](init.md) before packages can be added.
Installation state is recorded in `.aipkgm/installations.json` for future updates.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--package <file>` | `-k` | Yes | — | Path to the `.aipkg` package file to install. |
| `--path <directory>` | `-p` | No | Current directory | Repository path to install into. Mutually exclusive with `--repository`. |
| `--repository <name>` | `-r` | No | — | Registered repository alias to install into. Mutually exclusive with `--path`. |
| `--target <name>` | `-t` | No | `copilot` | Install target resolved by the CLI installer strategy. |

## Examples

### Install a package into the current directory

```shell
aipkgm add --package ./packages/csharp-development.aipkg
```

### Install into a specific repository with an explicit target

```shell
aipkgm add --package ./packages/csharp-development.aipkg --path /home/user/my-project --target copilot
```

### Install into a registered repository

```shell
aipkgm add --package ./packages/csharp-development.aipkg --repository my-project --target copilot
```

### Using short options

```shell
aipkgm add -k ./packages/csharp-development.aipkg -p . -t copilot
```

## Behavior

1. Resolves the package path and the target repository from `--path`, `--repository`, or the current directory.
2. Verifies the repository directory exists and is initialized (`.aipkgm` directory present).
3. Reads and validates the package manifest.
4. Resolves destination mappings for `--target` in installer code.
   - Instruction artifacts are installed under the target profile's `instructions/` directory.
   - Agent artifacts with `agentScope = global` are installed at repository root using their reserved file name, currently `agents.md`, `claude.md`, or `gemini.md`.
   - Other agent artifacts are installed under the target profile's `agents/` directory.
   - The reserved root instruction file for a profile (for example `.github/copilot-instructions.md` or `.cursor/instructions.md`) is not written by `add`.
5. Builds extraction plans for each resolved mapping.
6. Checks for destination collisions (no silent overwrite).
7. Extracts artifacts to their mapped destinations.
8. Records installation state in `.aipkgm/installations.json`.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Package installed successfully. |
| `1` | Error — repository not initialized, target not found, collision detected, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing `--package` | `Option '--package' is required.` | Provide the path to the `.aipkg` file. |
| Conflicting repository selectors | `Specify either '--path' or '--repository', not both.` | Provide only one repository selector. |
| Unknown repository alias | `Repository alias '<name>' is not configured.` | Register the repository first with [`aipkgm init`](init.md). |
| Repository not initialized | `Repository is not initialized. Run 'aipkgm init --path <path>'.` | Run [`aipkgm init`](init.md) first. |
| Invalid target | `Install target '<name>' is invalid.` | Use a portable target name (`a-z`, `0-9`, `.`, `_`, `-`). |
| Destination collision | *(collision details)* | Resolve conflicting files before installing. |

Known target profiles include `copilot`, `cursor`, and `cline`.
Unknown but valid target names use the fallback convention under `.ai/<target>/...`.

For a package containing a single instruction, the destination is still namespaced under `instructions/` to avoid colliding with a repository-managed main instruction file.

Global agent files are target-independent and are written to repository root.

## See also

- [`aipkgm init`](init.md) — Initialize a repository before adding packages.
- [`aipkgm repository`](repository.md) — Manage the aliases accepted by `--repository`.
- [`aipkgm update`](update.md) — Update previously installed packages.
- [`aipkgm bundle`](bundle.md) — Generate a bundle definition for package creation.
- [`aipkgm pack`](pack.md) — Create a `.aipkg` package to install.
- [`Artifact taxonomy and roadmap`](../concepts/artifacts.md) — Current classification rules and installation design direction.
