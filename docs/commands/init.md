# `aipkgm init`

> This command was replaced by `aipkgm repository init`.

## Status

`aipkgm init` is no longer the current command form. Use [`aipkgm repository init`](repository.md#init) instead.

## Replacement

```shell
aipkgm repository init [--path <directory>] [--register-as <name>]
```

## Migration examples

| Old form | New form |
|----------|----------|
| `aipkgm init` | `aipkgm repository init` |
| `aipkgm init --path /home/user/my-project` | `aipkgm repository init --path /home/user/my-project` |
| `aipkgm init --path /home/user/my-project --register-as my-project` | `aipkgm repository init --path /home/user/my-project --register-as my-project` |

## See also

- [`aipkgm repository`](repository.md) — Manage repository aliases and initialization.
- [`aipkgm repository init`](repository.md#init) — Initialize a repository for AI package consumption.
