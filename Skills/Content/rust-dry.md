# DRY in Rust

Duplication in Rust should be removed with generics, macros and shared modules — without collapsing unrelated concepts.

## When to deduplicate

Deduplicate when two places change for the same reason: repeated parsing, validation, serialization or error construction. Do not merge code that merely looks similar but models different domain rules.

## Tools

- **Functions and iterators** for repeated algorithms.
- **Generics and trait bounds** for algorithms varying by type or behaviour.
- **`macro_rules!`** for repetitive boilerplate over syntax (e.g. defining newtypes or enum conversion), kept small and documented.
- **Workspace crates or modules** for shared utilities.

```rust
macro_rules! newtype {
    ($name:ident) => {
        #[derive(Debug, Clone, Copy, PartialEq, Eq, Hash)]
        pub struct $name(u64);
    };
}
newtype!(UserId);
```

## Derive instead of hand-writing

Use `#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Default)]`, `thiserror` for error traits and `serde` derives before writing repetitive impls by hand.

## Anti-patterns

- A generic abstraction used by one caller with `where` bounds longer than the duplicated code.
- Shared "utils" that couple unrelated modules.
- Copy-pasted `match` arms that drift out of sync; refactor to a helper or macro once the third copy appears.

## Validation checklist

- `cargo check --all-targets --all-features`; `cargo clippy --all-targets --all-features -- -D warnings` (catches `too_many_arguments`, `redundant_closure`, `manual_range_contains`).
- Search for repeated blocks with `rg` before adding abstraction.
- Tests cover each caller of the shared abstraction, not only the abstraction.
- Macro expansions verified through targeted tests or `cargo expand` locally.
