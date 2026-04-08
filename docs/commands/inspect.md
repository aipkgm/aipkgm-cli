# `aipkgm inspect`

> Inspect a `*.aipkg` package and display the manifest, the archive contents, or both.

## Synopsis

```
aipkgm inspect --package <*.aipkg> [--manifest] [--contents] [--format <text|json>]
```

## Description

The `inspect` command reads a package file and prints:

- the manifest (`aipkg.json`) with `--manifest`,
- the archive entry list with `--contents`,
- both sections when no mode is specified.

Output format defaults to `text` and can be set to `json`.

## Options

| Option | Short | Required | Description |
|--------|-------|----------|-------------|
| `--package <file>` | `-p` | Yes | Path to a `*.aipkg` file. |
| `--manifest` | — | No | Print manifest JSON (`aipkg.json`). |
| `--contents` | — | No | Print package entry list. |
| `--format <text\|json>` | — | No | Output format. Defaults to `text`. |

## Examples

### Print both manifest and contents

```shell
aipkgm inspect --package ./out/my.bundle.aipkg
```

### Print manifest only

```shell
aipkgm inspect --package ./out/my.bundle.aipkg --manifest
```

### Print contents only

```shell
aipkgm inspect --package ./out/my.bundle.aipkg --contents
```

### Print both sections in JSON format

```shell
aipkgm inspect --package ./out/my.bundle.aipkg --format json
```

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Inspection completed successfully. |
| `1` | Invalid arguments, package read/parse error, or I/O failure. |

## See also

- [`aipkgm pack`](pack.md)
- [`aipkgm bundle`](bundle.md)
