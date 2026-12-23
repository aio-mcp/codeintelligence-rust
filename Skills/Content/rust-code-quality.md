# Rust Code Quality

Quality is enforced mechanically and reviewed in small, focused changes.

## Habits that keep code healthy

- Small modules with one responsibility; functions fit on one screen and have one reason to change.
- Names state intent and units (`timeout_ms`, `RetryPolicy`); types state invariants (newtypes, enums).
- Comments explain *why* (workarounds, invariants), not *what* the code does; `///` docs on every public item with `# Errors`, `# Panics`, and examples.
- Prefer `?` and combinators over deep `match` nesting; keep nesting shallow with early returns.
- Delete dead code, unused features and commented-out blocks instead of carrying them.

## Code review lens

1. Ownership choices: unnecessary `clone`, `Rc`, or `Arc<Mutex<_>>`.
2. Panic paths: `unwrap`, `expect`, indexing, unchecked arithmetic on untrusted data.
3. Error types: clear messages, no leaked internal types across crate boundaries.
4. Performance: allocations in loops, blocking calls in async, unbounded buffers.
5. Tests: does the change include failure-path tests and doc examples?

## Tooling

- `cargo fmt --all -- --check` and `cargo clippy --all-targets --all-features -- -D warnings`.
- Enable `[lints]` in `Cargo.toml` for workspace-wide `missing_docs`, `unsafe_op_in_unsafe_fn`, and `unused_crate_dependencies`.
- Use `cargo watch -x test -x clippy` for tight feedback and `cargo doc --open` to review the public surface.
- `rust-analyzer` diagnostics in-editor; `cargo xtask` for repositories with custom checks.

## Validation checklist

- `cargo fmt --check`, `cargo clippy --all-targets --all-features -- -D warnings`, and `cargo test --all-features` all pass.
- `RUSTDOCFLAGS="-D warnings" cargo doc --workspace --no-deps` is clean.
- Every `#[allow]` has a reason and narrow scope; no `todo!()` or `unimplemented!()` outside tracked issues.
