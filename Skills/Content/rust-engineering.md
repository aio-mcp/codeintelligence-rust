# Rust Engineering

Production Rust is defined by explicit ownership, small APIs and automated verification.

## Core guidance

- Model the domain with types: newtypes for IDs, enums for states, making invalid states unrepresentable.
- Keep modules cohesive; expose the smallest public surface (`pub(crate)` by default, `pub` deliberately).
- Prefer `Result` with `thiserror` in libraries and `anyhow` at application boundaries; never `unwrap()` on external input.
- Every `unsafe` block is justified by a `// SAFETY:` comment and isolated in a small module.
- Treat warnings as errors in CI (`RUSTFLAGS="-D warnings"`), and enforce `cargo fmt` and `clippy`.

## Workflow

1. Read the failing behaviour and write a test that reproduces it.
2. Design types and trait boundaries before implementation.
3. Implement with borrowing; clone or share (`Arc`) only when measurement justifies it.
4. Run `cargo check --all-targets --all-features`, then focused `cargo test`.
5. Review the diff for panic paths, blocking calls in async code and unbounded allocations.

## Anti-patterns

- `Rc<RefCell<...>>` graphs standing in for a shared mutable design.
- Strings everywhere instead of typed identifiers.
- Catch-all `match _ => {}` hiding new enum variants.
- Adding a dependency for something the standard library already provides.

## Validation checklist

- `cargo fmt --check` passes.
- `cargo clippy --all-targets --all-features -- -D warnings` is clean.
- `cargo test --all-features` passes, including doctests.
- `cargo doc --no-deps` builds without warnings.
- New public items have docs and tests covering failure paths.
