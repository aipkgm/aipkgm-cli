# `aipkgm list`

> List available packages from configured sources.

## Synopsis

```
aipkgm list [--filter <pattern>] [--format <text|json>] [--refresh]
```

## Description

The `list` command queries all configured package sources and displays the available packages.
Results are cached locally; use `--refresh` to force a fresh read from sources.

At least one source must be configured (see [`aipkgm source`](source.md)).

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--filter <pattern>` | `-f` | No | — | Filter packages by ID (substring, case-insensitive). |
| `--format <text\|json>` | — | No | `text` | Output format. |
| `--refresh` | — | No | `false` | Force cache refresh from sources. |

## Examples

### List all available packages

```shell
aipkgm list
```

### Filter by package name

```shell
aipkgm list --filter csharp
```

### Output as JSON

```shell
aipkgm list --format json
```

### Force a cache refresh

```shell
aipkgm list --refresh
```

## Behavior

1. Reads configured package sources.
2. If `--refresh` is specified, invalidates the local cache.
3. Queries each source for available packages (using cache when available).
4. Applies the `--filter` substring match if provided.
5. Sorts results alphabetically by package ID, then by version.
6. Displays results in the requested format.
7. Reports source errors on stderr without stopping the listing.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Listing completed successfully. |
| `1` | Error — no sources configured, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| No sources configured | `No source configured.` | Add a source with [`aipkgm source add`](source.md). |
| Source unreachable | *(I/O or HTTP error on stderr)* | Verify the source URL or file path. |
| Invalid format | `Option '--format' supports only 'text' or 'json'.` | Use `text` or `json`. |

## See also

- [`aipkgm source`](source.md) — Manage package sources.
- [`aipkgm add`](add.md) — Install a listed package.
- [`aipkgm update`](update.md) — Check for updates to installed packages.
