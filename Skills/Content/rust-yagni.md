# YAGNI in Rust

Do not build flexibility you cannot name a current caller for.

## Core guidance

- Implement only the requirements in front of you; speculative features become maintenance debt hidden behind `Option` flags and unused trait methods.
- Skip generic parameters, traits and `Box<dyn ...>` until a second concrete caller exists.
- Do not add feature flags, configuration knobs or extension points without a shipping use case.
- Keep enum variants and struct fields minimal; remove them when callers disappear.

## Signs of speculative design

- A trait with one implementation and no test fake.
- Lifetimes or bounds introduced "just in case".
- `#[allow(dead_code)]` hiding modules nobody uses.
- Unused dependencies kept for future plans.

## Workflow

1. Write the narrowest test for the current requirement.
2. Implement the smallest change that passes it.
3. Delete dead code and unused crates in the same change.
4. Extend with generics or traits only when a second caller proves the pattern.

```rust
// Instead of a Config trait with one impl:
#[derive(Debug, Clone)]
pub struct Config { pub timeout: Duration }
```

## Validation checklist

- `cargo check --all-targets --all-features` emits no `dead_code` or `unused` warnings; never silence with `#[allow(...)]` without justification.
- `cargo machete` reports no unused dependencies.
- `cargo test --all-features` passes.
- `cargo tree -e features` confirms no unused feature pulls in dead weight.
