# `aipkgm bundle`

> Generate an `aipkgm.bundle.json` definition from discover output.

## Synopsis

```
aipkgm bundle --discover <discover.json> --id <id> --version <version> --name <name> [--output <aipkgm.bundle.json>] [--infer]
```

## Description

The `bundle` command creates the intermediate build artifact `aipkgm.bundle.json`.
This file is consumed by [`aipkgm pack`](pack.md) to produce the final `.aipkg` package.

The generated bundle file contains:

- a `discover` object for traceability,
- an explicit `artifacts` array used later by `pack`,
- a complete `manifest` object scaffold (`id`, `version`, `name` set from CLI and remaining fields initialized for manual editing).

If `--infer` is enabled, `bundle` can infer optional artifact metadata such as `instructionScope`
and `agentScope` while composing the explicit `artifacts` array. Other explicit agent metadata such
as `agentRole` and `appliesTo` is preserved when present in the bundle definition but is not inferred
from discover output.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--discover <file>` | `-d` | Yes | � | Path to an `aipkgm.discover.json` file. |
| `--id <id>` | � | Yes | � | Package manifest identifier. |
| `--version <version>` | � | Yes | � | Package manifest version (SemVer expected for `pack`). |
| `--name <name>` | � | Yes | � | Package manifest display name. |
| `--output <file>` | `-o` | No | `<discover-dir>/<name>.<version>.bundle.json` | Output bundle definition path. |
| `--infer` | � | No | `false` | Infer optional artifact metadata such as `instructionScope` and `agentScope` when the signal is strong. |

## Examples

### Generate a bundle definition from discover output

```shell
aipkgm discover --source ./my-package --name repo
aipkgm bundle --discover ./my-package/repo.discover.json --id company.bundle --version 1.0.0 --name "Company Bundle"
```

### Infer instruction scope while generating the explicit artifact list

```shell
aipkgm bundle --discover ./my-package/repo.discover.json --id company.bundle --version 1.0.0 --name "Company Bundle" --infer
```

## Behavior

1. Reads the specified discover file.
2. Drops the `unknown` section from the embedded discover payload.
3. Builds an explicit `artifacts` array from the discover entries.
4. Optionally infers metadata such as `instructionScope` and `agentScope` when `--infer` is enabled.
5. Writes a scaffolded `manifest` object using the CLI values.
6. Writes `<name>.<version>.bundle.json` unless `--output` overrides the path.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Bundle definition created successfully. |
| `1` | Invalid arguments, discover file issue, or I/O failure. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing `--discover` | `Option '--discover' is required.` | Provide the discover file path. |
| Missing `--id` | `Option '--id' is required.` | Provide the package id. |
| Missing `--version` | `Option '--version' is required.` | Provide the package version. |
| Missing `--name` | `Option '--name' is required.` | Provide the package name. |
| Missing option value | `Missing value for option '<option>'.` | Provide a value for the option. |
| Unknown option | `Unknown option '<option>'.` | Remove the option or use a supported one. |
| Discover file not found | `Discover file not found: '<path>'.` | Verify the discover file exists. |
| Existing output file | `Bundle definition already exists: '<path>'.` | Remove the file or choose a different output path. |

## See also

- [`aipkgm discover`](discover.md)
- [`aipkgm pack`](pack.md)
