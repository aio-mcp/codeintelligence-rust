using AIO.Sdk;
using AIO.Sdk.Categories;
using AioMcp.Plugins.CodeIntelligence.Rust.Capabilities;
using AioMcp.Plugins.CodeIntelligence.Rust.Skills;

namespace AioMcp.Plugins.CodeIntelligence.Rust
{
    /// <summary>
    /// AIO MCP plugin entry point for the Rust language module. Registers the Rust engineering
    /// category, skills and Rust-specific capabilities; syntax, grammar and file contributors are
    /// discovered from this assembly by Code Intelligence.
    /// </summary>
    public sealed class RustPlugin : IAioPlugin
    {
        /// <summary>
        /// Registers the Rust engineering category, skills and language-specific capabilities.
        /// </summary>
        /// <param name="builder">The host plugin builder.</param>
        public void Configure(IPluginBuilder builder)
        {
            var skills = RustSkillCatalog.DescribeAll();
            builder
                .AddCategory(new TaskCategoryDescriptor
                {
                    Id = "software.rust-engineering",
                    Name = "Rust Engineering",
                    Description =
                        "Professional Rust engineering guidance and language tooling: ownership and type design, architecture, Cargo dependencies, async and concurrency, testing, diagnostics, performance, security and build practices.",
                    Tags =
                    [
                        "rust", "cargo", "crates", "clippy", "engineering", "solid", "dry", "kiss", "yagni",
                        "architecture", "ownership", "borrowing", "async", "testing", "performance",
                        "static-analysis", "security", "refactoring"
                    ],
                    Capabilities =
                    [
                        "codeintelligence.file.tokens",
                        "codeintelligence.symbol.search",
                        "codeintelligence.symbol.read",
                        "codeintelligence.symbol.context",
                        "codeintelligence.code.edit",
                        RustProjectInspectCapability.CapabilityId,
                        RustDiagnosticsCapability.CapabilityId
                    ],
                    Skills = skills.Select(skill => skill.Id).ToList(),
                    Examples =
                    [
                        "Refactor a Rust struct or enum with multiple responsibilities",
                        "Review rustc, clippy and Cargo diagnostics",
                        "Investigate a slow or allocation-heavy Rust function",
                        "Plan unit, integration and property tests for a Rust crate",
                        "Prepare a Cargo workspace release quality gate"
                    ]
                })
                .AddCapability<RustProjectInspectCapability>()
                .AddCapability<RustDiagnosticsCapability>();

            foreach (var skill in skills)
            {
                builder.AddSkill(skill);
            }
        }
    }
}
