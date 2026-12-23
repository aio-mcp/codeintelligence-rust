# SOLID Principles in Rust

SOLID in Rust is expressed through ownership, traits and generics rather than class hierarchies.

## Single responsibility and ownership

Each struct owns one concept; each module exposes one cohesive capability. Borrowed views (`&str`, `&[T]`, `&Path`) decouple algorithms from storage, while owned types cross thread or API boundaries.

## Open/closed via traits and generics

Extend behaviour by implementing a trait, not by editing a central `match`. Accept `impl Trait` or generic bounds for static dispatch; use `dyn Trait` only when heterogeneous collections or runtime pluggability are required.

```rust
pub trait Pricing { fn total(&self, items: &[Item]) -> Money; }
pub fn checkout<P: Pricing>(pricing: &P, items: &[Item]) -> Money { pricing.total(items) }
```

## Liskov substitution

A trait implementation must honour the trait's documented contract: no extra panics, no weaker guarantees in `Display`, `Ord` or `Iterator`. `Ord` must stay consistent with `PartialOrd` and `Eq`.

## Interface segregation and dependency inversion

Keep traits small (`Read`, `Write`, `Clock`, `Repository`). Depend on those abstractions in services and inject concrete implementations through constructors or generics; tests use hand-written fakes.

## Avoid forcing OOP

Do not translate `AbstractFactory` or deep inheritance trees; Rust has no inheritance. Prefer enums with exhaustive `match`, composition and generics. Data plus free functions is idiomatic.

## Anti-patterns

- A `dyn Trait` stored everywhere "for flexibility" that blocks `Clone` and generics.
- Trait objects with one implementation and no test fake.
- Splitting every struct into an interface-plus-impl pair by reflex.

## Validation checklist

- `cargo check --all-targets --all-features` and `cargo clippy --all-targets --all-features -- -D warnings` pass.
- Every trait has at least one test through its contract and a fake in downstream tests.
- `cargo test --doc` covers public trait examples.
