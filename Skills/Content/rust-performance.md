# Rust Performance

Measure first; optimize allocations, data layout and algorithmic complexity before micro-tuning.

## Profiling

- `cargo flamegraph` (perf on Linux, Instruments on macOS) to find CPU hot spots.
- `criterion` benchmarks with `--save-baseline` and `--baseline` to detect regressions; run via `cargo bench`.
- Heap profiling with `dhat` or `heaptrack`; `cargo llvm-lines` for monomorphization bloat and long compile times.
- `perf stat` for cache misses and branch mispredictions.

## Allocation avoidance

- Reuse buffers: `String::clear`, `Vec::clear`, `extend_from_slice`, or pass `&mut Vec<T>` output parameters.
- Accept `&str` and `&[T]`; return `Cow<'_, str>` when the result is usually borrowed.
- Avoid `clone()`, `format!`, and `to_string()` in hot loops; prefer `write!` into an existing buffer.
- Use `Vec::with_capacity` and `HashMap::with_capacity`; consider `SmallVec`, `ArrayString`, or arenas (`bumpalo`, `typed-arena`) for many short-lived nodes.

## Iterators and inlining

Iterator chains usually optimize as well as handwritten loops; `for` loops win when you need early exit, index reuse, or complex mutation. Use `#[inline]` on tiny cross-crate hot functions and `#[inline(never)]` to keep cold paths out of instruction cache. Enable `lto = "thin"` and `codegen-units = 1` in release only after measuring.

## Parallelism

Before optimizing single-threaded code, check for unnecessary locks, syscalls and `O(n^2)` patterns; `rayon::par_iter` is a cheap win for CPU-bound collections above roughly 10 microseconds of work.

## Validation checklist

- `cargo bench` before and after with criterion; report numbers, not intuition.
- `cargo test --release --all-features` passes.
- `cargo clippy --all-targets --all-features -- -D warnings` (catches needless clones and collects).
- Compare binary size with `cargo bloat --release --crates`.
