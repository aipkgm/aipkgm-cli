# `aipkgm add`

> Install a package into a repository.

## Synopsis

```
aipkgm add --package <file.aipkg> [--path <directory> | --repository <name>] [--target <name>]
or: aipkgm add <package-id> --source <name> [--version <value>] [--path <directory> | --repository <name>] [--target <name>]
```

## Description

The `add` command installs artifacts from a `.aipkg` package into a repository. The package can be
provided either as a local file with `--package` or by package ID from a configured source with
`--source`. In both cases, the command reads the package manifest, resolves target-specific
destinations for the selected target, and copies artifacts to those destinations.

The canonical reference for artifact kinds, metadata, and installation semantics is
[`docs/concepts/artifacts.md`](../concepts/artifacts.md).

The repository must be initialized with [`aipkgm repository init`](repository.md#init) before packages can be added.
Installation state is recorded in `.aipkgm/installations.json` for future updates.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--package <file>` | `-k` | Conditional | — | Path to the local `.aipkg` package file to install. Mutually exclusive with the positional package ID form. |
| `<package-id>` | — | Conditional | — | Package ID to resolve from a configured source. Mutually exclusive with `--package`. |
| `--source <name>` | `-s` | Conditional | — | Source name used to resolve a package by ID. Required when using the package ID form. |
| `--version <value>` | `-v` | No | Latest available version | Exact package version to install from the selected source. |
| `--path <directory>` | `-p` | No | Current directory | Repository path to install into. Mutually exclusive with `--repository`. |
| `--repository <name>` | `-r` | No | — | Registered repository alias to install into. Mutually exclusive with `--path`. |
| `--target <name>` | `-t` | No | `github-copilot/vs-code` | Install target resolved by the CLI installer strategy. |

The canonical target form is a single string using the shape `product/host`.

Examples:

- `github-copilot/vs-code`
- `github-copilot/visual-studio`
- `cursor/vs-code`

## Examples

### Install a package into the current directory

```shell
aipkgm add --package ./packages/csharp-development.aipkg
```

### Install the latest package version from a configured source

```shell
aipkgm add csharp-development --source shared-feed
```

### Install a specific package version from a configured source

```shell
aipkgm add csharp-development --source shared-feed --version 1.2.0
```

### Install into a specific repository with an explicit target

```shell
aipkgm add --package ./packages/csharp-development.aipkg --path /home/user/my-project --target github-copilot/vs-code
```

### Install into a registered repository

```shell
aipkgm add --package ./packages/csharp-development.aipkg --repository my-project --target github-copilot/vs-code
```

### Using short options

```shell
aipkgm add -k ./packages/csharp-development.aipkg -p . -t github-copilot/vs-code
```

## Behavior

1. Resolves the package reference from either `--package` or `<package-id> --source <name>`.
2. Resolves the target repository from `--path`, `--repository`, or the current directory.
3. When installing by package ID, loads the configured source, reads its index, and selects either the requested version or the latest available version.
4. Verifies the repository directory exists and is initialized (`.aipkgm` directory present).
5. Reads and validates the package manifest.
6. Resolves destination mappings for `--target` in installer code.
   - Instruction artifacts are installed under the target profile's `instructions/` directory.
   - Agent artifacts with `agentScope = global` are installed at repository root using their reserved file name, currently `agents.md`, `claude.md`, or `gemini.md`.
   - Other agent artifacts are installed under the target profile's `agents/` directory.
   - The reserved root instruction file for a profile (for example `.github/copilot-instructions.md` or `.cursor/instructions.md`) is not written by `add`.
7. Builds extraction plans for each resolved mapping.
8. Checks for destination collisions (no silent overwrite).
9. Extracts artifacts to their mapped destinations.
10. Records installation state in `.aipkgm/installations.json`.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Package installed successfully. |
| `1` | Error — repository not initialized, target not found, collision detected, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing package reference | `A package reference is required.` | Provide either `--package <file>` or `<package-id> --source <name>`. |
| Conflicting package selectors | `Specify either '--package' or a package id, not both.` | Use only one package reference mode. |
| Missing `--source` for package ID mode | `Option '--source' is required when installing by package id.` | Provide the source name when using a package ID. |
| Unsupported `--source` with local package | `Option '--source' is only supported when installing by package id.` | Remove `--source` when using `--package`. |
| Unsupported `--version` with local package | `Option '--version' is only supported when installing by package id.` | Remove `--version` when using `--package`. |
| Conflicting repository selectors | `Specify either '--path' or '--repository', not both.` | Provide only one repository selector. |
| Unknown repository alias | `Repository alias '<name>' is not configured.` | Register the repository first with [`aipkgm repository init`](repository.md#init) or [`aipkgm repository add`](repository.md#add). |
| Unknown source | `Source '<name>' is not configured.` | Register the source first with [`aipkgm source add`](source.md). |
| Package not found in source | `Package '<id>' was not found in source '<name>'.` | Verify the package ID and source contents. |
| Package version not found in source | `Package '<id>' version '<version>' was not found in source '<name>'.` | Choose an available version or omit `--version` to install the latest one. |
| Repository not initialized | `Repository is not initialized. Run 'aipkgm repository init --path <path>'.` | Run [`aipkgm repository init`](repository.md#init) first. |
| Invalid target | `Install target '<name>' is invalid.` | Use the canonical `product/host` form with portable segments. |
| Destination collision | *(collision details)* | Resolve conflicting files before installing. |

Known canonical target selectors include `github-copilot/vs-code`, `github-copilot/visual-studio`, `cursor/vs-code`, and `cline/vs-code`.
Unknown valid canonical selectors use the fallback convention under `.ai/<product>/<host>/...`.

For a package containing a single instruction, the destination is still namespaced under `instructions/` to avoid colliding with a repository-managed main instruction file.

Global agent files are target-independent and are written to repository root.

## See also

- [`aipkgm repository init`](repository.md#init) — Initialize a repository before adding packages.
- [`aipkgm repository`](repository.md) — Manage the aliases accepted by `--repository`.
- [`aipkgm update`](update.md) — Update previously installed packages.
- [`aipkgm bundle`](bundle.md) — Generate a bundle definition for package creation.
- [`aipkgm pack`](pack.md) — Create a `.aipkg` package to install.
- [`Artifact taxonomy and roadmap`](../concepts/artifacts.md) — Current classification rules and installation design direction.
