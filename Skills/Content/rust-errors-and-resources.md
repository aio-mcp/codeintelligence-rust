# Rust Errors and Resources

Libraries return typed errors; applications add context; resources are released by `Drop`.

## Result and error types

Use `Result<T, E>` pervasively. In libraries define error enums with `thiserror` (`#[derive(Debug, Error)]`, `#[error("...")]`, `#[from]` sparingly). In binaries use `anyhow::Result` with `.context("...")` or `.with_context(...)` at edges. Never `unwrap()` or `expect()` on input, I/O or parsing; use `?`, `ok_or_else`, `map_err`.

```rust
#[derive(Debug, thiserror::Error)]
pub enum ConfigError {
    #[error("missing field `{0}`")]
    Missing(&'static str),
    #[error("invalid port {0}")]
    InvalidPort(u16),
}
```

Map errors to HTTP responses or exit codes once at the boundary; keep error types small and `#[non_exhaustive]` when public.

## Resource management and RAII

Acquire in constructors and release in `Drop`: `File`, `TcpStream`, guards, `MutexGuard`, `TempDir`. Bind guards to variables (`let _guard = ...`), never `let _ = ...`, which drops immediately. Use `BufReader` and `BufWriter` for I/O.

## Panics and invariants

Avoid `panic!`, `unwrap`, `expect`, indexing (`v[i]`) and unchecked integer arithmetic in library code; use `get`, `checked_*`, `?`. Document `# Panics`. `expect` messages should state which invariant was violated.

## Validation checklist

- `cargo test --all-features` includes error-path tests asserting variants and messages.
- `rg 'unwrap\(|expect\(|panic!|todo!|unimplemented!'` on library code; `cargo clippy -- -D clippy::unwrap_used -D clippy::expect_used` for strict crates.
- `RUST_BACKTRACE=1 cargo test` and `cargo clippy` pass.
- Drop behaviour is tested (e.g. a guard flag or temp file cleanup).
