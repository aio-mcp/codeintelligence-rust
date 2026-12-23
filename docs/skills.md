---
layout: doc
title: Rust Engineering Skills
description: Practical Rust engineering skills served through AIO MCP for ownership, APIs, async, concurrency, Cargo, testing, diagnostics, performance, security and architecture decisions.
permalink: /skills/
---

# Rust Engineering Skills

AIO Code Intelligence — Rust contributes 22 focused engineering skills through the AIO MCP skill registry. Each skill is retrieved individually with `search_skills` and `load_skill`.

Skills combine practical criteria, Rust-specific pitfalls, workflows for investigating code and validation checklists. They are embedded in the plugin package and registered under the `software.rust-engineering` category by the `aio.code-intelligence.rust` plugin.

## Available skills

| Skill ID | Focus |
|---|---|
| `rust-engineering` | Entry playbook and task routing across Rust engineering skills |
| `rust-solid` | SRP, OCP, LSP, ISP and DIP expressed through ownership, traits and generics |
| `rust-dry` | Genuine knowledge duplication vs coincidental similarity, with generics/macros trade-offs |
| `rust-kiss` | Readable ownership and control flow, simpler abstractions, avoiding clever overengineering |
| `rust-yagni` | Avoiding speculative generics, traits, feature flags and unnecessary dependencies |
| `rust-architecture` | Modules, crates, workspace boundaries, layering and Clean/Hexagonal trade-offs |
| `rust-project-structure` | Cargo packages, workspaces, module trees, visibility, tests, examples and metadata |
| `rust-api-design` | Minimal public APIs, type-driven contracts, trait boundaries and SemVer compatibility |
| `rust-language-and-types` | Ownership, borrowing, lifetimes, generics, enums, pattern matching and traits |
| `rust-collections-and-iterators` | Choosing collections, avoiding unnecessary clones/allocations, iterator pipelines |
| `rust-errors-and-resources` | `Result`/`Option`, error design with `thiserror`/`anyhow`, `?`, RAII, `Drop` and cleanup |
| `rust-async` | `async`/`await`, futures, executors/runtimes, timeouts, cancellation and structured concurrency |
| `rust-concurrency` | Threads, `Send`/`Sync`, channels, locks, atomics, rayon and async-vs-thread trade-offs |
| `rust-dependency-management` | Cargo manifests, features, version requirements, lockfiles, workspaces and audits |
| `rust-testing` | Unit/integration/doc tests, fixtures, property testing, async and error-path tests |
| `rust-performance` | Profiling, benchmarks, hot paths, allocations and measured optimisation |
| `rust-memory-management` | Borrowing, lifetimes, smart pointers, arenas, reference cycles, leaks and `unsafe` |
| `rust-static-analysis` | `cargo check`, rustfmt, Clippy, rustc lints, Miri/sanitizers and suppressions |
| `rust-code-quality` | Code smells, complexity, naming, decomposition and refactoring priorities |
| `rust-security` | Input validation, `unsafe` review, injection, deserialisation, secrets, crypto and supply chain |
| `rust-build-and-ci` | Cargo build profiles, caching, feature matrices, quality gates and release packaging |
| `rust-technical-debt` | Prioritisation, incremental refactoring, migration, deprecations and debt tracking |

## Discover and load

Skills are discovered through the standard AIO MCP skill tools. Search with a task description and filter by `.rs` file type:

```json
{
  "name": "search_skills",
  "arguments": {
    "query": "refactor rust ownership borrow checker traits",
    "file_type": ".rs",
    "limit": 5
  }
}
```

Then load the selected skill to receive its full guidance:

```json
{
  "name": "load_skill",
  "arguments": { "skill_id": "rust-language-and-types" }
}
```

Searches can also use `category: "software.rust-engineering"` or target a capability such as `codeintelligence.rust.diagnostics`. Matching skills are returned by the AIO MCP registry; loading one injects its criteria, examples and validation checklist into the current task.

## Task routing examples

| Task | Relevant skills |
|---|---|
| Refactor ownership-heavy or borrow-checker-driven code | `rust-language-and-types`, `rust-solid`, `rust-kiss` |
| Review a Rust module or trait design | `rust-solid`, `rust-dry`, `rust-code-quality` |
| Investigate slow execution or excess allocations | `rust-performance`, `rust-memory-management`, `rust-collections-and-iterators` |
| Fix compiler, Clippy or formatting issues | `rust-static-analysis`, `rust-errors-and-resources` |
| Add or improve tests | `rust-testing`, `rust-errors-and-resources` |
| Improve async or concurrency code | `rust-async`, `rust-concurrency` |
| Review security and `unsafe` usage | `rust-security`, `rust-memory-management` |
| Prepare a release or CI pipeline | `rust-build-and-ci`, `rust-dependency-management`, `rust-static-analysis` |
| Review architecture, workspace or public API | `rust-architecture`, `rust-project-structure`, `rust-api-design` |

## Skills paired with Rust tooling

- `codeintelligence.rust.project.inspect` — Cargo manifests, lockfile, workspaces, dependencies, features, targets, test/bench targets, toolchain files and rustfmt/clippy configuration.
- `codeintelligence.rust.diagnostics` — structured `cargo check --message-format=json` diagnostics with severity, location, origin and suggested remediation.
- `codeintelligence.symbol.context` — declaration details, enclosing scopes, siblings and cross-file references.
- `codeintelligence.symbol.search`, `codeintelligence.symbol.read` and `codeintelligence.code.edit` — locate, inspect and safely modify Rust symbols.

All skills are trusted when the plugin is installed with `--trust` and are served through the standard AIO MCP skill registry.
