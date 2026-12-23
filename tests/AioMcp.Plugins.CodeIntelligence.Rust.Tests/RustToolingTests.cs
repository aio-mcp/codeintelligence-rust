using System.Diagnostics;
using AioMcp.Plugins.CodeIntelligence.Rust.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>Verifies Cargo project metadata inspection and structured cargo-check diagnostics.</summary>
    public sealed class RustToolingTests
    {
        /// <summary>Verifies project inspection reports workspace metadata, dependencies, features and tooling.</summary>
        [Fact]
        public async Task Project_inspect_reports_cargo_workspace_metadata_dependencies_and_tooling()
        {
            using var fixture = new ToolingFixture();
            fixture.Write(".editorconfig", "root = true\n[*.rs]\nindent_size = 4\n");
            fixture.Write("Cargo.lock", "version = 3\n");
            fixture.Write("rust-toolchain.toml", """
                [toolchain]
                channel = "stable"
                components = ["rustfmt", "clippy"]
                targets = ["x86_64-unknown-linux-gnu"]
                profile = "minimal"
                """);
            fixture.Write("rustfmt.toml", "edition = \"2021\"\nmax_width = 100\n");
            fixture.Write("clippy.toml", "msrv = \"1.75\"\n");
            fixture.Write("deny.toml", "[advisories]\nvulnerability = \"deny\"\n");
            fixture.Write(".cargo/config.toml", "[build]\ntarget-dir = \"target\"\n");
            fixture.Write("Cargo.toml", """
                [workspace]
                members = ["crates/core", "crates/app"]
                resolver = "2"

                [workspace.dependencies]
                serde = { version = "1.0", features = ["derive"] }
                """);
            fixture.Write("crates/core/Cargo.toml", """
                [package]
                name = "demo-core"
                version = "1.2.3"
                edition = "2021"
                rust-version = "1.75"
                description = "Core library"
                license = "MIT"

                [dependencies]
                serde = { workspace = true }
                tokio = { version = "1", features = ["rt-multi-thread", "macros"] }

                [dev-dependencies]
                proptest = "1"
                rstest = "0.18"

                [features]
                default = ["std"]
                std = []

                [lints.rust]
                unsafe_code = "forbid"
                """);
            fixture.Write("crates/core/src/lib.rs", "pub fn core_value() -> i64 { 7 }\n");
            fixture.Write("crates/core/tests/core_tests.rs", "#[test]\nfn works() { assert_eq!(7, 7); }\n");
            fixture.Write("crates/app/Cargo.toml", """
                [package]
                name = "demo-app"
                version = "0.2.0"
                edition = "2021"

                [dependencies]
                demo-core = { path = "../core" }
                axum = "0.7"
                tokio = { version = "1", features = ["full"] }

                [build-dependencies]
                cc = "1"
                """);
            fixture.Write("crates/app/src/main.rs", "fn main() { println!(\"demo\"); }\n");
            fixture.Write("crates/app/build.rs", "fn main() {}\n");

            var capability = new RustProjectInspectCapability();
            var result = await fixture.InvokeAsync(capability, "{}");

            Assert.True(result.Success, result.Error);
            Assert.Equal(3, result.Output!["projectCount"]!.GetValue<int>());
            Assert.Equal(1, result.Output["testProjectCount"]!.GetValue<int>());
            Assert.Contains("crates/core/Cargo.toml", result.Output["testProjects"]!.AsArray().Select(node => node!.GetValue<string>()));

            var projects = result.Output["projects"]!.AsArray().Select(node => node!.AsObject()).ToList();
            var root = projects.Single(project => project["path"]!.GetValue<string>() == "Cargo.toml");
            Assert.True(root["isWorkspaceRoot"]!.GetValue<bool>());
            Assert.False(root["isWorkspaceMember"]!.GetValue<bool>());
            Assert.Equal(["crates/app", "crates/core"], root["workspaceMembers"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("2", root["workspaceResolver"]!.GetValue<string>());
            Assert.Equal("1.0", root["workspaceDependencies"]!["serde"]!["version"]!.GetValue<string>());

            var core = projects.Single(project => project["path"]!.GetValue<string>() == "crates/core/Cargo.toml");
            Assert.Equal("demo-core", core["name"]!.GetValue<string>());
            Assert.Equal("1.2.3", core["version"]!.GetValue<string>());
            Assert.Equal("2021", core["edition"]!.GetValue<string>());
            Assert.Equal("1.75", core["rustVersion"]!.GetValue<string>());
            Assert.Equal("Core library", core["description"]!.GetValue<string>());
            Assert.Equal("MIT", core["license"]!.GetValue<string>());
            Assert.True(core["lib"]!.GetValue<bool>());
            Assert.False(core["bin"]!.GetValue<bool>());
            Assert.True(core["isTestProject"]!.GetValue<bool>());
            Assert.True(core["isWorkspaceMember"]!.GetValue<bool>());
            Assert.Equal("Cargo.toml", core["workspaceRoot"]!.GetValue<string>());
            Assert.Equal("Cargo.lock", core["lockfile"]!.GetValue<string>());
            Assert.Contains("lib", core["targetKinds"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("test", core["targetKinds"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.True(core["dependencies"]!["serde"]!["workspace"]!.GetValue<bool>());
            Assert.Equal("1", core["dependencies"]!["tokio"]!["version"]!.GetValue<string>());
            Assert.Contains("rt-multi-thread", core["dependencies"]!["tokio"]!["features"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("1", core["devDependencies"]!["proptest"]!.GetValue<string>());
            Assert.Equal(["std"], core["features"]!["default"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("forbid", core["lints"]!["rust"]!["unsafe_code"]!.GetValue<string>());
            Assert.Contains("tokio", core["frameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("serde", core["frameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("proptest", core["testFrameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("rstest", core["testFrameworks"]!.AsArray().Select(node => node!.GetValue<string>()));

            var app = projects.Single(project => project["path"]!.GetValue<string>() == "crates/app/Cargo.toml");
            Assert.Equal("demo-app", app["name"]!.GetValue<string>());
            Assert.True(app["bin"]!.GetValue<bool>());
            Assert.False(app["lib"]!.GetValue<bool>());
            Assert.True(app["hasBuildScript"]!.GetValue<bool>());
            Assert.Equal("1", app["buildDependencies"]!["cc"]!.GetValue<string>());
            Assert.Contains("axum", app["frameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("tokio", app["frameworks"]!.AsArray().Select(node => node!.GetValue<string>()));

            var analysis = result.Output["analysis"]!.AsObject();
            Assert.True(analysis["isMonorepo"]!.GetValue<bool>());
            Assert.True(analysis["isWorkspace"]!.GetValue<bool>());
            Assert.Equal(["Cargo.toml"], analysis["workspaceRoots"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal(3, analysis["cargoTomlFiles"]!.AsArray().Count);
            Assert.Contains("Cargo.lock", analysis["lockfiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains(".cargo/config.toml", analysis["cargoConfigFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("rust-toolchain.toml", analysis["toolchainFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("stable", analysis["toolchain"]!["channel"]!.GetValue<string>());
            Assert.Equal("minimal", analysis["toolchain"]!["profile"]!.GetValue<string>());
            Assert.Contains("rustfmt", analysis["toolchain"]!["components"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("rustfmt.toml", analysis["rustfmtConfig"]!.GetValue<string>());
            Assert.Equal("clippy.toml", analysis["clippyConfig"]!.GetValue<string>());
            Assert.Equal("deny.toml", analysis["denyConfig"]!.GetValue<string>());
            Assert.Equal(".editorconfig", analysis["editorConfig"]!.GetValue<string>());
            Assert.Contains("rustfmt.toml", analysis["lintConfigFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("clippy.toml", analysis["lintConfigFiles"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("tokio", analysis["configuredFrameworks"]!.AsArray().Select(node => node!.GetValue<string>()));
        }

        /// <summary>Verifies cargo JSON compiler messages become structured diagnostics.</summary>
        [Fact]
        public async Task Diagnostics_returns_structured_rustc_and_cargo_diagnostics()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            using var fixture = new ToolingFixture();
            fixture.Write("Cargo.toml", """
                [package]
                name = "demo"
                version = "0.1.0"
                edition = "2021"
                """);
            fixture.Write("src/main.rs", "fn main() {\n    let value: i32 = \"wrong\";\n}\n");
            var cargoPath = fixture.WriteFakeCargo("cargo", """
                #!/bin/sh
                cat <<'EOF'
                {"reason":"compiler-artifact","package_id":"demo 0.1.0"}
                {"reason":"compiler-message","message":{"level":"error","message":"mismatched types","code":{"code":"E0308"},"spans":[{"file_name":"src/main.rs","line_start":2,"column_start":22,"is_primary":true}],"children":[]}}
                {"reason":"compiler-message","message":{"level":"warning","message":"unused variable: `value`","code":{"code":"unused_variables"},"spans":[{"file_name":"src/main.rs","line_start":2,"column_start":9,"is_primary":true}],"children":[]}}
                {"reason":"compiler-message","message":{"level":"note","message":"expected `i32`, found `&str`","code":null,"spans":[]}}
                {"reason":"build-finished","success":false}
                EOF
                echo 'error: could not compile `demo` (bin "demo") due to 1 previous error' >&2
                exit 101
                """);

            var capability = new RustDiagnosticsCapability();
            var result = await fixture.InvokeAsync(capability, $$"""{"cargo":"{{cargoPath}}"}""");

            Assert.True(result.Success, result.Error);
            Assert.False(result.Output!["success"]!.GetValue<bool>());
            Assert.Equal(101, result.Output["exitCode"]!.GetValue<int>());
            Assert.Equal(2, result.Output["diagnosticCount"]!.GetValue<int>());
            Assert.Equal(1, result.Output["errorCount"]!.GetValue<int>());
            Assert.Equal(1, result.Output["warningCount"]!.GetValue<int>());
            Assert.False(result.Output["truncated"]!.GetValue<bool>());
            Assert.Contains("cargo", result.Output["tools"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Contains("rustc", result.Output["tools"]!.AsArray().Select(node => node!.GetValue<string>()));
            Assert.Equal("Cargo.toml", result.Output["manifest"]!.GetValue<string>());

            var diagnostics = result.Output["diagnostics"]!.AsArray().Select(node => node!.AsObject()).ToList();
            var error = diagnostics.Single(item => item["id"]!.GetValue<string>() == "E0308");
            Assert.Equal("error", error["severity"]!.GetValue<string>());
            Assert.Equal("mismatched types", error["message"]!.GetValue<string>());
            Assert.Equal("compile", error["category"]!.GetValue<string>());
            Assert.Equal("rustc", error["origin"]!.GetValue<string>());
            Assert.Equal("src/main.rs", error["file"]!.GetValue<string>());
            Assert.Equal(2, error["line"]!.GetValue<int>());
            Assert.Equal(22, error["column"]!.GetValue<int>());
            Assert.False(string.IsNullOrWhiteSpace(error["suggestedRemediation"]!.GetValue<string>()));

            var warning = diagnostics.Single(item => item["id"]!.GetValue<string>() == "unused_variables");
            Assert.Equal("warning", warning["severity"]!.GetValue<string>());
            Assert.Equal("lint", warning["category"]!.GetValue<string>());
            Assert.Equal("src/main.rs", warning["file"]!.GetValue<string>());
            Assert.Equal(2, warning["line"]!.GetValue<int>());
            Assert.Equal(9, warning["column"]!.GetValue<int>());
            Assert.Contains("unused", warning["suggestedRemediation"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase);

            var warningsOnly = await fixture.InvokeAsync(capability, $$"""{"cargo":"{{cargoPath}}","severity":"warning"}""");
            Assert.True(warningsOnly.Success, warningsOnly.Error);
            Assert.Equal(1, warningsOnly.Output!["diagnosticCount"]!.GetValue<int>());
            Assert.Equal("unused_variables", warningsOnly.Output["diagnostics"]![0]!["id"]!.GetValue<string>());

            var truncated = await fixture.InvokeAsync(capability, $$"""{"cargo":"{{cargoPath}}","max_diagnostics":1}""");
            Assert.True(truncated.Success, truncated.Error);
            Assert.Equal(1, truncated.Output!["diagnosticCount"]!.GetValue<int>());
            Assert.Equal(1, truncated.Output["errorCount"]!.GetValue<int>());
            Assert.Equal(1, truncated.Output["warningCount"]!.GetValue<int>());
            Assert.True(truncated.Output["truncated"]!.GetValue<bool>());
        }

        /// <summary>Verifies cargo stderr errors become cargo-origin diagnostics.</summary>
        [Fact]
        public async Task Diagnostics_reports_cargo_manifest_errors()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            using var fixture = new ToolingFixture();
            fixture.Write("Cargo.toml", "[package\nname = \"broken\"\n");
            var cargoPath = fixture.WriteFakeCargo("cargo-broken", """
                #!/bin/sh
                echo 'error: failed to parse manifest at `/tmp/Cargo.toml`' >&2
                exit 101
                """);

            var capability = new RustDiagnosticsCapability();
            var result = await fixture.InvokeAsync(capability, $$"""{"cargo":"{{cargoPath}}"}""");

            Assert.True(result.Success, result.Error);
            Assert.False(result.Output!["success"]!.GetValue<bool>());
            Assert.Equal(1, result.Output["diagnosticCount"]!.GetValue<int>());
            var diagnostic = result.Output["diagnostics"]![0]!.AsObject();
            Assert.Equal("cargo-error", diagnostic["id"]!.GetValue<string>());
            Assert.Equal("error", diagnostic["severity"]!.GetValue<string>());
            Assert.Equal("cargo", diagnostic["category"]!.GetValue<string>());
            Assert.Equal("cargo", diagnostic["origin"]!.GetValue<string>());
            Assert.Null(diagnostic["file"]);
            Assert.Contains("failed to parse manifest", diagnostic["message"]!.GetValue<string>());
        }

        /// <summary>Verifies diagnostics fails clearly when cargo is missing or no manifest exists.</summary>
        [Fact]
        public async Task Diagnostics_fails_for_missing_cargo_and_missing_manifest()
        {
            using var fixture = new ToolingFixture();
            var capability = new RustDiagnosticsCapability();

            var noManifest = await fixture.InvokeAsync(capability, "{}");
            Assert.False(noManifest.Success);
            Assert.Equal("project_not_found", noManifest.ErrorCode);

            fixture.Write("Cargo.toml", "[package]\nname = \"demo\"\nversion = \"0.1.0\"\nedition = \"2021\"\n");
            var missingCargo = await fixture.InvokeAsync(capability, """{"cargo":"__aio_missing_cargo_executable__"}""");
            Assert.False(missingCargo.Success);
            Assert.Equal("tool_missing", missingCargo.ErrorCode);
            Assert.Contains("Cargo", missingCargo.Error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Runs real cargo check when a Rust toolchain is installed in the test environment.</summary>
        [Fact]
        public async Task Diagnostics_runs_real_cargo_when_available()
        {
            var cargo = FindOnPath("cargo");
            if (cargo is null)
            {
                return;
            }

            using var fixture = new ToolingFixture();
            fixture.Write("Cargo.toml", """
                [package]
                name = "real-check"
                version = "0.1.0"
                edition = "2021"
                """);
            fixture.Write("src/main.rs", """
                fn main() {
                    let value: i32 = "not a number";
                    println!("{value}");
                }
                """);

            var capability = new RustDiagnosticsCapability();
            var result = await fixture.InvokeAsync(capability, "{}");

            Assert.True(result.Success, result.Error);
            Assert.False(result.Output!["success"]!.GetValue<bool>());
            Assert.NotEqual(0, result.Output["exitCode"]!.GetValue<int>());
            Assert.True(result.Output["errorCount"]!.GetValue<int>() >= 1);
            var diagnostics = result.Output["diagnostics"]!.AsArray().Select(node => node!.AsObject()).ToList();
            var mismatch = diagnostics.FirstOrDefault(item => item["id"]!.GetValue<string>() == "E0308");
            Assert.NotNull(mismatch);
            Assert.Equal("src/main.rs", mismatch!["file"]!.GetValue<string>());
            Assert.Equal(2, mismatch["line"]!.GetValue<int>());
            Assert.Equal("rustc", mismatch["origin"]!.GetValue<string>());
        }

        private static string? FindOnPath(string executable)
        {
            var path = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = Path.Combine(directory, OperatingSystem.IsWindows() ? executable + ".exe" : executable);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private sealed class ToolingFixture : IDisposable
        {
            private readonly string _root;

            public ToolingFixture()
            {
                _ = typeof(RustSyntaxContributor).Assembly;
                _root = Path.Combine(Path.GetTempPath(), "aio-rust-tooling-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_root);
            }

            public string RootPath => _root;

            public void Write(string relativePath, string content)
            {
                var full = Path.Combine(_root, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, content);
            }

            public string WriteFakeCargo(string name, string script)
            {
                var directory = Path.Combine(_root, ".fake-bin");
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, name);
                File.WriteAllText(path, script);
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(path,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }

                return path;
            }

            public Task<AIO.Sdk.Capabilities.CapabilityResult> InvokeAsync(
                AIO.Sdk.Capabilities.ICapability capability,
                string json) =>
                new TestPluginContext(_root).InvokeAsync(capability, json);

            public void Dispose()
            {
                try
                {
                    Directory.Delete(_root, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}
