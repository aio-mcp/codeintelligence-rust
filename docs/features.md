---
layout: doc
title: Features
description: Rust tokenisation, declarative grammar, symbol search, full-symbol reads, targeted context, precision edits, Cargo project inspection and cargo-check diagnostics from AIO Code Intelligence — Rust.
permalink: /features/
---

# Features

AIO Code Intelligence — Rust is installed once as a global AIO MCP plugin and implements the Code Intelligence SDK contracts to make existing Code Intelligence capabilities work on Rust source files. It does not ship a separate parser: the shared Code Intelligence tokeniser, declarative grammar engine and symbol/edit engine do the parsing and editing work.

## Syntax and tokenisation

`RustSyntaxContributor` registers Rust lexical rules with the shared tokeniser:

- Rust keywords mapped to semantic `TokenKind` values covering declarations, visibility, control flow, async/await, modules, traits, `unsafe`, macros, `self`/`Self` and primitive type names (`bool`, `char`, `str`, signed/unsigned integers, `f32`, `f64`).
- Standard strings (`"..."`), raw strings (`r"..."` through `r######"..."######`), byte strings (`b"..."`), raw byte strings (`br"..."`), C strings (`c"..."`) and raw C strings (`cr"..."`).
- Character literals (`'a'`, escapes and Unicode scalar values), byte-character literals (`b'a'`) and lifetimes (`'a`, `'static`) kept as separate tokens for generic and reference parsing.
- `//` line comments (including doc comments) and `/* ... */` block comments.

```json
{
  "capability_id": "codeintelligence.file.tokens",
  "arguments": { "path": "src/lib.rs", "limit": 50 }
}
```

## Declarative Rust grammar

`RustGrammarContributor` registers a declarative grammar that is compiled and executed by the Code Intelligence grammar engine. The builder only composes SDK grammar rules and AST node builders; no custom Rust parser is shipped. Coverage includes:

- `use` declarations, `extern crate` declarations and `mod` declarations, including inline module containers.
- Functions with attributes, visibility, `async`/`unsafe`/`const`/`default`/`extern` modifiers, generic parameters, parameters, return types and `where` clauses.
- Structs (including tuple/unit forms and `union`), enums and enum variants, fields, traits and trait methods.
- Inherent and trait `impl` blocks. Impl blocks are container nodes, so associated items are qualified as `Type.method`, `Type.CONST` and similar.
- Methods, associated constants and type aliases, module-level constants and statics, type aliases, `macro_rules!`/`macro` definitions and parameters (including `self` receivers and pattern parameters).

## Symbol search

`codeintelligence.symbol.search` finds Rust declarations by wildcard query, kind, path and pagination. Symbol kinds cover the Rust declaration forms above, including modules, structs, enums, traits, impl containers, functions, methods, fields, variants, constants, statics, type aliases, macros and parameters.

```json
{ "kind": "struct" }
```

```json
{ "query": "parse_*" }
```

```json
{ "kind": ["method", "function"] }
```

## Full-symbol reads

