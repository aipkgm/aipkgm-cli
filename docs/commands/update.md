# `aipkgm update`

> Update installed packages from configured sources.

## Synopsis

```
aipkgm update [--path <directory> | --repository <name>]
```

## Description

The `update` command scans configured package sources for newer versions of installed packages.
It compares the versions recorded in the installation state against the latest versions available
in the package indexes.

The repository must be initialized with [`aipkgm repository init`](repository.md#init) and have at least one
configured source (see [`aipkgm source`](source.md)).

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--path <directory>` | `-p` | No | Current directory | Path to the initialized repository. Mutually exclusive with `--repository`. |
| `--repository <name>` | `-r` | No | — | Registered repository alias to scan. Mutually exclusive with `--path`. |

## Examples

### Check for updates in the current directory

```shell
aipkgm update
```

### Check for updates in a specific repository

```shell
aipkgm update --path /home/user/my-project
```

### Check for updates in a registered repository

```shell
aipkgm update --repository my-project
```

## Behavior

1. Resolves the repository path from `--path`, `--repository`, or the current directory.
2. Verifies the repository is initialized.
3. Reads configured package sources.
4. Reads the current installation state.
5. Queries package indexes from all configured sources.
6. Compares installed versions against the latest available versions (SemVer).
7. Reports the number of installed packages, sources checked, and available updates.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Update scan completed successfully. |
| `1` | Error — repository not initialized, source unavailable, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Repository not initialized | `Repository is not initialized. Run 'aipkgm repository init --path <path>'.` | Run [`aipkgm repository init`](repository.md#init) first. |
| Conflicting repository selectors | `Specify either '--path' or '--repository', not both.` | Provide only one repository selector. |
| Unknown repository alias | `Repository alias '<name>' is not configured.` | Register the repository first with [`aipkgm repository init`](repository.md#init) or [`aipkgm repository add`](repository.md#add). |
| No sources configured | *(empty source list)* | Add a source with [`aipkgm source add`](source.md). |
| Source unreachable | *(I/O or HTTP error)* | Verify the source URL or file path is accessible. |

## See also

- [`aipkgm add`](add.md) — Install packages for the first time.
- [`aipkgm repository`](repository.md) — Manage the aliases accepted by `--repository`.
- [`aipkgm source`](source.md) — Manage package sources.
- [`aipkgm list`](list.md) — List all available packages from sources.
