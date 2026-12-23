# Rust API Design

Public APIs should be hard to misuse and cheap to change.

## Core guidance

- Accept borrowed, return owned: take `&str`, `&[T]`, `&Path`, `impl AsRef<str>` or `impl Into<String>` in arguments; return `String` or `Vec<T>`.
- Make struct fields private; expose constructors and getters only as needed.
- Use newtypes for identifiers and units to prevent mix-ups.
- Prefer `#[non_exhaustive]` on public enums and error types so variants can be added without breaking consumers.
- Implement standard traits: `Debug` everywhere, plus `Clone`, `PartialEq`, `Eq`, `Hash`, `Default`, `Display`, `FromStr`, `From`/`TryFrom` where meaningful.
- Implement `From` for infallible conversions and `TryFrom` for validated ones.

## Builder and type-state

Use a builder for structs with many optional parameters; use type-state (`Handle<Open>` / `Handle<Closed>`) only when ordering is a real safety concern.

## Errors in public APIs

Return concrete `thiserror` enums; do not return `anyhow::Error` from library functions. Document `# Errors` and `# Panics` sections; keep panics out of reachable paths.

## Semver discipline

Adding trait bounds, making fields public, changing generic parameters or adding non-`#[non_exhaustive]` enum variants is breaking. Run `cargo public-api diff` or `cargo semver-checks` before releasing.

## Validation checklist

- `cargo test --doc` runs all examples; `cargo doc --no-deps` shows no missing-docs warnings.
- `cargo clippy --all-targets --all-features -- -D warnings`; enable `missing_docs` and `missing_debug_implementations`.
- Compile a small downstream usage test to confirm ergonomics.
