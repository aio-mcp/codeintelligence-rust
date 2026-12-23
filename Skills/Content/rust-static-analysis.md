# Rust Static Analysis

Layer compiler lints, Clippy, rustfmt and supply-chain checks so issues fail fast in CI.

## Compiler and Clippy

- Run `cargo check --all-targets --all-features --locked` to cover tests, benches, examples and every feature.
- Enforce `cargo clippy --all-targets --all-features -- -D warnings`; enable `clippy::pedantic` selectively and document accepted lints in `Cargo.toml` under `[lints.clippy]` (preferred) or with `#![warn(clippy::pedantic)]`.
- Use narrow `#[allow(clippy::...)]` on the smallest item with a short reason comment (`// reason: FFI ABI requires ...`); never crate-wide `#![allow(warnings)]`.
- Useful strict lints: `clippy::correctness`, `clippy::suspicious`, `clippy::complexity`, `clippy::perf`, `clippy::unwrap_used`, `clippy::expect_used` in libraries.

## Formatting and lint config

`cargo fmt --all -- --check` verifies `rustfmt.toml`; pin `rust-toolchain.toml` so CI and developers use the same compiler. Configure `[lints.rust]` in the workspace (`unsafe_op_in_unsafe_fn`, `missing_docs`).

## Toolchain and supply-chain checks

- `cargo audit` (RUSTSEC) and `cargo deny check` (advisories, licenses, bans, duplicates).
- `cargo machete` for unused dependencies; `cargo udeps` (nightly) for finer analysis.
- `cargo miri test` for `unsafe`; `cargo semver-checks` or `cargo public-api diff` before release to catch accidental breaking changes.

## Validation checklist

- `cargo fmt --check`, `cargo clippy --all-targets --all-features -- -D warnings`, `cargo test --all-features`, `cargo deny check` and `cargo audit` all pass locally and in CI.
- New `#[allow]` attributes are item-scoped and reviewed.
