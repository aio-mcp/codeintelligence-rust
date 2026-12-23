# Rust Technical Debt

Most Rust debt hides in `unsafe`, panics, over-sharing and dependency sprawl; track it and pay it down deliberately.

## Common sources

- `unwrap()`, `expect()`, and `panic!()` scattered through libraries, often "temporary" from prototyping.
- `clone()` added to appease the borrow checker, masking real ownership design problems.
- Global `OnceLock` singletons and `Arc<Mutex<...>>` passed everywhere.
- Crate-wide `#![allow(...)]` suppressing clippy or rustc findings.
- `unsafe` blocks without a `// SAFETY:` justification.
- Oversized modules (`main.rs` doing everything), unused feature flags, stale dependencies.

## Making debt visible

- Annotate intentional shortcuts with `// TODO(owner, issue): ...` and track them in the issue tracker; find them with `rg 'TODO|FIXME|HACK|XXX'`.
- Run `cargo clippy --all-targets --all-features -- -W clippy::pedantic` periodically as a debt report; use `cargo clippy --fix` only for mechanical fixes.
- Use `cargo machete`, `cargo deny check bans`, `cargo outdated`, and `cargo llvm-lines` to spot dependency and compile-time rot.
- Measure test gaps with `cargo llvm-cov` and module cycles with `cargo modules generate graph`.

## Paying down

1. Fix highest-risk debt first: panics and `unsafe` on untrusted input.
2. Replace `unwrap()` with typed errors and `?` incrementally, module by module.
3. Extract modules or workspace crates along existing seams, not speculative ones.
4. Ratchet CI: enable a new lint (such as `-D clippy::unwrap_used`) per crate once clean; use `#[allow]` only as time-boxed, item-scoped exceptions.

## Validation checklist

- `cargo fmt --check`, `cargo clippy --all-targets --all-features -- -D warnings`, and `cargo test --all-features` remain green after each payoff change.
- Debt counts (`rg -c 'unwrap\(|TODO'`) trend down; new debt has an owner and an issue link.
- `cargo deny check` and `cargo audit` are clean.
