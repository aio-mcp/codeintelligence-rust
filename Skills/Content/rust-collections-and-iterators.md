# Rust Collections and Iterators

Choose collections by access pattern, ordering and allocation, and let iterators express transformations lazily.

## Choosing collections

- `Vec<T>`: default contiguous sequence; reserve with `Vec::with_capacity` when the size is known.
- `VecDeque<T>`: queues and ring buffers (`push_back`, `pop_front`).
- `HashMap<K, V>`: average O(1) lookup, unordered; use the `Entry` API to avoid double lookups (`map.entry(k).or_insert_with(...)`).
- `BTreeMap` / `BTreeSet`: ordered iteration and range queries (`range(..=x)`), O(log n).
- `HashSet` for membership; `IndexMap` (indexmap crate) when insertion order must be preserved.
- `SmallVec` / `ArrayVec` for short hot lists to avoid heap allocation.

## Iterator idioms

Iterators are lazy; adapters (`map`, `filter`, `take_while`, `zip`, `chain`) do no work until consumed (`collect`, `sum`, `fold`, `for_each`, `try_fold`). Return `impl Iterator<Item = T> + '_` from functions instead of allocating intermediate `Vec`s.

```rust
let ids: Vec<_> = users.iter().filter(|u| u.active).map(|u| u.id).collect();
let total: u64 = orders.iter().map(|o| o.amount).sum();
```

Prefer `iter()` for `&T`, `iter_mut()` for `&mut T`, and `into_iter()` when consuming. Use `try_fold` or `collect::<Result<Vec<_>, _>>()` to fail fast over `Result` sequences.

## Avoiding allocations

- Chain iterators; avoid `collect()` into a temporary only to iterate again.
- Take `&[T]` or `impl Iterator` parameters rather than `Vec<T>`.
- Use `entry`, `retain`, `drain`, and `swap_remove` (order-insensitive removal) to avoid extra allocations.

## Validation checklist

- `cargo clippy --all-targets --all-features -- -D warnings` (catches `needless_collect`, `iter_nth_zero`, `manual_*` lints).
- `cargo test` covers ordering assumptions; use `BTreeMap` if output order is observable.
- Benchmarks with `criterion` for allocation-sensitive loops; `cargo llvm-lines` or `dhat` when needed.
