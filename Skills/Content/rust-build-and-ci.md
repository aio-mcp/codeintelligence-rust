# Rust Build and CI

Deterministic builds and a fast CI matrix catch breakage before release.

## Local commands matching CI

```bash
cargo fmt --all -- --check
cargo check --workspace --all-targets --all-features --locked
cargo clippy --workspace --all-targets --all-features --locked -- -D warnings
cargo test --workspace --all-features --locked
RUSTDOCFLAGS="-D warnings" cargo doc --workspace --no-deps --locked
```

Pin the toolchain with `rust-toolchain.toml` (`channel = "1.xx"`, components `rustfmt`, `clippy`) and commit `Cargo.lock` for binaries. Use `--locked` so CI fails if the lockfile would change.

## CI matrix

- Run on Linux, macOS and Windows for libraries with platform code; add stable plus MSRV (`rust-version` in `Cargo.toml`) jobs.
- Cache with `Swatinem/rust-cache@v2`; keep job-specific caches separate.
- Feature checks: `cargo hack check --feature-powerset --all-targets`, or dedicated `--no-default-features` and `--all-features` jobs.
- Security: `cargo audit`, `cargo deny check`, `cargo machete`.
- Cross-compile with `cargo zigbuild --target aarch64-unknown-linux-musl` or `cross` for release artifacts.

## Release profiles and publishing

Set `[profile.release]` options such as `lto = "thin"`, `codegen-units = 1`, `strip = "symbols"` only when benchmarks justify them; build artifacts per target in a release workflow. Publish to crates.io with Trusted Publishing (GitHub Actions OIDC via `rust-lang/crates-io-auth-action`) instead of long-lived tokens; run `cargo publish --dry-run --locked` and inspect `cargo package --list` before tagging.

## Validation checklist

- All commands above pass locally; CI is green on the full matrix.
- `cargo package --list` contains only expected files; `cargo publish --dry-run` succeeds.
- MSRV job compiles with the declared `rust-version`; `--locked` leaves the lockfile untouched.