`codeintelligence.symbol.read` returns a complete Rust declaration, including its signature and body. Methods declared inside an `impl` block are addressed with a dot-qualified name such as `Calculator.compute`.

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/lib.rs",
    "name": "Calculator.compute"
  }
}
```

## Targeted context

Generic `codeintelligence.symbol.context` returns the declaration, enclosing containers and modules, sibling symbols and cross-file references for a Rust symbol. This is useful before changing a public API, moving a function between modules or checking where a type is used.

## Precision editing

`codeintelligence.code.edit` supports targeted Rust edits without rewriting entire files:

| Operation | Description |
|---|---|
| `rename_symbol` | Renames a Rust symbol and its references across project files with dependency lookup. |
| `get_parameters` | Lists function/method parameters. |
| `add_parameter` | Appends a parameter declaration. |
| `rename_parameter` | Renames a parameter and its uses inside the function/method. |
| `edit_parameter` | Replaces one parameter declaration. |
| `delete_parameter` | Removes a parameter declaration. |
| `replace_function` / `replace_body` | Replaces a full function/method item or body. |

```json
{
  "capability_id": "codeintelligence.code.edit",
  "arguments": {
    "operation": "rename_symbol",
    "path": "src/lib.rs",
    "name": "compute",
    "new_name": "compute_total"
  }
}
```

## File extension handling

`RustFileExtensionHandler` implements `ILanguageFileExtensionHandler` and declares `.rs` files and the `rust` language id to the Code Intelligence framework. Unsupported extensions return actionable `IFileExtensionHandler` guidance.

## Cargo project inspection

`codeintelligence.rust.project.inspect` reads Rust project metadata without requiring Cargo to be installed. It inspects:

- `Cargo.toml` package/workspace metadata, `Cargo.lock`, workspace members, excludes, default members and resolver.
- Normal, development, build, target-specific and workspace dependencies, features, package lints and Cargo targets.
- Package fields such as name, version, edition, `rust-version`, authors, license, repository, links and build script.
- Target and layout detection: library/binary/proc-macro targets, `targetKinds`, crate types, tests/benches/examples directories and test/bench targets.
- Detected Rust frameworks/crates (Tokio, Axum, Actix Web, Serde, SQLx, Bevy, PyO3 and many others) and test/bench crates (rstest, proptest, insta, criterion and others).
- `.cargo/config` and `.cargo/config.toml`, `rust-toolchain`/`rust-toolchain.toml` (channel, profile, components, targets), `rustfmt.toml`/`.rustfmt.toml`, `clippy.toml`/`.clippy.toml`, `deny.toml` and `.editorconfig`.

```json
{
  "capability_id": "codeintelligence.rust.project.inspect",
  "arguments": { "path": "Cargo.toml" }
}
```

An abridged inspection result has the shape:

```json
{
  "target": ".",
  "projectCount": 1,
  "projects": [
    {
      "path": "Cargo.toml",
      "name": "example-app",
      "version": "0.1.0",
      "edition": "2021",
      "rustVersion": "1.80",
      "isWorkspaceRoot": false,
      "dependencies": { "serde": "1.0" },
      "devDependencies": {},
      "buildDependencies": {},
      "features": { "default": [] },
      "lib": false,
      "bin": true,
      "targetKinds": ["bin"],
      "lockfile": "Cargo.lock",
      "packageManager": "cargo",
      "frameworks": ["serde"],
      "testFrameworks": [],
      "isTestProject": false
    }
  ],
  "testProjects": [],
  "testProjectCount": 0,
  "analysis": {
    "isMonorepo": false,
    "isWorkspace": false,
    "workspaceRoots": [],
    "cargoTomlFiles": ["Cargo.toml"],
    "lockfiles": ["Cargo.lock"],
    "cargoConfigFiles": [],
    "toolchainFiles": ["rust-toolchain.toml"],
    "lintConfigFiles": ["rustfmt.toml"],
    "rustfmtConfig": "rustfmt.toml",
    "clippyConfig": null,
    "denyConfig": null,
    "editorConfig": null,
    "configuredFrameworks": ["serde"]
  }
}
```

## Structured diagnostics

`codeintelligence.rust.diagnostics` runs `cargo check --message-format=json` and converts rustc/cargo JSON messages into structured diagnostics. Each diagnostic includes:

| Field | Meaning |
|---|---|
| `id` | Compiler diagnostic code such as `E0308` or a Clippy lint id, when present. |
| `severity` | Normalised severity: `error` or `warning`. |
| `message` | Rendered compiler message. |
| `category` | Category: `compile` for rustc errors, `lint` for warnings and Clippy lints, or `cargo` for Cargo-level failures. |
| `file`, `line`, `column` | Primary source location (may be `null` for Cargo-level messages). |
| `origin` | Tool that produced the diagnostic: `rustc` or `cargo`. |
| `suggestedRemediation` | Targeted fix hint for common rustc codes and lints, or general remediation guidance when no specific rule matches. |

Arguments:

- `path` — optional `Cargo.toml`, directory or Rust source path relative to the project root; defaults to the root `Cargo.toml`. Source paths resolve to their nearest `Cargo.toml`.
- `severity` — optional severity filter (`error` or `warning`), as a string or array of strings.
- `max_diagnostics` — maximum number of diagnostics returned (1–1000, default 200).
- `cargo` — optional executable name/path override used instead of finding `cargo` on `PATH`; `cargo_path` is accepted as an alias.
- `all_targets` — passes `--all-targets` to Cargo when true; defaults to `true`.
- `timeout_seconds` — maximum time to wait for `cargo check` (default 180 seconds).

If `cargo` cannot be found or started, the capability fails with the `tool_missing` error code. If `Cargo.toml` cannot be located it returns `project_not_found`, and a timeout returns `diagnostics_timeout`. Parsing, symbol search/read/context and precision edits never invoke Cargo, so they keep working in projects without a Rust toolchain.

```json
{
  "capability_id": "codeintelligence.rust.diagnostics",
  "arguments": {
    "path": "src/lib.rs",
    "severity": "error",
    "max_diagnostics": 50
  }
}
```

Example response:

```json
{
  "success": false,
  "exitCode": 101,
  "manifest": "Cargo.toml",
  "diagnosticCount": 1,
  "errorCount": 1,
  "warningCount": 0,
  "truncated": false,
  "maxDiagnostics": 50,
  "tools": ["cargo", "rustc"],
  "diagnostics": [
    {
      "id": "E0308",
      "severity": "error",
      "message": "mismatched types",
      "category": "compile",
      "file": "src/lib.rs",
      "line": 12,
      "column": 5,
      "origin": "rustc",
      "suggestedRemediation": "Make the expression and expected type agree by adjusting the value, annotation or explicit conversion."
    }
  ]
}
```

## Rust engineering skills

The plugin contributes 22 individually discoverable skills to the AIO MCP skill registry covering architecture, design principles, ownership and types, collections and iterators, errors/resources, async, concurrency, dependency management, testing, performance, memory, static analysis, quality, security, build/CI and technical debt. See [Rust Engineering Skills]({{ '/skills/' | relative_url }}).

```json
{
  "query": "async rust cancellation timeout",
  "file_type": ".rs",
  "limit": 5
}
```

## Validated integration

The test suite runs symbol search, reads, context and precision edits through the real Code Intelligence engine against multi-file Rust fixtures, exercises Cargo inspection with workspace fixtures and parses deterministic `cargo check` JSON through a fake `cargo` script. See [Development & Testing]({{ '/development/' | relative_url }}) for commands and local SDK overrides.
