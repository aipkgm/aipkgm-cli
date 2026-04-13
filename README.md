


# aipkgm

`aipkgm` is a CLI for packaging, versioning, and deploying reusable AI artifacts.

The project started from a simple need: the same instructions, agents, prompts, or skills often need to be reused across multiple products and repositories. Copying those files by hand into each product-specific layout does not scale, and it makes versioning difficult.

`aipkgm` addresses that by treating artifacts as reusable package content:

- author them once in a small canonical form
- package and version them as reusable units
- deploy them to product-specific targets through installation-time mapping

The guiding idea is canonical-first and deployment-driven:

- the package is the source of truth
- product-specific file names and locations are deployment details
- reuse should not require rewriting the artifact for each tool

In practice, `aipkgm` helps teams keep shared AI assets portable, versioned, and easier to distribute across products.

Documentation: [docs/index.md](docs/index.md)


