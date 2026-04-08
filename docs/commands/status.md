# `aipkgm status`

List deployed package artifacts recorded in `/.aipkgm/installations.json`.

## Usage

- `aipkgm status [--path <directory>]`
- `aipkgm status [--path <directory>] --integrity`
- `aipkgm status [--path <directory>] --json`
- `aipkgm status [--path <directory>] --integrity --json`

## Options

- `--path`, `-p` — repository path to inspect. Defaults to the current directory.
- `--integrity`, `-i` — recompute hashes for deployed artifacts and report drift.
- `--json` — emit structured JSON output.

## Behavior

Without `--integrity`, the command lists installed packages and tracked deployment destinations.

With `--integrity`, the command compares the current deployed content with the stored `Integrity` value from `installations.json`.

With `--json`, the command writes an object with a `packages` array. Each package includes `packageId`, `packageVersion`, `target`, `files`, and `status` when integrity checking is enabled.

File states:

- `Original` — deployed content matches the stored hash
- `Modified` — deployed content exists but no longer matches the stored hash
- `Missing` — tracked deployment path no longer exists
- `Unknown` — no stored hash is available for the tracked deployment
