# `aipkgm index`

> Generate a package index from `.aipkg` files.

## Synopsis

```
aipkgm index --source <directory> [--output <file>] [--stdout]
```

## Description

The `index` command scans a directory recursively for `.aipkg` package files, reads their manifests,
and produces an `aipkgm.index.json` file. This index file can be used as a package source for
[`aipkgm add`](add.md) and [`aipkgm update`](update.md).

The generated JSON groups entries by package ID. Each package ID maps to an array of available
versions, which makes name-based lookup straightforward without knowing the version in advance.

Packages that cannot be read are reported as warnings but do not prevent the index from being generated.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--source <directory>` | `-s` | Yes | — | Base directory to scan recursively for `.aipkg` files. |
| `--output <file>` | `-o` | No | `<source>/aipkgm.index.json` | Output file path for the generated index. |
| `--stdout` | — | No | `false` | Write the generated package index to standard output instead of a file. |

## Examples

### Generate an index in the source directory

```shell
aipkgm index --source ./packages
```

### Generate an index at a custom path

```shell
aipkgm index --source ./packages --output ./dist/aipkgm.index.json
```

### Write the generated index to standard output

```shell
aipkgm index --source ./packages --stdout
```

## Behavior

1. Resolves the source directory path.
2. Recursively scans for `*.aipkg` files.
3. Reads the manifest from each package.
4. Collects package ID and version from valid packages.
5. Groups entries by package ID.
6. Sorts package IDs alphabetically and package versions from newest to oldest within each ID group.
7. Writes the `aipkgm.index.json` file to the output path, or emits JSON to stdout when `--stdout` is used.
8. Reports any packages that could not be read as warnings on stderr.

## Output shape

Example:

```json
{
	"packages": {
		"company.bundle": [
			{
				"version": "1.2.4",
				"path": "packages/company.bundle.1.2.4.aipkg"
			},
			{
				"version": "1.2.3",
				"path": "packages/company.bundle.1.2.3.aipkg"
			}
		],
		"team.prompts": [
			{
				"version": "2.0.0",
				"path": "packages/team.prompts.2.0.0.aipkg"
			}
		]
	}
}
```

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Index generated successfully, all packages readable. |
| `1` | Index generated, but one or more packages could not be read. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing `--source` | `Option '--source' is required.` | Provide the source directory path. |
| Conflicting output selectors | `Options '--stdout' and '--output' cannot be used together.` | Use either file output or stdout, not both. |
| Directory not found | `Source directory not found: '<path>'.` | Verify the directory exists. |
| Unreadable package | `Warning: <file>: <error>` | Fix or remove the invalid `.aipkg` file. |

## See also

- [`aipkgm bundle`](bundle.md) — Generate `aipkgm.bundle.json` definitions.
- [`aipkgm pack`](pack.md) — Create `.aipkg` packages to index.
- [`aipkgm source`](source.md) — Register an index as a package source.
- [`aipkgm list`](list.md) — List packages from configured sources.
