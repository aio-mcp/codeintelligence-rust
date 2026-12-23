---
layout: doc
title: Introduction
description: AIO Code Intelligence — Rust adds Rust syntax, grammar, symbol discovery, full-symbol reads, precision edits, Cargo project inspection and structured cargo-check diagnostics to AIO MCP.
permalink: /
---

# AIO Code Intelligence — Rust

AIO Code Intelligence — Rust is the Rust language module for [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) and [AIO MCP](https://aio-mcp.github.io/core/). It plugs into Code Intelligence through the public `AioMcp.Plugins.CodeIntelligence.Sdk` contracts and adds Rust language support for `.rs` files.

The plugin does not ship a separate Rust parser. Instead it contributes lexical rules, declarative grammar rules, symbol metadata and file handling to the existing Code Intelligence tokeniser, grammar engine and symbol/edit engine through `ISyntaxContributor`, `IGrammarContributor` and `ILanguageFileExtensionHandler`. Cargo project inspection and `cargo check` diagnostics are provided as SDK capabilities.

## Install globally

```bash
dotnet tool install --global AIO.Core

aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.2.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Rust@1.0.0 --grant --trust
```

No project-level package reference is needed. The plugins live in the global AIO MCP extensions directory and load automatically for every project. The Rust package is `AioMcp.Plugins.CodeIntelligence.Rust`, the plugin id is `aio.code-intelligence.rust`, the language id is `rust` and the category is `software.rust-engineering`.

## What it does

- **Rust syntax rules** — keywords and primitive type names mapped to semantic token kinds, standard/raw/byte/C strings, character and byte-character literals, lifetimes, and line/block comments.
- **Declarative Rust grammar** — grammar rules for `use`/`mod` declarations, functions, structs, enums and variants, traits, `impl` blocks, methods, associated constants and type aliases, fields, constants, statics, type aliases, macros and parameters. Methods in `impl` blocks are qualified as `Type.method`.
- **Symbol search** — finds Rust declarations by wildcard query, kind, path and name through `codeintelligence.symbol.search`.
- **Full-symbol reads** — returns complete declarations with signatures and bodies through `codeintelligence.symbol.read`.
- **Targeted context** — generic `codeintelligence.symbol.context` returns declarations, enclosing scopes, siblings and cross-file references.
- **Precision editing** — renames symbols across files and edits parameters or function/method bodies through `codeintelligence.code.edit`.
- **File extension handling** — declares `.rs` files and the `rust` language id to Code Intelligence through `ILanguageFileExtensionHandler`.
- **Cargo project inspection** — reads `Cargo.toml`, `Cargo.lock`, workspace metadata, dependencies, features, targets, frameworks, tests/benches, `.cargo` configuration, toolchain files and rustfmt/clippy configuration.
- **Structured diagnostics** — runs `cargo check --message-format=json` and returns compiler diagnostics with id, severity, message, category, file, line, column, origin and suggested remediation.
- **Rust engineering skills** — 22 individually loadable skills covering design, architecture, ownership and types, async, concurrency, Cargo, testing, performance, static analysis, security and technical debt, served through the MCP skill registry.

## Quick start

After installing the plugins globally, start the MCP host in any Rust project and search for structs:

```json
{
  "capability_id": "codeintelligence.symbol.search",
  "arguments": { "kind": "struct" }
}
```

Read a method declared inside an `impl` block:

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/lib.rs",
    "name": "Calculator.compute"
  }
}
```

Rename a symbol across the project:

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

Inspect the Cargo project or collect compiler diagnostics:

```json
{
  "capability_id": "codeintelligence.rust.project.inspect",
  "arguments": {}
}
```

```json
{
  "capability_id": "codeintelligence.rust.diagnostics",
  "arguments": { "severity": "error", "max_diagnostics": 50 }
}
```

## Documentation

- [Installation]({{ '/install/' | relative_url }}) — install from NuGet, load a local build and review requirements.
- [Features]({{ '/features/' | relative_url }}) — tokenisation, grammar, symbols, reads, context, edits, Cargo project inspection and diagnostics.
- [Rust Engineering Skills]({{ '/skills/' | relative_url }}) — the 22 skills and how to discover and load them through MCP.
- [Development & Testing]({{ '/development/' | relative_url }}) — build, test, pack, local SDK/plugin workflows, CI and release publishing.
- [AIO Code Intelligence Documentation](https://aio-mcp.github.io/code-intelligence/) — the host plugin, SDK and language contributor guide.
- [AIO MCP Documentation](https://aio-mcp.github.io/core/) — the host platform, plugin loading and capabilities.
