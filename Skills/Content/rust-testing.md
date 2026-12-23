# Rust Testing

Tests are compiled Rust: put them where they can reach the code they verify and make failures diagnostic.

## Test placement

- Unit tests: `#[cfg(test)] mod tests { use super::*; #[test] fn ...() }` in the same file, for private internals and edge cases.
- Integration tests: `tests/*.rs` use only the public API; one scenario per file or module.
- Doc tests: examples in `///` comments run under `cargo test --doc`; mark `no_run` for network-dependent snippets and `compile_fail` for rejected usage.
- `#[ignore = "reason"]` for slow tests; run them with `cargo test -- --ignored`.

## Assertions and errors

Prefer `assert_eq!`, `matches!`, and `Result`-returning tests (`fn parse_ok() -> Result<(), Box<dyn Error>>`) with `?` instead of `unwrap` chains. Compare errors by variant or message.

## Property-based, snapshot and parameterized tests

- `proptest` / `quickcheck` for round-trip and invariant tests (e.g. serialize then deserialize equals original).
- `insta` snapshots for formatted output, CLI errors and parser trees; review with `cargo insta review`.
- `rstest` for fixtures and table-driven `#[case]` tests.
- `criterion` for benchmarks under `benches/`, not timing assertions inside `#[test]`.

## Mocking and test doubles

Define small traits at I/O boundaries and implement fakes by hand (`struct FakeClock`); reach for `mockall` only when seams are too numerous to fake. Inject fakes through constructors or generics.

## Validation checklist

- `cargo test --workspace --all-features` passes and `cargo test --doc` runs examples.
- Tests cover error and boundary cases, not only happy paths; check gaps with `cargo llvm-cov`.
- `cargo clippy --all-targets --all-features -- -D warnings` is clean, tests included.
- `cargo test --release` for overflow/debug-assert differences; `cargo miri test` for `unsafe`.
