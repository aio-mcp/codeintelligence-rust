using System.Text.Json;
using AIO.Sdk;
using AIO.Sdk.Capabilities;
using AIO.Sdk.Execution;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    internal sealed class TestPluginContext : IPluginContext
    {
        public TestPluginContext(string root)
        {
            Project = new TestProject(root);
        }

        public string PluginId => "aio.code-intelligence";
        public IPluginStorage Storage => null!;
        public IPluginLogger Logger => null!;
        public IProjectContext Project { get; }
        public JsonElement Configuration => default;
        public AIO.Sdk.Eventing.IEventBus Events => null!;
        public bool HasPermission(AioPermission permission) => true;

        public async Task<CapabilityResult> InvokeAsync(ICapability capability, string json)
        {
            using var document = JsonDocument.Parse(json);
            var invocation = new CapabilityInvocation
            {
                ExecutionId = "exec_test",
                CapabilityId = capability.Describe().Id,
                Arguments = document.RootElement.Clone(),
                Services = this,
                Execution = null!
            };
            return await capability.ExecuteAsync(invocation, CancellationToken.None);
        }

        private sealed class TestProject : IProjectContext
        {
            public TestProject(string root)
            {
                RootPath = Path.GetFullPath(root);
                Name = "rust-tests";
            }

            public string RootPath { get; }
            public string Name { get; }
            public string? ConfigPath => null;

            public string ResolvePath(string path)
            {
                var full = Path.GetFullPath(Path.Combine(RootPath, path));
                if (!full.StartsWith(RootPath, StringComparison.Ordinal))
                {
                    throw new UnauthorizedAccessException($"Path '{path}' resolves outside the project root.");
                }

                return full;
            }

            public bool IsPathWithinProject(string path) =>
                Path.GetFullPath(path).StartsWith(RootPath, StringComparison.Ordinal);
        }
    }
}
