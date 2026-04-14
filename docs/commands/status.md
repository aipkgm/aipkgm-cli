# `aipkgm status`

> List deployed package artifacts and optionally verify integrity.

## Synopsis

```shell
aipkgm status [--path <directory>] [--integrity] [--json]
```

## Description

The `status` command reads `.aipkgm/installations.json` from a repository and reports the installed
packages, their deployment targets, and their tracked output paths. With `--integrity`, it also
recomputes artifact hashes to detect drift from the originally installed content.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--path <directory>` | `-p` | No | Current directory | Repository path to inspect. |
| `--integrity` | `-i` | No | `false` | Recompute deployed artifact hashes and report modified or missing content. |
| `--json` | — | No | `false` | Emit structured JSON output. |

## Behavior

Without `--integrity`, the command lists installed packages and tracked deployment destinations.

With `--integrity`, the command compares the current deployed content with the stored integrity value from `installations.json`.

With `--json`, the command writes an object with a `packages` array. Each package includes `packageId`, `packageVersion`, `target`, `files`, and `status` when integrity checking is enabled.

File states:

- `Original` — deployed content matches the stored hash
- `Modified` — deployed content exists but no longer matches the stored hash
- `Missing` — tracked deployment path no longer exists
- `Unknown` — no stored hash is available for the tracked deployment

## Examples

### Inspect the current repository

```shell
aipkgm status
```

### Inspect a specific repository and verify integrity

```shell
aipkgm status --path /home/user/my-project --integrity
```

### Emit JSON output

```shell
aipkgm status --json
```

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Status retrieved successfully. |
| `1` | Error — invalid arguments, repository not found, or repository not initialized. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Repository directory not found | `Repository directory not found: '<path>'.` | Verify the repository path exists. |
| Repository not initialized | `Repository is not initialized. Run 'aipkgm repository init --path <path>'.` | Initialize the repository first with [`aipkgm repository init`](repository.md#init). |

## See also

- [`aipkgm add`](add.md) — Install packages tracked by status.
- [`aipkgm update`](update.md) — Update installed packages in a repository.
- [`aipkgm repository init`](repository.md#init) — Initialize a repository before package installation.
