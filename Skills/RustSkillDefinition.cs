using System.Collections.Generic;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Skills
{
    /// <summary>Static metadata and embedded-content location for one Rust engineering skill.</summary>
    internal sealed record RustSkillDefinition(
        string Id,
        string Name,
        string Description,
        IReadOnlyList<string> Categories,
        IReadOnlyList<string> Examples,
        IReadOnlyList<string> WorkflowGuidance,
        IReadOnlyList<string> Prerequisites,
        IReadOnlyList<string> RequiredCapabilities,
        IReadOnlyList<string> RecommendedCapabilities,
        IReadOnlyList<string> Dependencies);
}
