using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using AIO.Sdk;
using AIO.Sdk.Capabilities;
using AIO.Sdk.Execution;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Capabilities
{
    /// <summary>
    /// Runs <c>cargo check --message-format=json</c> for a Rust manifest and converts rustc/cargo
    /// compiler messages into structured diagnostics with id, severity, message, category, file,
    /// line, column, origin and suggested remediation.
    /// </summary>
    public sealed class RustDiagnosticsCapability : ICapability
    {
        /// <summary>The stable capability identifier.</summary>
        public const string CapabilityId = "codeintelligence.rust.diagnostics";

        private const int DefaultMaxDiagnostics = 200;
        private const int DefaultTimeoutSeconds = 180;

        /// <summary>Describes the structured Rust/Cargo diagnostics capability.</summary>
        public CapabilityDescriptor Describe() => new()
        {
            Id = CapabilityId,
            Name = "Rust Cargo Diagnostics",
            Description =
                "Runs cargo check --message-format=json and returns structured rustc and cargo diagnostics with " +
                "id, severity, message, category, file, line, column, origin and suggested remediation.",
            Tags = ["rust", "cargo", "rustc", "diagnostics", "warnings", "errors", "build", "static-analysis", "code.quality"],
            Categories = ["rust", "software.rust-engineering", "codeintelligence"],
            Inputs = ["project"],
            Outputs = ["diagnostics"],
            Permissions = [AioPermission.FileSystemRead, AioPermission.ProcessExecution],
            InputSchema = JsonNode.Parse(
                """
                {
                  "type": "object",
                  "properties": {
                    "path": {
                      "type": "string",
                      "description": "Optional Cargo.toml, directory or Rust source file path relative to the project root. Defaults to the root Cargo.toml."
                    },
                    "severity": {
                      "oneOf": [{ "type": "string" }, { "type": "array", "items": { "type": "string" } }],
                      "description": "Optional severity filter: error or warning."
                    },
                    "max_diagnostics": {
                      "type": "integer",
                      "minimum": 1,
                      "maximum": 1000,
                      "description": "Maximum diagnostics returned. Defaults to 200."
                    },
                    "cargo": {
                      "type": "string",
                      "description": "Optional cargo executable name or path override. Defaults to `cargo` on PATH."
                    },
                    "all_targets": {
                      "type": "boolean",
                      "description": "Check all targets (lib, bins, tests, examples, benches). Defaults to true."
                    },
                    "timeout_seconds": {
                      "type": "integer",
                      "minimum": 1,
                      "maximum": 600,
                      "description": "Maximum time to wait for cargo check. Defaults to 180 seconds."
                    }
                  },
                  "additionalProperties": false
                }
                """)
        };

        /// <summary>Runs cargo check and returns structured diagnostics.</summary>
        public async Task<CapabilityResult> ExecuteAsync(CapabilityInvocation invocation, CancellationToken cancellationToken)
        {
            string? path;
            string? cargoOverride;
            IReadOnlyList<string> severityValues;
            int maxDiagnostics;
            int timeoutSeconds;
            bool allTargets;
            try
            {
                var arguments = invocation.Arguments;
                path = CapabilityArguments.GetOptionalString(arguments, "path");
                cargoOverride = CapabilityArguments.GetOptionalString(arguments, "cargo") ??
                                CapabilityArguments.GetOptionalString(arguments, "cargo_path");
                severityValues = CapabilityArguments.GetOptionalStringList(arguments, "severity");
                maxDiagnostics = CapabilityArguments.GetOptionalInt(arguments, "max_diagnostics") ?? DefaultMaxDiagnostics;
                timeoutSeconds = CapabilityArguments.GetOptionalInt(arguments, "timeout_seconds") ?? DefaultTimeoutSeconds;
                allTargets = CapabilityArguments.GetOptionalBool(arguments, "all_targets", true);
            }
            catch (ArgumentException ex)
            {
                return CapabilityResult.Fail(ex.Message, "invalid_arguments");
            }

            if (maxDiagnostics is < 1 or > 1000)
            {
                return CapabilityResult.Fail("Argument 'max_diagnostics' must be between 1 and 1000.", "invalid_arguments");
            }

            if (timeoutSeconds is < 1 or > 600)
            {
                return CapabilityResult.Fail("Argument 'timeout_seconds' must be between 1 and 600.", "invalid_arguments");
            }

            var severityFilter = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var value in severityValues)
            {
                var normalized = value.Trim().ToLowerInvariant();
                if (normalized is not ("error" or "warning"))
                {
                    return CapabilityResult.Fail(
                        $"Unknown severity '{value}'. Use 'error' or 'warning'.",
                        "invalid_arguments");
                }

                severityFilter.Add(normalized);
            }

            var rootPath = invocation.Services.Project.RootPath;
            string? manifestPath;
            try
            {
                manifestPath = ResolveManifest(rootPath, path, invocation.Services.Project);
            }
            catch (UnauthorizedAccessException ex)
            {
                return CapabilityResult.Fail(ex.Message, "path_outside_project");
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return CapabilityResult.Fail(ex.Message, "invalid_path");
            }

            if (manifestPath is null)
            {
                return CapabilityResult.Fail(
                    "No Cargo.toml was found for the requested path within the project root.",
                    "project_not_found");
            }

            var manifestDirectory = Path.GetDirectoryName(manifestPath)!;
            var cargoExecutable = string.IsNullOrWhiteSpace(cargoOverride) ? "cargo" : cargoOverride.Trim();
            var startInfo = new ProcessStartInfo
            {
                FileName = cargoExecutable,
                WorkingDirectory = manifestDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("check");
            startInfo.ArgumentList.Add("--message-format=json");
            startInfo.ArgumentList.Add("--quiet");
            startInfo.ArgumentList.Add("--color");
            startInfo.ArgumentList.Add("never");
            startInfo.ArgumentList.Add("--manifest-path");
            startInfo.ArgumentList.Add(manifestPath);
            if (allTargets)
            {
                startInfo.ArgumentList.Add("--all-targets");
            }

            Process? process;
            try
            {
                process = Process.Start(startInfo);
            }
            catch (Win32Exception ex)
            {
                return CapabilityResult.Fail(
                    $"Cargo executable '{cargoExecutable}' was not found or could not be started: {ex.Message}",
                    "tool_missing");
            }

            if (process is null)
            {
                return CapabilityResult.Fail(
                    $"Cargo executable '{cargoExecutable}' could not be started.",
                    "tool_missing");
            }

            string stdout;
            string stderr;
            int exitCode;
            using (process)
            {
                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();
                using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutSource.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
                try
                {
                    await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    TryKill(process);
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }

                    return CapabilityResult.Fail(
                        $"cargo check timed out after {timeoutSeconds} seconds.",
                        "diagnostics_timeout");
                }

                stdout = await SafeAwaitAsync(stdoutTask).ConfigureAwait(false);
                stderr = await SafeAwaitAsync(stderrTask).ConfigureAwait(false);
                exitCode = process.ExitCode;
            }

            var diagnostics = new List<JsonObject>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            ParseCompilerMessages(stdout, rootPath, manifestDirectory, severityFilter, diagnostics, seen);
            ParseCargoStderr(stderr, severityFilter, diagnostics, seen);

            var errorCount = diagnostics.Count(item => item["severity"]!.GetValue<string>() == "error");
            var warningCount = diagnostics.Count(item => item["severity"]!.GetValue<string>() == "warning");
            var truncated = diagnostics.Count > maxDiagnostics;
            var returned = diagnostics.Take(maxDiagnostics).ToList();
            var payload = new JsonObject
            {
                ["success"] = exitCode == 0,
                ["exitCode"] = exitCode,
                ["manifest"] = RelativePath(rootPath, manifestPath),
                ["diagnosticCount"] = returned.Count,
                ["errorCount"] = errorCount,
                ["warningCount"] = warningCount,
                ["truncated"] = truncated,
                ["maxDiagnostics"] = maxDiagnostics,
                ["tools"] = new JsonArray("cargo", "rustc"),
                ["diagnostics"] = new JsonArray(returned.Select(item => (JsonNode?)item).ToArray())
            };

            return CapabilityResult.Ok(payload);
        }

        private static string? ResolveManifest(string rootPath, string? path, IProjectContext project)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                var rootManifest = Path.Combine(rootPath, "Cargo.toml");
                return File.Exists(rootManifest) ? Path.GetFullPath(rootManifest) : null;
            }

            var targetPath = project.ResolvePath(path);
            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                throw new ArgumentException($"Path '{path}' was not found.");
            }

            if (File.Exists(targetPath))
            {
                if (Path.GetFileName(targetPath).Equals("Cargo.toml", StringComparison.OrdinalIgnoreCase))
                {
                    return Path.GetFullPath(targetPath);
                }

                return FindNearestManifest(rootPath, Path.GetDirectoryName(targetPath)!);
            }

            var directManifest = Path.Combine(targetPath, "Cargo.toml");
            return File.Exists(directManifest) ? Path.GetFullPath(directManifest) : FindNearestManifest(rootPath, targetPath);
        }

        private static string? FindNearestManifest(string rootPath, string startDirectory)
        {
            var root = NormalizePath(rootPath);
            var directory = NormalizePath(Path.GetFullPath(startDirectory));
            while (!string.IsNullOrWhiteSpace(directory))
            {
                var candidate = Path.Combine(directory, "Cargo.toml");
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

        private static void ParseCompilerMessages(
            string stdout,
            string rootPath,
            string manifestDirectory,
            HashSet<string> severityFilter,
            List<JsonObject> diagnostics,
            HashSet<string> seen)
        {
            foreach (var rawLine in stdout.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line[0] != '{')
                {
                    continue;
                }

                try
                {
                    using var document = JsonDocument.Parse(line);
                    var root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object ||
                        !root.TryGetProperty("reason", out var reason) ||
                        reason.GetString() != "compiler-message" ||
                        !root.TryGetProperty("message", out var message) ||
                        message.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    var level = GetString(message, "level") ?? "";
                    var severity = level switch
                    {
                        "error" or "failure-note" => "error",
                        "warning" => "warning",
                        _ => null
                    };
                    if (severity is null || (severityFilter.Count > 0 && !severityFilter.Contains(severity)))
                    {
                        continue;
                    }

                    var text = GetString(message, "message") ?? "";
                    var id = "rustc-" + severity;
                    if (message.TryGetProperty("code", out var code) &&
                        code.ValueKind == JsonValueKind.Object &&
                        GetString(code, "code") is { Length: > 0 } codeText)
                    {
                        id = codeText;
                    }

                    string? file = null;
                    int? lineNumber = null;
                    int? column = null;
                    if (message.TryGetProperty("spans", out var spans) && spans.ValueKind == JsonValueKind.Array)
                    {
                        JsonElement? selected = null;
                        foreach (var span in spans.EnumerateArray())
                        {
                            if (selected is null)
                            {
                                selected = span;
                            }

                            if (span.ValueKind == JsonValueKind.Object &&
                                span.TryGetProperty("is_primary", out var primary) &&
                                primary.ValueKind == JsonValueKind.True)
                            {
                                selected = span;
                                break;
                            }
                        }

                        if (selected is { ValueKind: JsonValueKind.Object } chosen)
                        {
                            var rawFile = GetString(chosen, "file_name");
                            file = ResolveDiagnosticPath(rootPath, manifestDirectory, rawFile);
                            if (chosen.TryGetProperty("line_start", out var lineValue) && lineValue.TryGetInt32(out var parsedLine))
                            {
                                lineNumber = parsedLine;
                            }

                            if (chosen.TryGetProperty("column_start", out var columnValue) && columnValue.TryGetInt32(out var parsedColumn))
                            {
                                column = parsedColumn;
                            }
                        }
                    }

                    var category = CategoryFor(id, severity);
                    var dedupeKey = $"{id}|{file}|{lineNumber}|{column}|{severity}|{text}";
                    if (!seen.Add(dedupeKey))
                    {
                        continue;
                    }

                    diagnostics.Add(new JsonObject
                    {
                        ["id"] = id,
                        ["severity"] = severity,
                        ["message"] = text,
                        ["category"] = category,
                        ["file"] = file,
                        ["line"] = lineNumber,
                        ["column"] = column,
                        ["origin"] = "rustc",
                        ["suggestedRemediation"] = SuggestedRemediation(id, severity, category)
                    });
                }
                catch (JsonException)
                {
                    // Cargo occasionally emits non-JSON progress lines on stdout; ignore them.
                }
            }
        }

        private static void ParseCargoStderr(
            string stderr,
            HashSet<string> severityFilter,
            List<JsonObject> diagnostics,
            HashSet<string> seen)
        {
            foreach (var rawLine in stderr.Split('\n'))
            {
                var line = rawLine.Trim();
                string? severity = null;
                string? message = null;
                if (line.StartsWith("error:", StringComparison.OrdinalIgnoreCase))
                {
                    severity = "error";
                    message = line["error:".Length..].Trim();
                }
                else if (line.StartsWith("warning:", StringComparison.OrdinalIgnoreCase))
                {
                    severity = "warning";
                    message = line["warning:".Length..].Trim();
                }

                if (severity is null || string.IsNullOrWhiteSpace(message))
                {
                    continue;
                }

                if (message.Contains("could not compile", StringComparison.OrdinalIgnoreCase) ||
                    message.Contains("build failed", StringComparison.OrdinalIgnoreCase) ||
                    message.StartsWith("aborting due to", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (severityFilter.Count > 0 && !severityFilter.Contains(severity))
                {
                    continue;
                }

                var id = severity == "error" ? "cargo-error" : "cargo-warning";
                var dedupeKey = $"{id}|{severity}|{message}";
                if (!seen.Add(dedupeKey))
                {
                    continue;
                }

                diagnostics.Add(new JsonObject
                {
                    ["id"] = id,
                    ["severity"] = severity,
                    ["message"] = message,
                    ["category"] = "cargo",
                    ["file"] = null,
                    ["line"] = null,
                    ["column"] = null,
                    ["origin"] = "cargo",
                    ["suggestedRemediation"] = severity == "error"
                        ? "Resolve the Cargo manifest, workspace or dependency error reported by cargo, then re-run `cargo check`."
                        : "Review the Cargo warning and fix the manifest, lockfile or build configuration."
                });
            }
        }

        private static string CategoryFor(string id, string severity)
        {
            if (id.StartsWith("clippy::", StringComparison.Ordinal) ||
                id.StartsWith("unused", StringComparison.OrdinalIgnoreCase) ||
                severity == "warning")
            {
                return "lint";
            }

            if (id.Length > 1 && id[0] == 'E' && char.IsDigit(id[1]))
            {
                return "compile";
            }

            return "compile";
        }

        private static string SuggestedRemediation(string id, string severity, string category)
        {
            if (id.StartsWith("unused", StringComparison.OrdinalIgnoreCase))
            {
                return "Remove the unused item or prefix the binding with `_` if it must remain.";
            }

            return id switch
            {
                "E0308" => "Make the expression and expected type agree by adjusting the value, annotation or explicit conversion.",
                "E0425" => "Declare or import the missing name, or correct the identifier so it resolves in scope.",
                "E0432" or "E0433" or "E0434" => "Check the module/crate path and Cargo.toml dependency, then import the item from the correct module.",
                "E0412" => "Import or define the unknown type and check its spelling and generic arguments.",
                "E0382" => "The value was moved; borrow it, clone it deliberately, or restructure ownership so it is used once.",
                "E0499" or "E0502" or "E0506" or "E0507" or "E0505" => "Rework the borrow or ownership boundary; shorten borrows, borrow immutably, or use split borrowing or a deliberate clone.",
                "E0599" => "Check the method name and trait bounds; import the trait or implement the missing method.",
                "E0277" => "Satisfy the trait bound or add the required trait implementation or derive.",
                "E0061" or "E0060" => "Match the function signature's parameter count and argument types.",
                "E0106" => "Add the required lifetime annotation or return an owned value.",
                "E0716" => "Bind the temporary to a variable so it outlives the borrow, or return an owned value.",
                "E0004" => "Cover all patterns explicitly or add a deliberate wildcard arm.",
                "E0658" => "Use a stable feature, bump the toolchain, or gate the feature behind `#![feature(...)]` on nightly.",
                "E0501" => "Check closure captures and adjust borrows or move semantics.",
                _ when category == "lint" => "Resolve the lint at its source or suppress it narrowly with `#[allow(...)]` and a rationale.",
                _ when severity == "error" => "Read the full rustc message and primary span, fix the root cause, and re-run `cargo check`.",
                _ => "Review the warning, fix the underlying issue, or suppress it narrowly with `#[allow(...)]` and a comment."
            };
        }

        private static string? GetString(JsonElement element, string property)
        {
            return element.ValueKind == JsonValueKind.Object &&
                   element.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static async Task<string> SafeAwaitAsync(Task<string> task)
        {
            try
            {
                return await task.ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
            {
                return string.Empty;
            }
        }

        private static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
            }
        }

        private static string? ResolveDiagnosticPath(string rootPath, string manifestDirectory, string? rawFile)
        {
            if (string.IsNullOrWhiteSpace(rawFile))
            {
                return null;
            }

            try
            {
                var full = Path.IsPathRooted(rawFile)
                    ? Path.GetFullPath(rawFile)
                    : Path.GetFullPath(Path.Combine(manifestDirectory, rawFile));
                var normalizedRoot = NormalizePath(rootPath);
                var normalizedFull = NormalizePath(full);
                if (!IsWithinRoot(normalizedRoot, normalizedFull))
                {
                    return rawFile.Replace('\\', '/');
                }

                return RelativePath(normalizedRoot, normalizedFull);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return rawFile.Replace('\\', '/');
            }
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
    }
}
