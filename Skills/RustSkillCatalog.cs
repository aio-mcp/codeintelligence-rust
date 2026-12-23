using System.Reflection;
using System.Text;
using AIO.Sdk.Skills;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Skills
{
    /// <summary>
    /// Single source of truth for the Rust engineering skills contributed by this plugin. Metadata
    /// lives in code for discovery while detailed guidance is embedded as individual Markdown
    /// resources so any skill can be loaded without loading the whole collection.
    /// </summary>
    internal static class RustSkillCatalog
    {
        private const string ResourcePrefix = "AioMcp.Plugins.CodeIntelligence.Rust.Skills.Content.";
        private const string SkillVersion = "1.0.0";
        private static readonly string[] RustFileTypes = [".rs"];
        private static readonly string[] AnalysisCapabilities =
            ["codeintelligence.symbol.search", "codeintelligence.symbol.read"];
        private static readonly string[] EditCapabilities = ["codeintelligence.code.edit"];
        private static readonly string[] ProjectCapabilities = ["codeintelligence.rust.project.inspect"];
        private static readonly string[] DiagnosticCapabilities =
            ["codeintelligence.rust.diagnostics", "codeintelligence.rust.project.inspect"];

        private static readonly IReadOnlyList<RustSkillDefinition> Definitions =
        [
            Define(
                "rust-engineering",
                "Rust Engineering Playbook",
                "Entry point for professional Rust engineering. Routes refactoring, debugging, testing, performance, security, diagnostics and release preparation to focused Rust skills and combines them with code intelligence.",
                ["rust", "software-engineering", "workflow"],
                ["Review this Rust project and decide what engineering guidance applies", "Refactor a Rust module safely", "Investigate a slow or panicking Rust function before changing it", "Prepare a Rust change for review"],
                ["Identify the task type and load only the focused skills that apply.", "Gather facts with code intelligence before proposing edits.", "Use the smallest justified change and verify it with cargo check, test, fmt and clippy."],
                ["Know the crate's edition, rust-version, feature policy, dependency set and test layout before applying language-specific advice."],
                [],
                AnalysisCapabilities,
                []),

            Define(
                "rust-solid",
                "SOLID in Rust",
                "Practical application of SRP, OCP, LSP, ISP and DIP in Rust using modules, ownership, traits, generics and composition instead of inheritance.",
                ["rust", "design", "solid", "architecture"],
                ["Split a Rust module or impl block with unrelated responsibilities", "Review a trait with too many methods", "Decide whether a service should take a generic trait bound or a concrete type", "Replace inheritance-style coupling with enums or composition"],
                ["Use SOLID as diagnostic lenses, not automatic reasons to add traits or generics.", "Prefer enums, small traits and composition over inheritance-style hierarchies.", "Verify refactors with focused tests and code intelligence symbol context."],
                ["Identify actual variation points and ownership boundaries before introducing traits or generics."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-dry",
                "DRY in Rust",
                "Distinguishes duplicated knowledge from coincidentally similar code, guides extraction into functions, macros, generics or traits, and explains when small duplication is cheaper than coupling Rust modules.",
                ["rust", "design", "dry", "maintainability"],
                ["Two functions duplicate validation rules that change together - should they share code?", "Find repeated ownership or conversion logic", "Review whether a macro or generic helper is justified"],
                ["Check whether duplicated fragments encode the same rule or merely look alike.", "Extract shared knowledge into a cohesive function, generic helper or trait with a meaningful name.", "Prefer ordinary functions and generics over macros unless syntax repetition truly requires a macro."],
                ["Do not merge code that is expected to evolve for different reasons or hide types behind stringly-typed helpers."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-kiss",
                "KISS in Rust",
                "Reduces accidental complexity in Rust: removes needless generics, trait layers and macros, flattens control flow with match and early returns, and keeps ownership obvious.",
                ["rust", "design", "kiss", "readability"],
                ["Simplify a hard-to-read Rust function", "Remove needless generic or trait layers around a repository", "Make error handling and control flow explicit with match and ?"],
                ["Prefer straightforward ownership, early returns and named intermediate values.", "Remove abstractions that do not hide real variability.", "Use Rust idioms for clarity, not clever iterator chains or macros that obscure behaviour."],
                ["Do not simplify away required invariants, validation or Drop-based cleanup."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-yagni",
                "YAGNI in Rust",
                "Prevents speculative traits, generic parameters, features, macros and extension points in Rust while explaining when designing for change is justified.",
                ["rust", "design", "yagni", "maintainability"],
                ["Remove speculative trait bounds or generic parameters", "Decide whether to add a Cargo feature now", "Review an abstraction layer with only one implementation"],
                ["Implement against current requirements and concrete evidence of change.", "Delete or defer unused traits, feature flags and generic parameters.", "Introduce extensibility only when a second real implementation or measured need exists."],
                ["Do not remove public compatibility surfaces or documented Cargo features without checking downstream users."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-architecture",
                "Rust Software Architecture",
                "Trade-off-driven architecture guidance for Rust: crate and module boundaries, dependency direction, ownership of state, Clean/Hexagonal/Ports and Adapters, workspace layout and avoiding circular dependencies.",
                ["rust", "architecture", "design", "boundaries"],
                ["Review the crates and modules of a Rust workspace", "Decide whether clean architecture or ports and adapters is justified", "Find circular module or crate dependencies", "Design a trait boundary for an external service"],
                ["Expose accurate crate and symbol facts first, then apply only the architectural pattern the project's complexity warrants.", "Document dependency direction and enforce it with workspace crates, modules and visibility.", "Prefer simple modules and explicit ownership over ceremonial generic abstractions."],
                ["Assess team size, deployment model, change frequency and domain complexity before recommending extra crates or layers."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-project-structure",
                "Rust Project Structure & Organisation",
                "Practical Cargo package, workspace, module, visibility and test layout for small, medium and larger Rust projects: lib.rs vs main.rs, mod.rs, feature folders, benches, examples and integration tests.",
                ["rust", "architecture", "project-structure", "organisation"],
                ["Organise a new Cargo binary and library layout", "Review module and crate boundaries in a growing workspace", "Decide where shared utilities and integration tests belong", "Reduce public API surface with pub(crate)"],
                ["Inspect Cargo.toml targets, workspace metadata and module declarations before proposing moves.", "Optimise structure for navigation, ownership and dependency clarity.", "Keep small projects simple; split workspace crates only for real boundaries."],
                ["Check Cargo target paths, public visibility and feature wiring before moving files or modules."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "rust-api-design",
                "Rust Public API Design",
                "Designs deliberate, minimal and maintainable public Rust APIs: ownership in signatures, newtypes, enums, traits, Iterator/Into/TryFrom, documentation, SemVer and non-exhaustive types.",
                ["rust", "design", "api", "public-api"],
                ["Review a public Rust API before publishing", "Reduce accidental public surface in a crate", "Improve error and conversion contracts on a library boundary"],
                ["Minimise public surface with private modules and deliberate re-exports.", "Choose ownership, borrowing and return types intentionally; accept borrowed inputs when appropriate.", "Document panic conditions, errors and SemVer implications; use #[non_exhaustive] where needed."],
                ["Do not break published API signatures without a versioning and compatibility plan."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-language-and-types",
                "Modern Rust Language & Type Design",
                "Applies Rust ownership, borrowing, lifetimes, enums, pattern matching, Option/Result, traits, generics, newtypes and conversion traits based on the crate's edition and rust-version.",
                ["rust", "language", "types", "ownership", "idioms"],
                ["Choose between enum, trait object and generic parameter", "Fix borrow checker or lifetime errors", "Replace stringly typed states with enums and newtypes", "Decide whether to use Box<dyn Trait> or generics"],
                ["Confirm Cargo edition and rust-version before using newer syntax.", "Make invalid states unrepresentable with precise enums, newtypes and Option/Result.", "Prefer borrowing at call sites and owned data at storage boundaries; use From/TryFrom for conversions."],
                ["Let expressions require suitable rust-version and avoid unstable features in stable crates."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-collections-and-iterators",
                "Rust Collections & Iterators",
                "Selects appropriate standard Rust collections and uses iterator adaptors deliberately: Vec, VecDeque, HashMap, BTreeMap, HashSet, BinaryHeap, slices, Entry API, laziness and allocation awareness.",
                ["rust", "language", "collections", "iterators", "performance"],
                ["Choose between HashMap, BTreeMap, HashSet and Vec", "Review iterator chains in a hot path", "Replace repeated linear searches with a map or set", "Decide whether to collect or stream iterator results"],
                ["Match the collection to ordering, lookup, mutation and allocation needs.", "Use the Entry API, slices and iterators instead of index loops where clearer.", "Avoid intermediate collections and redundant clones in hot paths; measure before optimising readability."],
                ["Readability usually wins unless profiling shows allocation or CPU cost on a hot path."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-errors-and-resources",
                "Rust Errors & Resource Management",
                "Robust Rust error handling and deterministic cleanup: Result and ?, thiserror in libraries, anyhow at application edges, custom error enums, source chains, Drop/RAII guards and avoiding panics in libraries.",
                ["rust", "reliability", "errors", "resources"],
                ["Review error handling in a Rust service", "Replace unwrap or expect on fallible external input", "Design a typed error enum for a library", "Fix resource cleanup around files or locks"],
                ["Return Result with meaningful error types and preserve sources; reserve panic/unwrap for proven invariants.", "Use RAII and Drop guards for deterministic cleanup instead of manual close.", "Test error paths and conversion chains."],
                ["Do not expose internal error details or secrets in user-facing errors; avoid over-engineering errors for tiny internal helpers."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-async",
                "Async Rust",
                "Correct and efficient async Rust: async/await, futures, Tokio or async-std runtimes, Send/Sync bounds, cancellation safety, select/join, timeouts, spawn_blocking and async traits.",
                ["rust", "async", "reliability", "performance"],
                ["Review async code in a Tokio service", "Add timeouts and cancellation to an async function", "Fix blocking I/O in an async request handler", "Decide between select! and join!"],
                ["Keep async code async end to end and honour cancellation and timeouts.", "Move blocking I/O and CPU-heavy work off the async executor.", "Understand cancellation safety when using select! and shared state across await points."],
                ["Avoid holding std::sync::Mutex guards across await points; prefer runtime-appropriate primitives."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).ToArray(),
                []),

            Define(
                "rust-concurrency",
                "Rust Concurrency & Parallelism",
                "Concurrency and parallelism guidance for Rust: threads, Send/Sync, Arc, Mutex/RwLock, channels, rayon, atomics, scoped threads, lock ordering and safe shutdown.",
                ["rust", "concurrency", "threading", "reliability"],
                ["Review shared state accessed by multiple threads", "Choose between channels, Arc<Mutex<T>> and atomics", "Investigate a deadlock or race in Rust workers", "Parallelise CPU-bound work with rayon"],
                ["Choose the concurrency model for the workload: message passing, shared immutable state or explicit locking.", "Keep critical sections small, avoid lock ordering cycles and prefer channels for ownership transfer.", "Test shutdown, cancellation and failure cleanup; use loom for tricky lock-free code."],
                ["Never hold a lock guard across an await point or call unknown code while locked."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-dependency-management",
                "Cargo Dependencies, Features & Workspaces",
                "Practical Cargo dependency and workspace management: semantic version requirements, Cargo.lock policy, feature flags, optional/default features, workspace inheritance, target-specific deps and supply-chain audits.",
                ["rust", "cargo", "packaging", "dependencies", "workspaces"],
                ["Review dependencies and Cargo.lock policy in a workspace", "Fix feature flags so optional dependencies stay optional", "Choose between workspace dependencies and per-crate versions", "Audit dependencies with cargo deny or cargo audit"],
                ["Inspect Cargo.toml, Cargo.lock, features and workspace inheritance before changing dependencies.", "Keep default features minimal and verify feature combinations with cargo check/hack.", "Prefer well-maintained crates and run cargo deny/audit in CI where appropriate."],
                ["Minimal versions and feature unification differ in workspaces; do not assume a dependency feature is enabled only for one crate."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "rust-testing",
                "Rust Testing Strategy",
                "Behaviour-focused Rust testing: unit tests in cfg(test), integration tests in tests/, doc tests, parameterised tests with rstest, property tests with proptest, snapshots with insta, benchmarks with criterion and trait-based test doubles.",
                ["rust", "testing", "quality"],
                ["Add unit and integration tests for a Rust crate", "Test error and boundary paths", "Decide between a trait fake and a mocking crate", "Add property tests for a parser or conversion"],
                ["Describe observable behaviour in test names and arrange explicit dependencies.", "Prefer small trait fakes over heavy mocking when clearer.", "Cover success, boundaries, errors, ownership transitions and async cancellation deterministically."],
                ["Match the testing crates already configured by the workspace; do not add a new test framework without a concrete need."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "rust-performance",
                "Rust Performance & Hot Paths",
                "Measurement-led Rust performance engineering: criterion benchmarks, flamegraphs and perf, identifying allocations and clones, iterator vs loop trade-offs, inlining, generics vs dynamic dispatch and release profiles.",
                ["rust", "performance", "profiling", "hot-paths"],
                ["Investigate slow Rust execution", "Optimise a hot loop or data transformation", "Review unnecessary clones or allocations in a request path", "Compare implementations with criterion"],
                ["Measure before optimising and confirm the path is actually hot.", "Change one variable at a time and compare realistic benchmarks.", "Keep readability unless the measured gain justifies the complexity."],
                ["Do not claim performance improvements without benchmarks or profiles."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-memory-management",
                "Rust Memory, Ownership & Allocation",
                "Allocation-aware Rust engineering: stack vs heap, Box/Rc/Arc, RefCell/Cell, Cow, arenas, SmallVec, zero-copy slicing, leak avoidance, Rc cycles and measuring allocations.",
                ["rust", "performance", "memory", "ownership"],
                ["Investigate memory growth in a Rust service", "Reduce peak memory when processing a large file", "Review unnecessary clones and Box allocations", "Decide between String, &str and Cow"],
                ["Measure allocations with profilers, DHAT or custom allocators before restructuring ownership.", "Borrow data where practical and use streaming or chunked processing for large inputs.", "Use Rc/Arc/RefCell deliberately and break Rc cycles with Weak."],
                ["Do not add unsafe allocator tricks or arenas unless measurement justifies the readability and safety cost."],
                [],
                AnalysisCapabilities.Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-static-analysis",
                "Rust Static Analysis, Lints & Formatting",
                "Interprets and resolves rustc warnings, clippy lints and cargo check diagnostics; configures Cargo lints, rustfmt and clippy.toml; manages narrow allows and verifies all targets and features.",
                ["rust", "static-analysis", "diagnostics", "clippy", "linting"],
                ["Fix rustc or clippy diagnostics in a crate", "Configure [lints] and clippy.toml", "Investigate an unused warning or clippy suggestion", "Review broad #[allow(...)] suppressions"],
                ["Read the diagnostic id, severity and primary span before changing code.", "Fix root causes; suppress narrowly with #[allow(...)] and a reason only when justified.", "Run cargo fmt --check and cargo clippy across all targets and relevant features."],
                ["Use the lint configuration and toolchain already configured by the repository instead of adding duplicate tooling."],
                [],
                DiagnosticCapabilities.Concat(AnalysisCapabilities).ToArray(),
                []),

            Define(
                "rust-code-quality",
                "Rust Code Quality & Maintainability",
                "Uses Rust code smells and complexity indicators as investigation prompts rather than mandates: overly complex generics, large functions and modules, deep nesting, boolean parameters, repeated clones and dead code.",
                ["rust", "quality", "code-quality", "refactoring", "maintainability"],
                ["Review a large Rust module for maintainability problems", "Decide whether a generic or trait-heavy function needs simplification", "Find dead code and excessive cloning in a crate"],
                ["Treat metrics and smells as signals to inspect, not automatic refactor instructions.", "Prioritise changes that improve comprehension or reduce real risk.", "Preserve behaviour with tests and avoid cosmetic churn."],
                ["A cohesive straightforward function can be long; splitting it into many tiny helpers may hurt comprehension."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).Concat(EditCapabilities).ToArray(),
                []),

            Define(
                "rust-security",
                "Rust Security & Defensive Programming",
                "Secure Rust implementation: input validation, trust boundaries, SQL/command/template injection, unsafe review, deserialization, path traversal, secrets handling, TLS and supply-chain auditing.",
                ["rust", "security", "defensive-programming", "unsafe"],
                ["Review a Rust endpoint for input validation and injection risks", "Audit unsafe blocks and FFI boundaries", "Check command, path and SQL handling", "Review secrets and dependency risk"],
                ["Validate at trust boundaries and use safe APIs such as parameterised SQL and std::process::Command argument lists.", "Justify every unsafe block with a SAFETY comment and Miri or targeted tests where practical.", "Avoid insecure deserialization and custom crypto; audit dependencies with cargo audit or deny."],
                ["Security review requires knowing the threat model and trust boundaries; do not assume every internal function needs hardening."],
                [],
                AnalysisCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "rust-build-and-ci",
                "Rust Build, CI & Quality Gates",
                "Practical Rust build and verification pipelines: cargo fmt --check, clippy with -D warnings, cargo check/test across targets and features, doc tests, caching, cross-compilation and release publishing.",
                ["rust", "build", "ci", "quality-gates", "release"],
                ["Prepare a Rust release verification pipeline", "Review CI steps for a Cargo workspace", "Add clippy, fmt, test and doc gates to a Rust project"],
                ["Inspect existing CI, toolchain pinning, workspace metadata and scripts first.", "Run the repository's real fmt, clippy, test and build commands in a deterministic order.", "Gate on actionable failures and avoid adding redundant tools."],
                ["Respect repository-specific toolchain files, feature matrices and build scripts; only add gates that match project requirements."],
                [],
                DiagnosticCapabilities.Concat(ProjectCapabilities).ToArray(),
                []),

            Define(
                "rust-technical-debt",
                "Rust Technical Debt & Refactoring Strategy",
                "Managing Rust technical debt deliberately: distinguishing intentional trade-offs from accidental complexity, prioritising by impact and risk, incremental refactoring, regression tests, unsafe reduction and deprecation.",
                ["rust", "refactoring", "technical-debt", "maintenance"],
                ["Plan a safe refactoring sequence for a legacy Rust module", "Prioritise technical debt in a Rust workspace", "Modernise deprecated Rust APIs without breaking callers"],
                ["Assess blast radius and establish regression tests before changing risky code.", "Refactor in small verifiable steps and preserve compatibility where required.", "Document intentional compromises and deferred work."],
                ["Prefer targeted improvements over large rewrites unless the current design is demonstrably unmaintainable."],
                [],
                AnalysisCapabilities.Concat(DiagnosticCapabilities).Concat(EditCapabilities).ToArray(),
                [])
        ];

        internal static IReadOnlyList<string> SkillIds { get; } = Definitions.Select(definition => definition.Id).ToArray();

        internal static IReadOnlyList<SkillDescriptor> DescribeAll()
        {
            var assembly = typeof(RustSkillCatalog).Assembly;
            return Definitions.Select(definition => Describe(definition, assembly)).ToList();
        }

        internal static SkillDescriptor Describe(string id)
        {
            var definition = Definitions.FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
            if (definition is null)
            {
                throw new KeyNotFoundException($"Unknown Rust skill '{id}'.");
            }

            return Describe(definition, typeof(RustSkillCatalog).Assembly);
        }

        private static SkillDescriptor Describe(RustSkillDefinition definition, Assembly assembly)
        {
            return new SkillDescriptor
            {
                Id = definition.Id,
                Name = definition.Name,
                Description = definition.Description,
                Instructions = LoadInstructions(definition, assembly),
                Version = SkillVersion,
                Prerequisites = definition.Prerequisites,
                RequiredCapabilities = definition.RequiredCapabilities,
                RecommendedCapabilities = definition.RecommendedCapabilities,
                Categories = definition.Categories,
                FileTypes = RustFileTypes,
                Examples = definition.Examples,
                WorkflowGuidance = definition.WorkflowGuidance,
                Dependencies = definition.Dependencies
            };
        }

        private static string LoadInstructions(RustSkillDefinition definition, Assembly assembly)
        {
            var resourceName = ResourcePrefix + definition.Id + ".md";
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded skill content '{resourceName}' was not found.");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd().Trim();
        }

        private static RustSkillDefinition Define(
            string id,
            string name,
            string description,
            IReadOnlyList<string> categories,
            IReadOnlyList<string> examples,
            IReadOnlyList<string> workflowGuidance,
            IReadOnlyList<string> prerequisites,
            IReadOnlyList<string> requiredCapabilities,
            IReadOnlyList<string> recommendedCapabilities,
            IReadOnlyList<string> dependencies)
        {
            return new RustSkillDefinition(
                id,
                name,
                description,
                categories,
                examples,
                workflowGuidance,
                prerequisites,
                requiredCapabilities,
                recommendedCapabilities,
                dependencies);
        }
    }
}
