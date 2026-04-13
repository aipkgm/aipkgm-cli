# `aipkgm source`

> Manage package sources.

## Synopsis

```
aipkgm source <list|add|remove|rm> [options]
```

## Description

The `source` command manages the package sources used by [`aipkgm update`](update.md) and
[`aipkgm list`](list.md) to discover available packages. Sources are stored globally and
each defines a protocol (`http` or `filesystem`) and an index location pointing to an
`aipkgm.index.json` file.

---

## Sub-commands

### `source list`

List all configured package sources.

```
aipkgm source list [--format <text|json>]
```

#### Options

| Option | Required | Default | Description |
|--------|----------|---------|-------------|
| `--format <text\|json>` | No | `text` | Output format. |

#### Examples

```shell
aipkgm source list
```

```shell
aipkgm source list --format json
```

---

### `source add`

Add a new package source.

```
aipkgm source add --name <name> --protocol <http|filesystem> --index <value>
```

#### Options

| Option | Required | Description |
|--------|----------|-------------|
| `--name <name>` | Yes | Stable source name used by commands such as `aipkgm add`. |
| `--protocol <http\|filesystem>` | Yes | Source protocol. |
| `--index <value>` | Yes | Path or URL to the `aipkgm.index.json` file. |

#### Examples

Add a local file system source:

```shell
aipkgm source add --name local-packages --protocol filesystem --index ./packages/aipkgm.index.json
```

Add a remote HTTP source:

```shell
aipkgm source add --name shared-feed --protocol http --index https://packages.example.com/aipkgm.index.json
```

---

### `source remove`

Remove a configured package source. Alias: `source rm`.

```
aipkgm source remove --name <name>
```

#### Options

| Option | Required | Description |
|--------|----------|-------------|
| `--name <name>` | Yes | Source name to remove. |

#### Examples

```shell
aipkgm source remove --name local-packages
```

```shell
aipkgm source rm --name shared-feed
```

---

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Operation completed successfully. |
| `1` | Error — unknown sub-command, missing options, duplicate source, or source not found. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| No sub-command | *(usage displayed)* | Provide a sub-command: `list`, `add`, or `remove`. |
| Unknown sub-command | `Unknown sub-command '<name>'.` | Use `list`, `add`, `remove`, or `rm`. |
| Duplicate source name | `Source name already exists: <name>` | Choose another source name or remove the existing one first. |
| Duplicate source | `Source already exists: <protocol> <index>` | The source is already configured. |
| Source not found | `Source not found: <name>` | Verify the source name matches an existing source. |
| Missing `--name` | `Option '--name' is required.` | Provide the source name. |
| Missing `--protocol` | `Option '--protocol' is required.` | Provide the source protocol. |
| Missing `--index` | `Option '--index' is required.` | Provide the index location. |

## See also

- [`aipkgm index`](index.md) — Generate an index file to use as a source.
- [`aipkgm list`](list.md) — List packages from configured sources.
- [`aipkgm update`](update.md) — Check for updates from configured sources.
