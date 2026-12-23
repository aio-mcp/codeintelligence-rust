---
layout: doc
title: Development & Testing
description: Build and test AIO Code Intelligence — Rust, use local SDK/plugin overrides, pack the NuGet package and understand the CI, Pages and trusted publishing workflows.
permalink: /development/
---

# Development & Testing

## Build and test

```bash
dotnet restore CodeIntelligence.Rust.slnx
dotnet build CodeIntelligence.Rust.slnx
dotnet test CodeIntelligence.Rust.slnx
```

The solution contains the .NET 10 C# plugin library and an xUnit test project. By default the plugin references the published NuGet packages `AioMcp.Plugins.CodeIntelligence.Sdk` `1.1.0` and `AIO.Sdk` `0.0.6`.

Tests cover the syntax contributor and `.rs` file handler, plugin and skill registration/content, symbol search/read/context and precision edits through the real Code Intelligence capabilities, Cargo project inspection, and structured `cargo check` diagnostics. Diagnostics tests use a fake `cargo` script to produce deterministic compiler JSON, so the full suite does not require a Rust toolchain to be installed.

When `cargo` and `rustc` are available on `PATH`, the diagnostics capability can also be exercised against a real Rust project; a Rust toolchain is required only for that diagnostic path, not for parsing, symbols or edits.

## Local SDK and project references

Force the plugin to compile against the sibling Code Intelligence SDK sources instead of the NuGet SDK package:

```bash
dotnet test CodeIntelligence.Rust.slnx -p:UseLocalCodeIntelligenceSdk=true
```

When the sibling `../codeintelligence` repository exists, test builds automatically use local Code Intelligence projects through `-p:UseLocalCodeIntelligenceProjects=true`. This lets the tests run against the local declarative grammar, symbol and edit engine while keeping the published SDK packages as the default for normal builds.

## Pack

```bash
dotnet pack CodeIntelligence.Rust.slnx \
  --configuration Release \
  --output artifacts/packages
```

The package id is `AioMcp.Plugins.CodeIntelligence.Rust`. The `.nupkg` includes the plugin assembly, the SDK dependency declarations and `aio.plugin.json` alongside the library.

## Global plugin install

```bash
aio-mcp install nuget:AioMcp.Plugins.CodeIntelligence.Rust@1.0.0 --grant --trust
```

Verify the installation with `get_platform_status`, inspect `~/.aiomcp/logs/aio.log`, or invoke `codeintelligence.rust.project.inspect`.

## Local plugin loading

```bash
dotnet build CodeIntelligence.Rust.slnx

CODE_INTELLIGENCE_LOCAL_PLUGINS="../codeintelligence-rust" \
aio-mcp --plugin ../codeintelligence/modules/AioPlugin/Source --project ./sample-project
```

Or configure `plugins["aio.code-intelligence"].settings.languagePlugins` in `aio.config`:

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

Code Intelligence can load local language plugins by assembly DLL, build-output directory, `.csproj` or project directory without installing the package globally.

## Repository layout

| Path | Purpose |
|---|---|
| `Plugins/RustPlugin.cs` | Global AIO MCP plugin entry point (`aio.code-intelligence.rust`) registering skills, category and capabilities. |
| `aio.plugin.json` | Global plugin manifest installed with `aio-mcp install`. |
| `Syntax/` | `RustSyntaxContributor` lexical rules and `RustFileExtensionHandler` for `.rs` files. |
| `Grammar/` | Declarative Rust grammar rules compiled by the Code Intelligence grammar engine. |
| `Capabilities/` | `codeintelligence.rust.project.inspect` (Cargo/TOML metadata) and `codeintelligence.rust.diagnostics` (`cargo check` JSON parsing). |
| `Skills/` | Skill metadata catalog and embedded Markdown guidance for 22 Rust engineering skills. |
| `tests/` | xUnit unit, capability, tooling and integration tests; Rust files are test fixtures only. |
| `docs/` | Jekyll documentation site published to GitHub Pages. |

## GitHub workflows

- **CI** (`.github/workflows/ci.yml`) restores, builds, tests and packs `CodeIntelligence.Rust.slnx` in Release with .NET 10. Diagnostic tests use controlled fake `cargo` output, so CI does not depend on a Rust toolchain.
- **Deploy Documentation** (`.github/workflows/pages.yml`) builds the Jekyll site from `docs/` and deploys it to GitHub Pages when docs or the workflow change on `main`.
- **Publish NuGet Packages** (`.github/workflows/publish-nuget.yml`) runs when a GitHub release is created. It validates the release tag as a NuGet semantic version, derives the package version from the tag, syncs `aio.plugin.json`, builds and packs in Release, obtains a short-lived API key through NuGet trusted publishing and pushes the package to nuget.org.

## Publishing a release

NuGet trusted publishing uses OIDC token exchange through `NuGet/login@v1`; no long-lived NuGet API key is stored in repository secrets. Before creating a release:

1. Configure a NuGet trusted publishing policy for the package `AioMcp.Plugins.CodeIntelligence.Rust` on nuget.org, pointing at the `aio-mcp/codeintelligence-rust` repository and the publish workflow.
2. Add the repository secret `NUGET_USER` containing the NuGet username of the trusted publishing policy creator.
3. Push `main`, then create a GitHub release with a valid semantic tag such as `v1.0.0`. The workflow derives version `1.0.0`, updates the manifest version, packs and publishes `AioMcp.Plugins.CodeIntelligence.Rust`.

Publishing fails if `NUGET_USER` is missing, the repository is not allowed by the trusted publishing policy on nuget.org, or the release tag is not a valid semantic version.
