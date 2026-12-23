---
layout: doc
title: Installation
description: Install the Rust language plugin globally for AIO Code Intelligence with aio-mcp, or load a local build from this repository.
permalink: /install/
---

# Installation

AIO Code Intelligence — Rust is a global [AIO MCP](https://aio-mcp.github.io/core/) plugin for [AIO Code Intelligence](https://aio-mcp.github.io/code-intelligence/). Install it once and use it from every Rust project.

It is distributed on NuGet as `AioMcp.Plugins.CodeIntelligence.Rust` and targets .NET 10. The plugin package depends on `AioMcp.Plugins.CodeIntelligence.Sdk` `1.1.0` and `AIO.Sdk` `0.0.6`.

## 1. Install the AIO MCP CLI

```bash
dotnet tool install --global AIO.Core
```

Update an existing installation with `dotnet tool update --global AIO.Core`.

## 2. Install the plugins globally

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence@1.2.0 --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Rust@1.0.0 --grant --trust
```

`aio-mcp` downloads the packages, resolves dependencies and installs the plugin payloads under `~/.aiomcp/extensions/`. No project-level `PackageReference` or helper script is required.

| Plugin id | Package | Purpose |
|---|---|---|
| `aio.code-intelligence` | `AioMcp.Plugins.CodeIntelligence` | Tokenisation, declarative grammar engine, symbol search/read/context and precision edit capabilities. |
| `aio.code-intelligence.rust` | `AioMcp.Plugins.CodeIntelligence.Rust` | Rust syntax, grammar, `.rs` file handling, Cargo project inspection, `cargo check` diagnostics and 22 Rust engineering skills. |

`--grant` grants the plugins their declared permissions. Code Intelligence receives `FileSystemRead` and `FileSystemWrite`; the Rust plugin declares `FileSystemRead` and `ProcessExecution` so it can read Cargo metadata and run `cargo check`. `--trust` marks the plugins and their skills as trusted. The Rust plugin requires the `aio.code-intelligence` plugin `1.2.0` or later.

To install the latest published versions:

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence --grant --trust
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Rust --grant --trust
```

## Verify it works

Start the MCP host normally for any Rust project and search for structs:

```json
{
  "capability_id": "codeintelligence.symbol.search",
  "arguments": { "kind": "struct" }
}
```

Read a method declared in an `impl` block:

```json
{
  "capability_id": "codeintelligence.symbol.read",
  "arguments": {
    "path": "src/lib.rs",
    "name": "Calculator.compute"
  }
}
```

Inspect Cargo project metadata:

```json
{
  "capability_id": "codeintelligence.rust.project.inspect",
  "arguments": {}
}
```

Check installed plugin status with `get_platform_status` or inspect diagnostics in `~/.aiomcp/logs/aio.log`.

## Requirements

| Requirement | Version / notes |
|---|---|
| .NET SDK / runtime | .NET 10 |
| AIO MCP CLI | `aio-mcp` (`AIO.Core`) with NuGet plugin source support |
| AIO Code Intelligence plugin | `aio.code-intelligence` `1.2.0` or later |
| Rust toolchain (optional) | `cargo` and `rustc` on `PATH` — required only for `codeintelligence.rust.diagnostics` |
| Supported file extensions | `.rs` (language id `rust`) |

Rust toolchain is **not** required for tokenisation, grammar/symbol parsing, symbol search, full-symbol reads, context, precision edits, skills or Cargo project inspection. Only `codeintelligence.rust.diagnostics` invokes `cargo check`; it fails with `tool_missing` when `cargo` is not available, unless a `cargo` executable path is supplied explicitly.

## Load a local build

For contributor workflows, Code Intelligence can load this repository without installing or publishing the NuGet package. Build the solution, then point `CODE_INTELLIGENCE_LOCAL_PLUGINS` at the repository:

```bash
dotnet build CodeIntelligence.Rust.slnx

CODE_INTELLIGENCE_LOCAL_PLUGINS="../codeintelligence-rust" \
aio-mcp --plugin ../codeintelligence/modules/AioPlugin/Source --project ./sample-project
```

Alternatively, configure `languagePlugins` in `aio.config`:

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

Local plugins may be referenced by assembly DLL, build-output directory, `.csproj` or project directory. See [Development & Testing]({{ '/development/' | relative_url }}) for build, test and SDK override details.
