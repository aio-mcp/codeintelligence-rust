# Rust Architecture

Architecture in Rust is enforced by crate boundaries, module visibility and dependency direction.

## Layering

- Split systems into workspace crates: `domain` (pure types/logic), `application` (use cases/services), `infrastructure` (I/O, database, HTTP), `bin` (wiring).
- The domain crate depends on nothing but `std` and small utility crates. Infrastructure implements traits defined by the domain or application layer (ports and adapters).
- Keep dependencies acyclic: `cargo tree -i <crate>` and `cargo deny check bans` expose forbidden edges.

## Traits at the boundary

Define narrow ports (`Clock`, `Store`, `Validator`) where I/O enters, and inject implementations. Avoid trait objects inside hot loops; prefer generics when concrete types are known.

```rust
pub trait Clock: Send + Sync { fn now(&self) -> SystemTime; }
pub struct Service<S: Store, C: Clock> { store: S, clock: C }
```

## Error boundaries

Domain crates return typed errors (`thiserror`); binaries map them at the edge (`anyhow` with context) to exit codes or HTTP responses. Never leak infrastructure error types into the domain.

## Concurrency architecture

Decide state sharing explicitly: message passing (`std::sync::mpsc`, `crossbeam-channel`) for ownership transfer, `Arc<...>` for read-mostly state, tasks for async I/O. Document which layer owns each `Arc`.

## Anti-patterns

- One giant crate with circular `use` paths and `pub` on everything.
- `lib.rs` re-exporting every internal module.
- Business logic in handlers that call the database directly.

## Validation checklist

- `cargo check --workspace --all-targets --all-features` and `cargo test --workspace --all-features`.
- `cargo clippy --workspace --all-targets --all-features -- -D warnings`.
- `cargo deny check bans` passes; `cargo tree -p <crate>` confirms dependency direction.
- Unit tests run for domain crates without network or filesystem access.
