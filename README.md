<div align="center">

<img src="docs/assets/images/logo.svg" width="400" alt="AIO Code Intelligence — Rust" />

### Rust language support for AIO Code Intelligence

[![Build](https://github.com/aio-mcp/codeintelligence-rust/actions/workflows/ci.yml/badge.svg)](https://github.com/aio-mcp/codeintelligence-rust/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/AioMcp.Plugins.CodeIntelligence.Rust?label=AioMcp.Plugins.CodeIntelligence.Rust&logo=nuget&color=004880)](https://www.nuget.org/packages/AioMcp.Plugins.CodeIntelligence.Rust)
[![Docs](https://img.shields.io/badge/docs-aio--mcp.github.io%2Fcodeintelligence--rust-0f766e?logo=readthedocs&logoColor=white)](https://aio-mcp.github.io/codeintelligence-rust/)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)

[Documentation](https://aio-mcp.github.io/codeintelligence-rust/) · [Installation](https://aio-mcp.github.io/codeintelligence-rust/install/) · [Features](https://aio-mcp.github.io/codeintelligence-rust/features/) · [Development](https://aio-mcp.github.io/codeintelligence-rust/development/) · [Code Intelligence](https://aio-mcp.github.io/code-intelligence/)

</div>

---

AIO Code Intelligence — Rust is the Rust language module for the [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) plugin. It implements the public `AioMcp.Plugins.CodeIntelligence.Sdk` contracts and plugs into the existing Code Intelligence tokeniser, declarative grammar engine, symbol capabilities and edit engine — **it does not ship a separate parser**:

- `ISyntaxContributor` — registers Rust keywords, primitive type names, raw/byte/C/character string forms, lifetimes and line/block comments.
- `IGrammarContributor` — registers a declarative Rust grammar using SDK combinators that produces AST nodes with semantic `AstNodeType` values for the Code Intelligence grammar engine.
- `IFileExtensionHandler` — declares `.rs` support to the Code Intelligence framework.

## Install globally

The Rust module is a global AIO MCP plugin. Install it once and use it from every Rust project — no project-level package reference is required:

```bash
dotnet tool install --global AIO.Core

aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.1.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Rust@1.0.0 --grant --trust
```

`aio-mcp` downloads the NuGet packages, resolves dependencies and installs the plugins into the global `~/.aiomcp/extensions/` directory. The Rust plugin declares a dependency on `aio.code-intelligence`, so both are installed globally once. See the [installation guide](https://aio-mcp.github.io/codeintelligence-rust/install/) for details.

## Features

- **Rust syntax rules** — keywords, primitive types, normal/raw/byte/raw-byte/C/character literals, lifetimes and `//`/`/* */` comments.
- **Declarative Rust grammar** — `use`/`mod` declarations, functions, structs (named, tuple and unit), enums and variants, traits, inherent and trait `impl` blocks, methods, associated constants/types, fields, constants, statics, type aliases, `macro_rules!`/`macro` declarations and parameters parsed by the Code Intelligence grammar engine.
- **`codeintelligence.symbol.search`** — wildcard/kind/path searches for Rust declarations and parameters with qualified names and source positions (`Calculator.compute`, `Outer.ping`, `Mode.Slow`, `util.helper`).
- **`codeintelligence.symbol.read`** — returns complete Rust declarations including body, doc/line comments and attributes.
- **`codeintelligence.symbol.context`** — declaration, enclosing declarations, siblings and cross-file identifier references.
- **`codeintelligence.code.edit`** — rename symbols with project dependency lookup, get/add/rename/edit/delete parameters, and replace full declarations/bodies with or without comments.
- **Rust/Cargo project inspection** — `codeintelligence.rust.project.inspect` reads Cargo.toml package/workspace metadata (name, version, edition, rust-version, license), dependencies (normal, dev, build, target-specific, workspace), features, targets, lockfiles, `.cargo/config*`, rust-toolchain files, rustfmt/clippy/deny configuration, and detects frameworks and test/bench tools.
- **Structured diagnostics** — `codeintelligence.rust.diagnostics` runs `cargo check --message-format=json` and parses rustc/cargo compiler messages into diagnostics with id, severity, message, category, file, line, column, origin and suggested remediation. Supports `path`, `severity`, `max_diagnostics`, `all_targets`, `timeout_seconds` and a `cargo` executable override.
- **Rust engineering skills** — 22 focused, individually loadable skills covering engineering, SOLID, DRY, KISS, YAGNI, architecture, project structure, API design, language/types, collections/iterators, errors/resources, async, concurrency, Cargo dependencies, testing, performance, memory, static analysis, code quality, security, build/CI and technical debt.
- **File handling** — supports `.rs` with actionable guidance for unsupported extensions.
- **End-to-end tested** — the integration test creates a multi-file Cargo project, performs search/read/edit operations through Code Intelligence capabilities, and (when `cargo` is available) compiles and runs the edited project and asserts its output.

## Build and test

```bash
dotnet build CodeIntelligence.Rust.slnx
dotnet test CodeIntelligence.Rust.slnx
```

Run the complex end-to-end test with visible logs:

```bash
dotnet test CodeIntelligence.Rust.slnx \
  --filter "FullyQualifiedName~Complex_rust_project" \
  --logger "console;verbosity=detailed"
```

The project references the published NuGet package `AioMcp.Plugins.CodeIntelligence.Sdk` `1.1.0` and `AIO.Sdk` `0.0.6` by default. When the sibling `../codeintelligence` repository is present, tests use its local host project automatically; to use the local SDK explicitly:

```bash
dotnet test CodeIntelligence.Rust.slnx -p:UseLocalCodeIntelligenceSdk=true
```

Parsing, symbol search, reads and edits do not need a Rust toolchain. `codeintelligence.rust.diagnostics`, the real-cargo diagnostics test and the end-to-end compile/run step require `cargo` on `PATH` (install with [rustup](https://rustup.rs/)); without it those tests skip the cargo step and the diagnostics tests still cover JSON/stderr parsing with a fake cargo executable.

## Load locally in Code Intelligence

Code Intelligence can load local language plugins by assembly DLL, build-output directory, `.csproj` or project directory without installing or publishing anything to NuGet. Point either `CODE_INTELLIGENCE_LOCAL_PLUGINS` or `aio.config` settings at this repository:

```bash
CODE_INTELLIGENCE_LOCAL_PLUGINS="../codeintelligence-rust" \
aio-mcp --plugin ../codeintelligence/modules/AioPlugin/Source --project ./sample-project
```

```json
{
  "plugins": {
    "aio.code-intelligence": {
      "settings": {
        "languagePlugins": ["../codeintelligence-rust"]
      }
    }
  }
}
```

## Documentation

- [Introduction](https://aio-mcp.github.io/codeintelligence-rust/) — overview and quick start.
- [Installation](https://aio-mcp.github.io/codeintelligence-rust/install/) — NuGet install and local loading.
- [Features](https://aio-mcp.github.io/codeintelligence-rust/features/) — tokenisation, grammar, symbols, reads, edits, Cargo project inspection and diagnostics.
- [Rust Engineering Skills](https://aio-mcp.github.io/codeintelligence-rust/skills/) — the 22 skills and how to discover/load them through MCP.
- [Development & Testing](https://aio-mcp.github.io/codeintelligence-rust/development/) — build, tests, local workflows and releases.
- [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/) — the host plugin and SDK documentation.

## GitHub workflows

- `.github/workflows/ci.yml` — sets up .NET 10 and stable Rust, restores, builds, tests and packs the solution in Release.
- `.github/workflows/pages.yml` — builds the Jekyll docs from `docs/` and deploys to GitHub Pages.
- `.github/workflows/publish-nuget.yml` — runs on GitHub releases, derives the version from the tag, syncs `aio.plugin.json`, packs and publishes the NuGet package using trusted publishing.

Before creating a release, add the `NUGET_USER` repository secret **and** create a NuGet trusted publishing policy for this repository on nuget.org.
