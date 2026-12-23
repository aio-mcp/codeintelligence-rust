using System.Text.Json;
using System.Text.Json.Nodes;
using AIO.Sdk;
using AIO.Sdk.Capabilities;
using AIO.Sdk.Execution;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Capabilities
{
    /// <summary>
    /// Exposes Rust/Cargo project metadata needed by engineering skills: Cargo.toml package and
    /// workspace metadata, dependencies, features, targets, lockfiles, toolchain files, Cargo config,
    /// rustfmt/clippy configuration and detected frameworks and test tools.
    /// </summary>
    public sealed class RustProjectInspectCapability : ICapability
    {
        /// <summary>The stable capability identifier.</summary>
        public const string CapabilityId = "codeintelligence.rust.project.inspect";

        private static readonly string[] IgnoredDirectories =
        [
            ".git", ".idea", ".vs", ".vscode", "node_modules", "target", "bin", "obj", "artifacts",
            "dist", "build", "out", "vendor", ".cargo-target", ".sccache"
        ];

        private static readonly (string Crate, string Label)[] TestFrameworkDetectors =
        [
            ("rstest", "rstest"),
            ("proptest", "proptest"),
            ("insta", "insta"),
            ("mockall", "mockall"),
            ("trybuild", "trybuild"),
            ("criterion", "criterion"),
            ("divan", "divan"),
            ("loom", "loom"),
            ("quickcheck", "quickcheck"),
            ("arbitrary", "arbitrary"),
            ("fake", "fake"),
            ("assert_cmd", "assert_cmd"),
            ("predicates", "assert_cmd"),
            ("test-case", "test-case"),
            ("serial_test", "serial_test"),
            ("pretty_assertions", "pretty_assertions"),
            ("tokio-test", "tokio-test"),
            ("wiremock", "wiremock"),
            ("httpmock", "httpmock"),
            ("mockito", "mockito")
        ];

        private static readonly (string Crate, string Label)[] FrameworkDetectors =
        [
            ("tokio", "tokio"),
            ("async-std", "async-std"),
            ("smol", "smol"),
            ("rayon", "rayon"),
            ("crossbeam", "crossbeam"),
            ("axum", "axum"),
            ("actix-web", "actix-web"),
            ("rocket", "rocket"),
            ("warp", "warp"),
            ("poem", "poem"),
            ("tower", "tower"),
            ("tower-http", "tower"),
            ("tonic", "tonic"),
            ("prost", "prost"),
            ("hyper", "hyper"),
            ("reqwest", "reqwest"),
            ("sqlx", "sqlx"),
            ("diesel", "diesel"),
            ("sea-orm", "sea-orm"),
            ("rusqlite", "rusqlite"),
            ("mongodb", "mongodb"),
            ("redis", "redis"),
            ("serde", "serde"),
            ("serde_json", "serde"),
            ("tracing", "tracing"),
            ("log", "log"),
            ("clap", "clap"),
            ("structopt", "clap"),
            ("bevy", "bevy"),
            ("ratatui", "ratatui"),
            ("egui", "egui"),
            ("leptos", "leptos"),
            ("yew", "yew"),
            ("dioxus", "dioxus"),
            ("wasm-bindgen", "wasm-bindgen"),
            ("embedded-hal", "embedded-hal"),
            ("askama", "askama"),
            ("tera", "tera"),
            ("handlebars", "handlebars"),
            ("openssl", "openssl"),
            ("rustls", "rustls"),
            ("kube", "kube"),
            ("pyo3", "pyo3"),
            ("napi", "napi"),
            ("uniffi", "uniffi"),
            ("aws-sdk-s3", "aws"),
            ("google-cloud-sdk", "gcp")
        ];

        private static readonly string[] ToolchainFileNames = ["rust-toolchain.toml", "rust-toolchain"];
        private static readonly string[] RustfmtConfigNames = ["rustfmt.toml", ".rustfmt.toml"];
        private static readonly string[] ClippyConfigNames = ["clippy.toml", ".clippy.toml"];
        private static readonly string[] LintConfigNames = ["deny.toml", "clippy.toml", ".clippy.toml", "rustfmt.toml", ".rustfmt.toml"];

        /// <summary>Describes the Rust/Cargo project inspection capability.</summary>
        public CapabilityDescriptor Describe() => new()
        {
            Id = CapabilityId,
            Name = "Inspect Rust Project",
            Description =
                "Reads Rust/Cargo project metadata: Cargo.toml package/workspace settings (name, version, edition, rust-version), " +
                "dependencies (normal, dev, build, target-specific, workspace), features, targets, lockfiles, Cargo config, " +
                "rust-toolchain files, rustfmt/clippy/deny configs, detected frameworks and test/bench directories.",
            Tags = ["file.read", "rust", "cargo", "crates", "project", "metadata", "diagnostics"],
            Categories = ["rust", "software.rust-engineering", "codeintelligence"],
            Inputs = ["project"],
            Outputs = ["metadata"],
            Permissions = [AioPermission.FileSystemRead],
            InputSchema = JsonNode.Parse(
                """
                {
                  "type": "object",
                  "properties": {
                    "path": {
                      "type": "string",
                      "description": "Optional project, Cargo.toml, directory or source file path relative to the project root. Defaults to the whole project."
                    }
                  },
                  "additionalProperties": false
                }
                """)
        };

        /// <summary>Inspects Rust/Cargo project metadata under the requested path.</summary>
        public Task<CapabilityResult> ExecuteAsync(CapabilityInvocation invocation, CancellationToken cancellationToken)
        {
            string? path;
            try
            {
                path = CapabilityArguments.GetOptionalString(invocation.Arguments, "path");
            }
            catch (ArgumentException ex)
            {
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "invalid_arguments"));
            }

            var rootPath = invocation.Services.Project.RootPath;
            string targetPath;
            try
            {
                targetPath = string.IsNullOrWhiteSpace(path)
                    ? Path.GetFullPath(rootPath)
                    : invocation.Services.Project.ResolvePath(path);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "path_outside_project"));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return Task.FromResult(CapabilityResult.Fail(ex.Message, "invalid_path"));
            }

            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                return Task.FromResult(CapabilityResult.Fail($"Path '{path}' was not found.", "file_not_found"));
            }

            try
            {
                var scanDirectory = File.Exists(targetPath) ? Path.GetDirectoryName(targetPath)! : targetPath;
                var scan = ScanRustFiles(rootPath, scanDirectory, cancellationToken);
                if (scan.ProjectGroups.Count == 0 && File.Exists(targetPath) && !Path.GetFileName(targetPath).Equals("Cargo.toml", StringComparison.OrdinalIgnoreCase))
                {
                    var nearest = FindNearestCargoToml(rootPath, scanDirectory);
                    if (nearest is not null)
                    {
                        scan = ScanRustFiles(rootPath, Path.GetDirectoryName(nearest)!, cancellationToken);
                    }
                }

                var projects = BuildProjects(rootPath, scan, cancellationToken);
                var testProjects = new JsonArray();
                foreach (var project in projects)
                {
                    if (project["isTestProject"] is JsonValue testValue &&
                        testValue.TryGetValue<bool>(out var isTest) && isTest &&
                        project["path"] is JsonValue pathValue &&
                        pathValue.TryGetValue<string>(out var projectPath))
                    {
                        testProjects.Add(projectPath);
                    }
                }

                var payload = new JsonObject
                {
                    ["target"] = RelativePath(rootPath, targetPath),
                    ["projectCount"] = projects.Count,
                    ["projects"] = new JsonArray(projects.Select(project => (JsonNode?)project).ToArray()),
                    ["testProjects"] = testProjects,
                    ["testProjectCount"] = testProjects.Count,
                    ["analysis"] = scan.BuildAnalysis(rootPath, projects)
                };
                return Task.FromResult(CapabilityResult.Ok(payload));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return Task.FromResult(CapabilityResult.Fail(
                    $"Could not inspect Rust project metadata: {ex.Message}",
                    "project_inspection_failed"));
            }
        }

        private static List<JsonObject> BuildProjects(
            string rootPath,
            ProjectScan scan,
            CancellationToken cancellationToken)
        {
            var projects = new List<JsonObject>();
            foreach (var group in scan.ProjectGroups.OrderBy(item => item.Directory, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                projects.Add(BuildProject(rootPath, group, scan));
            }

            // Link workspace members to their ancestor workspace root.
            var workspaceRoots = projects
                .Where(project => project["isWorkspaceRoot"] is JsonValue value && value.GetValue<bool>())
                .Select(project => (Project: project, Directory: NormalizePath(Path.GetFullPath(Path.Combine(rootPath, project["directory"]!.GetValue<string>())))))
                .OrderByDescending(item => item.Directory.Length)
                .ToList();
            foreach (var project in projects)
            {
                var directory = NormalizePath(Path.GetFullPath(Path.Combine(rootPath, project["directory"]!.GetValue<string>())));
                var root = workspaceRoots.FirstOrDefault(candidate =>
                    !string.Equals(candidate.Directory, directory, StringComparison.Ordinal) &&
                    IsWithinRoot(candidate.Directory, directory));
                if (root.Project is not null)
                {
                    project["isWorkspaceMember"] = true;
                    project["workspaceRoot"] = root.Project["path"]?.DeepClone();
                }
            }

            projects.Sort((left, right) => string.CompareOrdinal((string?)left["path"], (string?)right["path"]));
            return projects;
        }

        private static JsonObject BuildProject(string rootPath, ProjectGroup group, ProjectScan scan)
        {
            var directory = group.Directory;
            JsonObject? manifest = null;
            string? manifestError = null;
            if (group.CargoToml is not null)
            {
                try
                {
                    manifest = TomlConfigReader.ParseFile(group.CargoToml);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
                {
                    manifestError = ex.Message;
                }
            }

            var package = manifest?["package"] as JsonObject;
            var workspace = manifest?["workspace"] as JsonObject;
            var lib = manifest?["lib"] as JsonObject;
            var dependencies = CloneObject(manifest?["dependencies"] as JsonObject);
            var devDependencies = CloneObject(manifest?["dev-dependencies"] as JsonObject);
            var buildDependencies = CloneObject(manifest?["build-dependencies"] as JsonObject);
            var targetDependencies = CloneObject(manifest?["target"] as JsonObject);
            var features = CloneObject(manifest?["features"] as JsonObject);
            var workspaceDependencies = CloneObject(workspace?["dependencies"] as JsonObject);
            var workspaceLints = CloneNode(workspace?["lints"]);

            var dependencyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in new[] { dependencies, devDependencies, buildDependencies })
            {
                foreach (var (name, _) in source)
                {
                    dependencyNames.Add(name);
                }
            }

            foreach (var (_, targetValue) in targetDependencies)
            {
                if (targetValue is not JsonObject targetTable)
                {
                    continue;
                }

                foreach (var tableName in new[] { "dependencies", "dev-dependencies", "build-dependencies" })
                {
                    if (targetTable[tableName] is JsonObject targetTableDependencies)
                    {
                        foreach (var (name, _) in targetTableDependencies)
                        {
                            dependencyNames.Add(name);
                        }
                    }
                }
            }

            var testFrameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (crate, label) in TestFrameworkDetectors)
            {
                if (dependencyNames.Contains(crate))
                {
                    testFrameworks.Add(label);
                }
            }

            foreach (var (name, _) in devDependencies.Concat(dependencies))
            {
                if (name.Contains("mock", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("-test", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("test-", StringComparison.OrdinalIgnoreCase))
                {
                    testFrameworks.Add(name.ToLowerInvariant());
                }
            }

            var frameworks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (crate, label) in FrameworkDetectors)
            {
                if (dependencyNames.Contains(crate))
                {
                    frameworks.Add(label);
                }
            }

            foreach (var name in dependencyNames)
            {
                if (name.Contains("test", StringComparison.OrdinalIgnoreCase) &&
                    (name.Contains("mock", StringComparison.OrdinalIgnoreCase) || name.Contains("assert", StringComparison.OrdinalIgnoreCase)))
                {
                    testFrameworks.Add(name.ToLowerInvariant());
                }
            }

            var srcDirectory = Path.Combine(directory, "src");
            var hasLib = lib is not null || File.Exists(Path.Combine(srcDirectory, "lib.rs"));
            var hasBin = File.Exists(Path.Combine(srcDirectory, "main.rs")) ||
                         manifest?["bin"] is JsonArray { Count: > 0 };
            var hasProcMacro = lib is not null &&
                               String.Equals(GetString(lib, "proc-macro"), "true", StringComparison.OrdinalIgnoreCase) ||
                               GetBool(lib, "proc-macro") == true;
            var buildScript = GetString(package, "build");
            var hasBuildScript = buildScript is not null
                ? !buildScript.Equals("false", StringComparison.OrdinalIgnoreCase)
                : File.Exists(Path.Combine(directory, "build.rs"));
            var hasTestsDirectory = Directory.Exists(Path.Combine(directory, "tests"));
            var hasBenchesDirectory = Directory.Exists(Path.Combine(directory, "benches"));
            var hasExamplesDirectory = Directory.Exists(Path.Combine(directory, "examples"));

            var testProjectName = GetString(package, "name") ??
                                  Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var isTestProject = testFrameworks.Count > 0 ||
                                (hasTestsDirectory && testProjectName.Contains("test", StringComparison.OrdinalIgnoreCase));
            var lockFile = FindNearestFile(rootPath, directory, "Cargo.lock");
            var members = GetStringArray(workspace?["members"]);
            var exclude = GetStringArray(workspace?["exclude"]);
            var defaultMembers = GetStringArray(workspace?["default-members"]);
            var targetKinds = new List<string>();
            if (hasLib)
            {
                targetKinds.Add("lib");
            }

            if (hasBin)
            {
                targetKinds.Add("bin");
            }

            if (hasProcMacro)
            {
                targetKinds.Add("proc-macro");
            }

            if (hasTestsDirectory)
            {
                targetKinds.Add("test");
            }

            if (hasBenchesDirectory)
            {
                targetKinds.Add("bench");
            }

            if (hasExamplesDirectory)
            {
                targetKinds.Add("example");
            }

            var projectPath = group.CargoToml ?? Path.Combine(directory, "Cargo.toml");
            return new JsonObject
            {
                ["path"] = RelativePath(rootPath, projectPath),
                ["directory"] = RelativePath(rootPath, directory),
                ["name"] = testProjectName,
                ["version"] = package?["version"]?.DeepClone(),
                ["description"] = GetString(package, "description"),
                ["edition"] = GetString(package, "edition"),
                ["rustVersion"] = GetString(package, "rust-version"),
                ["authors"] = package?["authors"]?.DeepClone(),
                ["license"] = package?["license"]?.DeepClone(),
                ["repository"] = GetString(package, "repository"),
                ["homepage"] = GetString(package, "homepage"),
                ["documentation"] = GetString(package, "documentation"),
                ["publish"] = package?["publish"]?.DeepClone(),
                ["cargoToml"] = RelativePath(rootPath, projectPath),
                ["isWorkspaceRoot"] = workspace is not null,
                ["isWorkspaceMember"] = false,
                ["workspaceRoot"] = null,
                ["workspaceMembers"] = ToJsonArray(members),
                ["workspaceExclude"] = ToJsonArray(exclude),
                ["workspaceDefaultMembers"] = ToJsonArray(defaultMembers),
                ["workspaceResolver"] = workspace?["resolver"] is JsonValue resolverValue ? resolverValue.ToString() : null,
                ["workspaceDependencies"] = workspaceDependencies,
                ["workspaceLints"] = workspaceLints,
                ["dependencies"] = dependencies,
                ["devDependencies"] = devDependencies,
                ["buildDependencies"] = buildDependencies,
                ["targetDependencies"] = targetDependencies,
                ["features"] = features,
                ["lints"] = CloneNode(manifest?["lints"]),
                ["lib"] = hasLib,
                ["bin"] = hasBin,
                ["procMacro"] = hasProcMacro,
                ["hasBuildScript"] = hasBuildScript,
                ["buildScript"] = buildScript,
                ["targetKinds"] = ToJsonArray(targetKinds),
                ["hasTestsDirectory"] = hasTestsDirectory,
                ["hasBenchesDirectory"] = hasBenchesDirectory,
                ["hasExamplesDirectory"] = hasExamplesDirectory,
                ["crateTypes"] = lib?["crate-type"]?.DeepClone(),
                ["lockfile"] = lockFile is null ? null : RelativePath(rootPath, lockFile),
                ["packageManager"] = "cargo",
                ["testFrameworks"] = ToJsonArray(testFrameworks),
                ["frameworks"] = ToJsonArray(frameworks),
                ["isTestProject"] = isTestProject,
                ["workspacePatterns"] = ToJsonArray(members),
                ["projectError"] = manifestError
            };
        }

        private static JsonObject CloneObject(JsonObject? source)
        {
            return source is null ? new JsonObject() : (JsonObject)source.DeepClone();
        }

        private static JsonNode? CloneNode(JsonNode? node) => node?.DeepClone();

        private static string? GetString(JsonObject? source, string property)
        {
            return source?[property] is JsonValue value && value.TryGetValue<string>(out var text)
                ? text
                : null;
        }

        private static bool? GetBool(JsonObject? source, string property)
        {
            return source?[property] is JsonValue value && value.TryGetValue<bool>(out var flag)
                ? flag
                : null;
        }

        private static List<string> GetStringArray(JsonNode? node)
        {
            var values = new List<string>();
            if (node is not JsonArray array)
            {
                return values;
            }

            foreach (var item in array)
            {
                if (item is JsonValue value && value.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text))
                {
                    values.Add(text);
                }
            }

            return values;
        }

        private static JsonArray ToJsonArray(IEnumerable<string> values) =>
            new(values
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value, StringComparer.Ordinal)
                .Select(value => (JsonNode?)value)
                .ToArray());

        private static ProjectScan ScanRustFiles(
            string rootPath,
            string scanDirectory,
            CancellationToken cancellationToken)
        {
            var scan = new ProjectScan();
            var groups = new Dictionary<string, ProjectGroup>(StringComparer.OrdinalIgnoreCase);
            var stack = new Stack<string>();
            stack.Push(Path.GetFullPath(scanDirectory));
            while (stack.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var current = stack.Pop();
                foreach (var file in SafeEnumerateFiles(current))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var fileName = Path.GetFileName(file);
                    var relative = RelativePath(rootPath, file);
                    if (fileName.Equals("Cargo.toml", StringComparison.OrdinalIgnoreCase))
                    {
                        GetOrAddGroup(groups, current).CargoToml = Path.GetFullPath(file);
                        scan.CargoTomlFiles.Add(relative);
                    }
                    else if (fileName.Equals("Cargo.lock", StringComparison.OrdinalIgnoreCase))
                    {
                        scan.LockFiles.Add(relative);
                    }
                    else if (fileName.Equals("config.toml", StringComparison.OrdinalIgnoreCase) ||
                             fileName.Equals("config", StringComparison.OrdinalIgnoreCase))
                    {
                        if (relative.Contains(".cargo/", StringComparison.OrdinalIgnoreCase))
                        {
                            scan.CargoConfigFiles.Add(relative);
                        }
                    }
                    else if (ToolchainFileNames.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                    {
                        scan.ToolchainFiles.Add(relative);
                    }
                    else if (RustfmtConfigNames.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                    {
                        scan.LintConfigFiles.Add(relative);
                    }
                    else if (ClippyConfigNames.Contains(fileName, StringComparer.OrdinalIgnoreCase) ||
                             fileName.Equals("deny.toml", StringComparison.OrdinalIgnoreCase))
                    {
                        scan.LintConfigFiles.Add(relative);
                    }
                    else if (fileName.Equals(".editorconfig", StringComparison.OrdinalIgnoreCase))
                    {
                        scan.EditorConfig ??= relative;
                    }
                }

                foreach (var child in SafeEnumerateDirectories(current))
                {
                    var name = Path.GetFileName(child);
                    if (!IgnoredDirectories.Contains(name, StringComparer.OrdinalIgnoreCase))
                    {
                        stack.Push(child);
                    }
                }
            }

            scan.ProjectGroups.AddRange(groups.Values);
            return scan;
        }

        private static ProjectGroup GetOrAddGroup(Dictionary<string, ProjectGroup> groups, string directory)
        {
            if (!groups.TryGetValue(directory, out var group))
            {
                group = new ProjectGroup(directory);
                groups[directory] = group;
            }

            return group;
        }

        private static IEnumerable<string> SafeEnumerateFiles(string directory)
        {
            try
            {
                return Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private static IEnumerable<string> SafeEnumerateDirectories(string directory)
        {
            try
            {
                return Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly).ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private static string? FindNearestCargoToml(string rootPath, string startDirectory)
        {
            return FindNearestFile(rootPath, startDirectory, "Cargo.toml");
        }

        private static string? FindNearestFile(string rootPath, string startDirectory, string fileName)
        {
            var root = NormalizePath(rootPath);
            var directory = NormalizePath(Path.GetFullPath(startDirectory));
            while (!string.IsNullOrWhiteSpace(directory))
            {
                var candidate = Path.Combine(directory, fileName);
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }

                var parent = Path.GetDirectoryName(directory);
                if (parent is null ||
                    string.Equals(parent, directory, StringComparison.Ordinal) ||
                    !IsWithinRoot(root, NormalizePath(parent)))
                {
                    break;
                }

                directory = parent;
            }

            return null;
        }

        private static bool IsWithinRoot(string root, string path)
        {
            if (string.Equals(root, path, StringComparison.Ordinal))
            {
                return true;
            }

            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            var prefix = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            return path.StartsWith(prefix, comparison);
        }

        private static string RelativePath(string rootPath, string fullPath)
        {
            var normalizedRoot = NormalizePath(rootPath);
            var normalizedFull = NormalizePath(fullPath);
            var relative = Path.GetRelativePath(normalizedRoot, normalizedFull).Replace('\\', '/');
            return relative.StartsWith("..", StringComparison.Ordinal) ? normalizedFull : relative;
        }

        private static string NormalizePath(string path)
        {
            var full = Path.GetFullPath(path);
            return !OperatingSystem.IsWindows() &&
                   full.StartsWith("/private/", StringComparison.Ordinal)
                ? full["/private".Length..]
                : full;
        }

        private sealed class ProjectGroup
        {
            internal ProjectGroup(string directory)
            {
                Directory = directory;
            }

            internal string Directory { get; }
            internal string? CargoToml { get; set; }
        }

        private sealed class ProjectScan
        {
            internal List<ProjectGroup> ProjectGroups { get; } = [];
            internal List<string> CargoTomlFiles { get; } = [];
            internal List<string> LockFiles { get; } = [];
            internal List<string> CargoConfigFiles { get; } = [];
            internal List<string> ToolchainFiles { get; } = [];
            internal List<string> LintConfigFiles { get; } = [];
            internal string? EditorConfig { get; set; }

            internal JsonObject BuildAnalysis(string rootPath, List<JsonObject> projects)
            {
                var workspaceRoots = projects
                    .Where(project => project["isWorkspaceRoot"] is JsonValue value && value.GetValue<bool>())
                    .Select(project => project["path"]?.GetValue<string>())
                    .Where(path => path is not null)
                    .Cast<string>()
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToList();
                return new JsonObject
                {
                    ["isMonorepo"] = projects.Count > 1,
                    ["isWorkspace"] = workspaceRoots.Count > 0,
                    ["workspaceRoots"] = ToJsonArray(workspaceRoots),
                    ["workspaceFiles"] = ToJsonArray(CargoTomlFiles),
                    ["cargoTomlFiles"] = ToJsonArray(CargoTomlFiles),
                    ["lockfiles"] = ToJsonArray(LockFiles),
                    ["cargoConfigFiles"] = ToJsonArray(CargoConfigFiles),
                    ["toolchainFiles"] = ToJsonArray(ToolchainFiles),
                    ["toolchain"] = BuildToolchain(rootPath),
                    ["lintConfigFiles"] = ToJsonArray(LintConfigFiles),
                    ["rustfmtConfig"] = FindFirst(rootPath, RustfmtConfigNames),
                    ["clippyConfig"] = FindFirst(rootPath, ClippyConfigNames),
                    ["denyConfig"] = FindFirst(rootPath, ["deny.toml"]),
                    ["editorConfig"] = EditorConfig,
                    ["configuredFrameworks"] = ToJsonArray(projects
                        .SelectMany(project => (project["frameworks"] as JsonArray)?.Select(node => node?.GetValue<string>()) ?? [])
                        .Where(value => value is not null)
                        .Cast<string>())
                };
            }

            private string? FindFirst(string rootPath, string[] names)
            {
                foreach (var name in names)
                {
                    var match = LintConfigFiles.FirstOrDefault(relative =>
                        string.Equals(Path.GetFileName(relative), name, StringComparison.OrdinalIgnoreCase));
                    if (match is not null)
                    {
                        return match;
                    }
                }

                return null;
            }

            private JsonObject? BuildToolchain(string rootPath)
            {
                if (ToolchainFiles.Count == 0)
                {
                    return null;
                }

                var relative = ToolchainFiles
                    .OrderBy(path => path.Count(character => character == '/'))
                    .ThenBy(path => path, StringComparer.Ordinal)
                    .First();
                var fullPath = Path.GetFullPath(Path.Combine(rootPath, relative));
                try
                {
                    if (relative.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
                    {
                        var parsed = TomlConfigReader.ParseFile(fullPath);
                        var table = parsed["toolchain"] as JsonObject;
                        return new JsonObject
                        {
                            ["file"] = relative,
                            ["channel"] = GetString(table, "channel"),
                            ["profile"] = GetString(table, "profile"),
                            ["components"] = CloneNode(table?["components"]) is JsonArray components ? components : new JsonArray(),
                            ["targets"] = CloneNode(table?["targets"]) is JsonArray targets ? targets : new JsonArray(),
                            ["path"] = GetString(table, "path")
                        };
                    }

                    var channel = File.ReadLines(fullPath)
                        .Select(line => line.Trim())
                        .FirstOrDefault(line => line.Length > 0 && !line.StartsWith('#'));
                    return new JsonObject
                    {
                        ["file"] = relative,
                        ["channel"] = channel,
                        ["profile"] = null,
                        ["components"] = new JsonArray(),
                        ["targets"] = new JsonArray(),
                        ["path"] = null
                    };
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
                {
                    return new JsonObject
                    {
                        ["file"] = relative,
                        ["error"] = ex.Message
                    };
                }
            }
        }
    }
}
