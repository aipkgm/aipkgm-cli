# `aipkgm remove`

> Remove an installed package from a repository.

## Synopsis

```
aipkgm remove <package-id> [--target <name>] [--path <directory>] [--force]
```

## Description

The `remove` command deletes artifacts previously installed by [`aipkgm add`](add.md). It reads
`.aipkgm/installations.json`, resolves the tracked package installation, validates the tracked paths,
deletes the tracked content, and updates installation state.

The repository must be initialized with [`aipkgm repository init`](repository.md#init) before package state can be removed.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `<package-id>` | — | Yes | — | Installed package identifier to remove. |
| `--target <name>` | `-t` | No | — | Required when the same package is installed for multiple targets. |
| `--path <directory>` | `-p` | No | Current directory | Repository path to remove from. |
| `--force` | `-f` | No | `false` | Remove tracked content even when integrity validation detects local modifications or unknown integrity. |

## Examples

### Remove a package from the current repository

```shell
aipkgm remove company.bundle
```

### Remove a package from a specific target

```shell
aipkgm remove company.bundle --target github-copilot/vs-code --path /home/user/my-project
```

### Force removal of modified tracked content

```shell
aipkgm remove company.bundle --force
```

## Behavior

1. Resolves the repository path.
2. Verifies the repository directory exists and is initialized (`.aipkgm` directory present).
3. Loads `.aipkgm/installations.json`.
4. Resolves the installed package entry by package id and optional `--target`.
5. Recomputes integrity for tracked paths that still exist.
6. Refuses removal when tracked content is modified or has unknown integrity unless `--force` is specified.
7. Deletes tracked files or directories recorded for the selected installation.
8. Removes now-empty parent directories under the repository root.
9. Writes the updated installation state back to `.aipkgm/installations.json`.

Missing tracked files are treated as already absent and are removed from installation state.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Package removed successfully. |
| `1` | Error — package not installed, target ambiguous, repository not initialized, integrity check blocked removal, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing package id | `A package id is required.` | Provide the installed package id to remove. |
| Package not installed | `Package '<id>' is not installed.` | Check installed packages with [`aipkgm status`](status.md). |
| Multiple targets | `Package '<id>' is installed for multiple targets. Specify '--target'.` | Re-run with `--target`. |
| Modified tracked content | `Tracked content was modified ... Re-run with '--force' to remove anyway.` | Restore the tracked content or use `--force`. |
| Repository not initialized | `Repository is not initialized. Run 'aipkgm repository init --path <path>'.` | Run [`aipkgm repository init`](repository.md#init) first. |

## See also

- [`aipkgm add`](add.md) — Install a package into a repository.
- [`aipkgm status`](status.md) — Inspect installed packages and integrity state.
- [`aipkgm update`](update.md) — Check installed packages against configured sources.
