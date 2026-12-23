# KISS in Rust

The simplest Rust that satisfies the requirement is usually the most reliable.

## Core guidance

- Start with concrete structs and functions; introduce traits, generics or `Box<dyn Trait>` only on the second real use case.
- Prefer owned `String`/`Vec<T>` at boundaries and borrowed `&str`/`&[T]` inside; avoid premature lifetime gymnastics.
- Use standard library types (`Option`, `Result`, `HashMap`, `BTreeMap`) before adding crates.
- Replace clever iterator chains with a readable loop when the chain needs comments.

## Practical idioms

```rust
fn sum_positive(values: &[i64]) -> i64 {
    values.iter().copied().filter(|v| *v > 0).sum()
}
```

- `?` instead of nested `match` on `Result`.
- `#[derive(...)]` instead of manual implementations.
- `let Some(x) = value else { return default };` for early exits.

## Anti-patterns

- Type-level programming with `PhantomData` for an unproven need.
- `Arc<Mutex<HashMap<...>>>` where a single-threaded `HashMap` suffices.
- Builder patterns for structs with two fields.
- Elaborate module trees for a small crate.

## Validation checklist

- `cargo check`, `cargo test --all-features` and `cargo clippy --all-targets --all-features -- -D warnings` pass.
- Public API reads cleanly in `cargo doc`; no generic parameter appears only once in a signature.
- `cargo machete` confirms every dependency is used.
