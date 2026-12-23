# Rust Security

Memory safety is the default, but Rust code is still exposed to injection, logic flaws, `unsafe` misuse and denial of service.

## Unsafe and FFI

- Minimise `unsafe`: isolate it in small modules, document every block with `// SAFETY:` naming the invariant, and wrap it in a safe API that cannot be misused.
- Prefer vetted crates (`bytemuck`, `zerocopy`) over hand-rolled transmutation; validate alignment, lifetime and initialization before any cast.
- Never pass unvalidated lengths or capacities across FFI; check `CString` for interior NUL bytes and map foreign error codes explicitly.
- Mark foreign items `unsafe extern "C"`, catch unwinding with `catch_unwind` where the ABI cannot unwind, and fuzz the surface with `cargo fuzz`.

## Input handling and injection

- Validate and bound untrusted input at the boundary (length, type, range); reject early.
- SQL: always use parameterized queries with `sqlx` (`sqlx::query("... WHERE id = ?").bind(id)`) or `diesel` bindings; never format SQL strings.
- Commands: pass arguments as a vector to `std::process::Command`, never through `sh -c`. Paths: canonicalize and check containment against a base directory to stop traversal.
- Output: escape with templating engines (`askama`, `maud`) rather than manual concatenation.

## Secrets and dependencies

Use `secrecy` and `zeroize` for keys; never log secrets or include them in error messages. Load them from the environment or a secret manager. Run `cargo audit` and `cargo deny check advisories bans`; set `RUSTFLAGS="-D unsafe_code"` for crates that should stay entirely safe.

## Denial of service

Bound recursion depth in parsers, cap request body sizes, limit concurrency with semaphores or `tower::limit`, avoid `unwrap` on attacker-controlled data, and apply timeouts.

## Validation checklist

- `cargo test --all-features`, `cargo clippy -- -D warnings`, `cargo audit`, and `cargo deny check` pass.
- `cargo miri test` and `cargo fuzz` targets cover `unsafe` and parsing code; every `unsafe` has a safety comment.
- `rg 'Command::new|SELECT|unsafe'` review confirms no injection paths or unjustified unsafe.
