# `aipkgm discover`

> Discover and classify AI artifacts in a directory.

## Synopsis

```
aipkgm discover --source <directory> [--name <name>] [--output-dir <directory>] [--stdout] [--infer]
```

## Description

The `discover` command scans a directory recursively, classifies artifacts
(instruction, agent, skill, prompt), and produces an `aipkgm.discover.json` report
with entries grouped by type. Skills are detected at the directory level — a directory
containing a `SKILL.md` is registered as a single skill artifact, and its contents are not
scanned individually. Unclassified files appear under the `unknown` type.

The canonical reference for artifact kinds, detection rules, and planned taxonomy changes is
[`docs/concepts/artifacts.md`](../concepts/artifacts.md).

By default, the output file name is `<name>.discover.json`. If `--name` is omitted,
`name` is generated from local timestamp format `yyyyMMddHHmm`.

When `--infer` is enabled, `discover` adds optional inferred metadata when the signal is strong.
In the current implementation this primarily means `instructionScope` for instruction files,
for example `global` for a known repository-wide instruction file and `additional` for
supplementary instruction files. It also infers `agentScope`, including `global` for
reserved root files such as `agents.md`, `claude.md`, and `gemini.md`.

## Options

| Option | Short | Required | Default | Description |
|--------|-------|----------|---------|-------------|
| `--source <directory>` | `-s` | Yes | — | Base directory to scan recursively. |
| `--name <name>` | `-n` | No | `<yyyyMMddHHmm>` | Output file name prefix used in `<name>.discover.json`. |
| `--output-dir <directory>` | `--outdir`, `-o` | No | `<source>` | Output directory where `<name>.discover.json` is written. |
| `--stdout` | — | No | `false` | Write the discover JSON to standard output instead of creating a file. |
| `--infer` | — | No | `false` | Infer optional artifact metadata such as `instructionScope` and `agentScope` when the signal is strong. |

## Examples

### Discover artifacts in a directory

```shell
aipkgm discover --source ./my-artifacts
```

### Infer instruction scope while discovering

```shell
aipkgm discover --source ./my-artifacts --name repo --infer
```

### Write the report to a custom output directory

```shell
aipkgm discover --source ./my-artifacts --name repo --output-dir ./reports
```

## Behavior

1. Resolves the source directory path.
2. Collects skill directories (directories containing a `SKILL.md` file).
3. Recursively scans all files in the directory.
4. Files inside a skill directory are skipped — the skill is registered as a directory-level artifact.
5. Classifies remaining files by kind using naming conventions and folder structure.
6. Optionally infers additional metadata such as `instructionScope` and `agentScope` when `--infer` is enabled.
7. Unclassified files are grouped under the `unknown` type.
8. Resolves the output name from `--name` or local timestamp `yyyyMMddHHmm`.
9. Resolves the output directory from `--output-dir` (or `--outdir` / `-o`) or defaults to source.
10. Writes `<name>.discover.json` with artifacts grouped by type. The resolved source directory is stored in the `source` field so downstream commands can locate the artifacts.

## Exit codes

| Code | Meaning |
|------|---------|
| `0` | Discovery completed successfully. |
| `1` | General error. |

## Errors

| Condition | Message | Resolution |
|-----------|---------|------------|
| Missing `--source` | `Option '--source' is required.` | Provide the source directory path. |
| Missing option value | `Missing value for option '<option>'.` | Provide a value for the option. |
| Invalid option combination | `Options '--stdout' and '--output-dir' cannot be used together.` | Remove one of the two options. |
| Unknown option | `Unknown option '<option>'.` | Remove the option or use a supported one. |
| Directory not found | `Source directory not found: '<path>'.` | Verify the directory exists. |

## See also

- [`aipkgm bundle`](bundle.md) — Generate `aipkgm.bundle.json` from discovered artifacts.
- [`aipkgm pack`](pack.md) — Produce the final `.aipkg` package from `aipkgm.bundle.json`.
- [`aipkgm index`](index.md) — Generate an index from packaged files.
- [`Artifact taxonomy and roadmap`](../concepts/artifacts.md) — Current classification rules and planned model evolution.
