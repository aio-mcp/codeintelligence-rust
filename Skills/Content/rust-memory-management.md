# Rust Memory Management

Rust gives deterministic memory without a GC; choose ownership forms deliberately and keep `unsafe` out of memory code.

## Stack, heap and ownership

Values live on the stack unless boxed or placed in a heap-owning container. `Box<T>` gives a stable address and shrinks stack frames for large or recursive types. `Vec<T>`, `String`, `HashMap` own heap buffers. Passing `&T` or `&mut T` avoids moving or copying.

## Smart pointers

- `Box<T>`: single ownership, trait objects (`Box<dyn Error + Send + Sync>`), recursive enums.
- `Rc<T>` / `Arc<T>`: shared ownership; `Arc` is thread-safe when `T: Send + Sync`. Break cycles with `Weak<T>` and `weak.upgrade()`.
- `Rc<RefCell<T>>` allows shared mutation on one thread but moves borrow errors to runtime (`try_borrow_mut`); prefer restructuring ownership or message passing.
- `Arc<Mutex<T>>` only for genuinely shared mutable state; clone the `Arc`, not the inner data.

## Copy, Clone and Cow

`Copy` is for small, bitwise-copyable values; deriving `Clone` on large structs makes hidden copies easy. Use `Cow<'a, T>` for APIs that borrow most of the time and allocate only on modification.

## Arenas and unsafe

Arenas (`bumpalo`, `typed-arena`) suit request-scoped graphs; they trade drop flexibility for speed. Any `unsafe` memory code needs a `// SAFETY:` justification, `cargo miri test`, and preferably safe crates (`bytemuck`, `zerocopy`) instead.

## Validation checklist

- `cargo check --all-targets --all-features`; `cargo clippy --all-targets --all-features -- -D warnings` (including `redundant_clone`).
- `Rc`/`Arc` graphs have no reference cycles: add a `Weak` downgrade test.
- `cargo miri test` for `unsafe` code; `dhat` or `heaptrack` for leak and allocation checks.
