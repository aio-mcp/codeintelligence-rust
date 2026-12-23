# Async Rust

Async code should be non-blocking, cancellation-safe and explicit about its executor and runtime.

## Runtime and entry point

Choose one runtime (usually Tokio with `#[tokio::main]` or `#[tokio::test]`); libraries expose `async fn` and stay runtime-agnostic where possible. Never create a nested runtime inside an async task; run blocking work with `tokio::task::spawn_blocking` or a `std::thread` plus channel.

## Send, Sync and futures

`tokio::spawn` requires `Send + 'static` futures; avoid holding a `MutexGuard` or `RefCell` borrow across `.await`. Use `tokio::sync::Mutex` only when a lock must be held across await points; otherwise `std::sync::Mutex` is fine.

## Concurrency primitives

- `tokio::join!` waits for all tasks; `tokio::try_join!` fails fast on `Result`.
- `tokio::select!` races branches; design each branch to be cancellation-safe, or use `tokio_util::sync::CancellationToken` / `oneshot` for shutdown.
- Bound concurrency with `Semaphore` or `futures::stream::StreamExt::buffer_unordered(n)`; never spawn unbounded per-item tasks.
- Add timeouts: `tokio::time::timeout(dur, fut).await`.

```rust
let fut = async { reqwest::get(url).await?.text().await };
let body = tokio::time::timeout(Duration::from_secs(5), fut).await??;
```

## Anti-patterns

- `std::thread::sleep` or blocking file/database calls inside async functions.
- Detached `tokio::spawn` without tracking the handle or a shutdown path.
- Shared mutable state behind a runtime-wide lock.

## Validation checklist

- `cargo check --all-targets --all-features`; `cargo clippy -- -D warnings` (enable `await_holding_lock` via `clippy.toml`).
- `#[tokio::test]` tests for success, timeout and cancellation; `tokio::time::pause` for timeout logic.
- `loom` model tests for custom synchronization primitives; confirm no `block_on` inside async contexts.
