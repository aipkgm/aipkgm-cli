# `aipkgm init`

> Initialize a repository for AI package consumption.

## Synopsis

```
aipkgm init [--path <directory>] [--register-as <name>]
```

## Description

The `init` command prepares a repository so that AI artifact packages can be installed into it.
It creates a `.aipkgm` state directory at the root of the target repository. This directory is
used by other commands (`add`, `update`) to track installed packages and configuration.

Running `init` on an already-initialized repository is safe and produces no changes.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--path <directory>` | `-p` | No | Current directory | Path to the repository to initialize. |
| `--register-as <name>` | `-r` | No | — | Register the repository path under a reusable alias in the global CLI configuration. |

## Examples

### Initialize the current directory

```shell
aipkgm init
```

### Initialize a specific repository

```shell
aipkgm init --path /home/user/my-project
```

### Initialize and register a repository alias

```shell
aipkgm init --path /home/user/my-project --register-as my-project
```

## Behavior

1. Resolves the repository path (defaults to the current working directory).
2. Verifies the directory exists.
3. Checks whether a `.aipkgm` directory already exists.
4. If already initialized, prints a message and exits successfully.
5. Creates the `.aipkgm` state directory.
6. Marks the directory as hidden.
7. If `--register-as` is provided, stores the resolved repository path in `aipkgm.config.json` under the provided alias.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Repository initialized successfully, or already initialized. |
| `1` | Error — directory not found, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Directory not found | `Repository directory not found: '<path>'.` | Verify the path exists and is accessible. |
| Empty alias | `Option '--register-as' cannot be empty.` | Provide a non-empty alias name. |
| Permission denied | *(OS-level error)* | Check file system permissions. |

## See also

- [`aipkgm add`](add.md) — Install a package into an initialized repository.
- [`aipkgm repository`](repository.md) — Manage registered repository aliases.
- [`aipkgm source`](source.md) — Configure package sources before adding packages.
