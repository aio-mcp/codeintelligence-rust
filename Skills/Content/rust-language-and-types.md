# Rust Language and Types

Rust's type system encodes invariants that would otherwise live in comments or runtime checks.

## Ownership and borrowing

Every value has one owner; references borrow it as `&T` (shared) or `&mut T` (exclusive, one at a time). Prefer borrowing in function signatures (`fn parse(input: &str) -> Result<Ast>`) and return owned data. If the borrow checker resists, restructure data ownership before reaching for `clone()` or `Rc`.

## Lifetimes

Elide lifetimes where possible; add explicit ones only when multiple input references compete for an output. Lifetime parameters describe relationships and never extend data's life.

## Enums and pattern matching

Use `enum` with data-carrying variants for states and protocol messages; make matches exhaustive and avoid `_ =>` on your own enums. Combine `if let`, `while let`, and `let ... else` for early exits.

## Option and Result

Never encode absence as a sentinel (`0`, empty string, `-1`). Use `Option<T>` and `Result<T, E>`; chain with `?`, `map`, `and_then`, `ok_or_else`.

## Traits and generics

Accept `impl Trait` for simple cases and explicit generics when bounds are reused. Derive common traits early.

## Newtypes and conversions

Wrap primitives (`UserId(u64)`) to stop argument swaps. Implement `From` for lossless conversions, `TryFrom` for validating ones, and `FromStr` for parsing.

```rust
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash)]
pub struct UserId(pub u64);
impl TryFrom<&str> for UserId {
    type Error = ParseError;
    fn try_from(s: &str) -> Result<Self, Self::Error> {
        s.parse::<u64>().map(UserId).map_err(|_| ParseError)
    }
}
```

## Validation checklist

- `cargo check --all-targets --all-features`; `rg 'unwrap\(|expect\('` confirms no panics on user input.
- `cargo clippy --all-targets --all-features -- -D warnings` (catches `needless_lifetimes`, `clone_on_copy`, `redundant_closure`).
- Unit tests cover enum matches, edge cases of `TryFrom`, and parse failures.
