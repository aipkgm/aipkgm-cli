# `aipkgm repository`

> Manage registered repositories.

## Synopsis

```
aipkgm repository <list|add|update|remove|rm> [options]
```

## Description

The `repository` command manages the global aliases used by commands such as [`aipkgm add`](add.md),
[`aipkgm update`](update.md), and [`aipkgm init`](init.md). Repository aliases map a stable name to a
local repository path stored in `aipkgm.config.json`.

## Sub-commands

### `list`

Lists registered repositories.

#### Synopsis

```shell
aipkgm repository list [--format <text|json>]
```

#### Options

| Option | Required | Default | Description |
|--------|----------|---------|-------------|
| `--format <text|json>` | No | `text` | Output format. |

### `add`

Adds a new repository alias.

#### Synopsis

```shell
aipkgm repository add --name <name> --path <directory>
```

#### Options

| Option | Required | Description |
|--------|----------|-------------|
| `--name <name>` | Yes | Repository alias to create. |
| `--path <directory>` | Yes | Repository path to store for the alias. |

### `update`

Updates an existing repository alias.

#### Synopsis

```shell
aipkgm repository update --name <name> --path <directory>
```

#### Options

| Option | Required | Description |
|--------|----------|-------------|
| `--name <name>` | Yes | Repository alias to update. |
| `--path <directory>` | Yes | Replacement repository path. |

### `remove`

Removes a registered repository alias.

#### Synopsis

```shell
aipkgm repository remove --name <name>
```

The alias `rm` is also supported.

#### Options

| Option | Required | Description |
|--------|----------|-------------|
| `--name <name>` | Yes | Repository alias to remove. |

## Examples

### List registered repositories

```shell
aipkgm repository list
```

### Add a repository alias

```shell
aipkgm repository add --name my-project --path /home/user/my-project
```

### Update a repository alias

```shell
aipkgm repository update --name my-project --path /home/user/renamed-project
```

### Remove a repository alias

```shell
aipkgm repository remove --name my-project
```

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Command completed successfully. |
| `1` | Error — invalid arguments, duplicate alias, missing alias, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Duplicate alias on `add` | `Repository alias already exists: <name>` | Use another name or run `update`. |
| Missing alias on `update` or `remove` | `Repository alias not found: <name>` | Check the alias name with `list` first. |
| Invalid alias name | `Repository alias '<name>' has invalid name. Supported characters: letters, digits, '-', '_' and '.'.` | Use a portable alias name. |

## See also

- [`aipkgm init`](init.md) — Initialize and optionally register a repository alias.
- [`aipkgm add`](add.md) — Install a package into a registered repository.
- [`aipkgm update`](update.md) — Scan a registered repository for package updates.
