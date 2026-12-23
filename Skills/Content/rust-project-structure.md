# Rust Project Structure

Layout should make each crate's purpose, build targets and tests obvious.

## Standard layout

```text
my-app/
├── Cargo.toml
├── src/
│   ├── main.rs        # binary: wiring only
│   ├── lib.rs         # public library surface
│   ├── config.rs
│   └── parser/
│       ├── mod.rs
│       └── lexer.rs
├── tests/             # integration tests (one file per scenario)
├── benches/           # criterion benchmarks
├── examples/          # compile-checked usage examples
└── .cargo/config.toml
```

- Prefer `src/parser.rs` plus `src/parser/`, or `mod.rs` files; keep modules small and named by responsibility.
- `main.rs` stays thin: parse args, build config, call `run() -> Result<...>`, report errors.
- Put reusable logic in `lib.rs` so integration tests and binaries can both use it.
- Workspaces: list members in the root `Cargo.toml`; share dependencies via `[workspace.dependencies]` and inherit with `dep = { workspace = true }`, including `[workspace.lints]` and `[workspace.package]` metadata.

## Feature and cfg layout

Keep `#[cfg(test)] mod tests` next to the code it tests, and `#[cfg(feature = "serde")]` modules adjacent to what they extend.

## Anti-patterns

- Business logic in `main.rs`.
- `src/utils.rs` as a dumping ground.
- Tests placed only under `tests/` that need private internals.

## Validation checklist

- `cargo metadata --no-deps --format-version 1` lists the expected targets.
- `cargo test --workspace --all-targets --all-features` passes.
- `cargo build --workspace --all-targets --all-features` and `cargo doc --workspace --no-deps` succeed.
- `cargo clippy --workspace --all-targets --all-features -- -D warnings` is clean.
- Every example builds via `cargo build --examples`.
