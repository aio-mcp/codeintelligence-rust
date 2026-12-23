using AIO.Sdk;
using AioMcp.Plugins.CodeIntelligence.Rust.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>Verifies the Rust engineering skills are registered, metadata-rich and individually loadable.</summary>
    public sealed class RustSkillTests
    {
        private static readonly string[] ExpectedSkillIds =
        [
            "rust-engineering", "rust-solid", "rust-dry", "rust-kiss", "rust-yagni",
            "rust-architecture", "rust-project-structure", "rust-api-design",
            "rust-language-and-types", "rust-collections-and-iterators", "rust-errors-and-resources",
            "rust-async", "rust-concurrency", "rust-dependency-management", "rust-testing",
            "rust-performance", "rust-memory-management", "rust-static-analysis",
            "rust-code-quality", "rust-security", "rust-build-and-ci", "rust-technical-debt"
        ];

        /// <summary>Verifies the plugin registers every skill and both language-specific capabilities.</summary>
        [Fact]
        public void Plugin_configure_registers_rust_skills_category_and_capabilities()
        {
            var builder = new PluginBuilder();
            new RustPlugin().Configure(builder);

            Assert.Equal(ExpectedSkillIds.Length, builder.Skills.Count);
            var ids = builder.Skills.Select(item => item.Descriptor.Id).OrderBy(id => id).ToList();
            Assert.Equal(ExpectedSkillIds.OrderBy(id => id).ToList(), ids);

            var category = Assert.Single(builder.Categories).Descriptor;
            Assert.Equal("software.rust-engineering", category.Id);
            Assert.Contains("rust", category.Tags);
            foreach (var id in ExpectedSkillIds)
            {
                Assert.Contains(id, category.Skills);
            }

            var capabilityIds = builder.Capabilities.Select(item => item.Descriptor.Id).ToList();
            Assert.Contains(RustProjectInspectCapability.CapabilityId, capabilityIds);
            Assert.Contains(RustDiagnosticsCapability.CapabilityId, capabilityIds);
        }

        /// <summary>Verifies each skill has practical content, discovery metadata and Rust task triggers.</summary>
        [Fact]
        public void Every_skill_has_practical_guidance_and_discovery_metadata()
        {
            var builder = new PluginBuilder();
            new RustPlugin().Configure(builder);

            foreach (var registration in builder.Skills)
            {
                var skill = registration.Descriptor;
                Assert.False(string.IsNullOrWhiteSpace(skill.Name), skill.Id);
                Assert.True(skill.Description.Length > 60, $"{skill.Id} description is too short.");
                Assert.True(skill.Instructions.Length > 1000, $"{skill.Id} instructions are too short.");
                Assert.Contains("## ", skill.Instructions);
                Assert.Contains("Validat", skill.Instructions, StringComparison.OrdinalIgnoreCase);
                Assert.NotEmpty(skill.Categories);
                Assert.Contains("rust", skill.Categories);
                Assert.Contains(".rs", skill.FileTypes);
                Assert.NotEmpty(skill.Examples);
                Assert.NotEmpty(skill.WorkflowGuidance);
            }
        }
    }
}
