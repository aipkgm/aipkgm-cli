# `aipkgm index`

> Generate a package index from `.aipkg` files.

## Synopsis

```
aipkgm index --source <directory> [--output <file>]
```

## Description

The `index` command scans a directory recursively for `.aipkg` package files, reads their manifests,
and produces an `aipkgm.index.json` file. This index file can be used as a package source for
[`aipkgm add`](add.md) and [`aipkgm update`](update.md).

Packages that cannot be read are reported as warnings but do not prevent the index from being generated.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--source <directory>` | `-s` | Yes | — | Base directory to scan recursively for `.aipkg` files. |
| `--output <file>` | `-o` | No | `<source>/aipkgm.index.json` | Output file path for the generated index. |

## Examples

### Generate an index in the source directory

```shell
aipkgm index --source ./packages
```

### Generate an index at a custom path

```shell
aipkgm index --source ./packages --output ./dist/aipkgm.index.json
```

## Behavior

1. Resolves the source directory path.
2. Recursively scans for `*.aipkg` files.
3. Reads the manifest from each package.
4. Collects package ID and version from valid packages.
5. Sorts entries alphabetically by package ID.
6. Writes the `aipkgm.index.json` file to the output path.
7. Reports any packages that could not be read as warnings on stderr.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Index generated successfully, all packages readable. |
| `1` | Index generated, but one or more packages could not be read. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing `--source` | `Option '--source' is required.` | Provide the source directory path. |
| Directory not found | `Source directory not found: '<path>'.` | Verify the directory exists. |
| Unreadable package | `Warning: <file>: <error>` | Fix or remove the invalid `.aipkg` file. |

## See also

- [`aipkgm bundle`](bundle.md) — Generate `aipkgm.bundle.json` definitions.
- [`aipkgm pack`](pack.md) — Create `.aipkg` packages to index.
- [`aipkgm source`](source.md) — Register an index as a package source.
- [`aipkgm list`](list.md) — List packages from configured sources.
