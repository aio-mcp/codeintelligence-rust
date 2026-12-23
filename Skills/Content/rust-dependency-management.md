# Rust Dependency Management

Dependencies are code you ship: keep them few, current, audited and feature-minimal.

## Cargo.toml hygiene

- Use `[workspace.dependencies]` in workspaces and inherit with `foo.workspace = true`; pin one version per crate.
- Specify semver requirements (`"1.2"`); Cargo's minimal version selection uses the lowest compatible versions you declare. Pin with `=` only for a concrete reason.
- Separate `[dependencies]`, `[dev-dependencies]`, `[build-dependencies]`; test-only crates (proptest, rstest, criterion) stay in dev-dependencies.
- Prefer `default-features = false` plus explicit features to cut compile time and attack surface.
- Commit `Cargo.lock` for binaries and services; libraries may omit it, but CI should test with `--locked`.

## Features

Make features additive and non-exclusive; never have two features disable each other. Test feature combinations with `cargo hack check --feature-powerset --all-targets`, or targeted `--no-default-features` and `--all-features` runs. Document features in crate docs (`#[cfg_attr(docsrs, doc(cfg(...)))]`).

## Auditing and updating

- `cargo audit` for RUSTSEC advisories in CI.
- `cargo deny check` for advisories, licenses, bans and duplicate versions.
- `cargo machete` to find unused dependencies.
- `cargo update -p crate` for targeted bumps; `cargo outdated -w` to review drift; read changelogs for semver-breaking changes.

## Validation checklist

- `cargo check --workspace --all-targets --all-features --locked` and `--no-default-features` both pass.
- `cargo test --workspace --all-features --locked` passes.
- `cargo deny check` and `cargo audit` report no unwaived findings; `cargo machete` is clean.
