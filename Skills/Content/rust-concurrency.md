# Rust Concurrency

Share data through ownership transfer or synchronization with explicit bounds; measure before reaching for locks.

## Threads and shared state

`std::thread::spawn` needs `Send + 'static` closures; use `thread::scope` to borrow non-`'static` data. Share immutable read-mostly state via `Arc<T>`; share mutable state via `Arc<Mutex<T>>` or `Arc<RwLock<T>>`. Keep critical sections short and never hold a lock across I/O or `.await`.

Handle `Mutex` poisoning explicitly (`lock().map_err(...)`) or document why `.unwrap()` is acceptable. `RwLock` pays off only with many readers and few writers.

## Channels and message passing

Prefer channels to shared memory: `std::sync::mpsc` (single consumer), `crossbeam-channel` (select, multi-consumer), `tokio::sync::mpsc` in async code. Dropping all senders closes the channel and ends `for msg in rx`.

## Atomics and parallelism

- `AtomicU64` / `AtomicBool` with explicit `Ordering`: `Relaxed` for counters, `Acquire`/`Release` for publication, `SeqCst` only when proven necessary.
- `rayon` for data parallelism: `par_iter`, `par_chunks`, `par_sort`; ensure the work is CPU-bound and closures are `Send + Sync`.
- `OnceLock` for one-time initialization; avoid lazy statics with locks in hot paths.

## Deadlock avoidance

Establish a global lock ordering and document it; prefer message passing or lock-free data handoff over nested locks.

## Validation checklist

- `cargo check --all-targets --all-features` and `cargo clippy -- -D warnings`.
- Concurrency tests pass repeatedly under stress (e.g. a loop in `cargo test --release`).
- `loom` model tests for custom synchronization; `cargo miri test` on any `unsafe` concurrency; nightly `-Zsanitizer=thread` where available.
