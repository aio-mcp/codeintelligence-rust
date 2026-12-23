using System.Diagnostics;
using AioMcp.Plugins.CodeIntelligence.Capabilities;
using Xunit;
using Xunit.Abstractions;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>
    /// End-to-end integration test that creates a multi-file Rust Cargo project, exercises symbol
    /// search, reads and precision edits through the Code Intelligence capabilities and, when a Rust
    /// toolchain is available, compiles and runs the edited program with cargo.
    /// </summary>
    public sealed class RustEndToEndTests
    {
        private readonly ITestOutputHelper _output;

        public RustEndToEndTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private const string CalculatorSource = """
            //! Calculator module for integration testing.

            #[derive(Debug)]
            pub struct Calculator {
                seed: i64,
            }

            impl Calculator {
                /// Creates a calculator with the supplied seed.
                pub fn new(seed: i64) -> Self {
                    Self { seed }
                }

                // Computes the result of adding two values and a scale.
                pub fn compute(&self, left: i64, right: i64, scale: i64) -> i64 {
                    (left + right) * scale + self.seed
                }

                pub fn square(&self, value: i64) -> i64 {
                    value * value
                }
            }
            """;

        private const string ProgramSource = """
            mod calculator;
            mod types;

            use calculator::Calculator;
            use types::DEFAULT_SCALE;

            fn main() {
                let calculator = Calculator::new(7);
                let value = calculator.compute(2, 3, 4);
                let squared = calculator.square(value);
                println!("Result={}", squared + DEFAULT_SCALE);
            }
            """;

        private const string TypesSource = """
            pub type Handler = fn(i64) -> i64;
            pub const DEFAULT_SCALE: i64 = 1;
            pub static COUNTER: i64 = 0;

            pub enum Mode {
                Fast,
                Slow { retries: u32 },
                Custom(u32),
            }

            pub struct Formatter {
                pub prefix: String,
            }

            impl Formatter {
                pub fn format(&self, value: i64) -> String {
                    format!("{}{}", self.prefix, value)
                }
            }
            """;

        /// <summary>Runs the full Rust scenario and verifies the edited project executes successfully.</summary>
        [Fact]
        public async Task Complex_rust_project_can_be_search_read_edited_and_executed()
        {
            using var fixture = new ComplexFixture();
            var search = new SearchSymbolsCapability();
            var read = new ReadSymbolCapability();
            var edit = new EditCodeCapability();

            _output.WriteLine("Fixture project: " + fixture.RootPath);
            _output.WriteLine("--- initial src/main.rs ---");
            _output.WriteLine(fixture.Read("src/main.rs"));

            var structs = await fixture.InvokeAsync(search, """{"kind":"struct"}""");
            Assert.True(structs.Success, structs.Error);
            var structNames = structs.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            _output.WriteLine("Structs found: " + string.Join(", ", structNames));
            Assert.Contains("Calculator", structNames);
            Assert.Contains("Formatter", structNames);

            var declarations = await fixture.InvokeAsync(
                search,
                """{"kind":["enum","type-alias","field","constant","variable"]}""");
            Assert.True(declarations.Success, declarations.Error);
            var declarationNames = declarations.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            _output.WriteLine("Other declarations: " + string.Join(", ", declarationNames));
            Assert.Contains("Mode", declarationNames);
            Assert.Contains("Handler", declarationNames);
            Assert.Contains("Calculator.seed", declarationNames);
            Assert.Contains("Formatter.prefix", declarationNames);
            Assert.Contains("Mode.Slow", declarationNames);
            Assert.Contains("Mode.retries", declarationNames);
            Assert.Contains("DEFAULT_SCALE", declarationNames);
            Assert.Contains("COUNTER", declarationNames);

            var methods = await fixture.InvokeAsync(search, """{"kind":"method"}""");
            Assert.True(methods.Success, methods.Error);
            var methodNames = methods.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            Assert.Contains("Calculator.compute", methodNames);
            Assert.Contains("Calculator.new", methodNames);
            Assert.Contains("Formatter.format", methodNames);

            var readCompute = await fixture.InvokeAsync(
                read,
                """{"path":"src/calculator.rs","name":"Calculator.compute"}""");
            Assert.True(readCompute.Success, readCompute.Error);
            var readText = readCompute.Output!["text"]!.GetValue<string>();
            _output.WriteLine("--- read compute (with comment context) ---");
            _output.WriteLine(readText);
            Assert.True(readCompute.Output["hasComment"]!.GetValue<bool>());
            Assert.Contains("// Computes the result of adding two values and a scale.", readText);
            Assert.Contains("pub fn compute(&self, left: i64, right: i64, scale: i64) -> i64 {", readText);
            Assert.Contains("(left + right) * scale + self.seed", readText);

            var renameMethod = await fixture.InvokeAsync(
                edit,
                """{"operation":"rename_symbol","path":"src/calculator.rs","name":"compute","new_name":"compute_precision"}""");
            Assert.True(renameMethod.Success, renameMethod.Error);
            _output.WriteLine($"Rename compute -> compute_precision: occurrences={renameMethod.Output!["occurrences"]}, files={renameMethod.Output["filesChanged"]!.ToJsonString()}");
            Assert.Equal(2, renameMethod.Output["occurrences"]!.GetValue<int>());
            Assert.Contains("pub fn compute_precision(&self, left: i64, right: i64, scale: i64) -> i64 {", fixture.Read("src/calculator.rs"));
            Assert.Contains("calculator.compute_precision(2, 3, 4)", fixture.Read("src/main.rs"));

            var parameters = await fixture.InvokeAsync(
                edit,
                """{"operation":"get_parameters","path":"src/calculator.rs","name":"compute_precision"}""");
            Assert.True(parameters.Success, parameters.Error);
            _output.WriteLine("Parameters before edits: " + parameters.Output!["parameters"]!.ToJsonString());
            Assert.Equal(
                ["self", "left", "right", "scale"],
                parameters.Output["parameters"]!.AsArray().Select(node => node!["name"]!.GetValue<string>()));

            var addParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"add_parameter","path":"src/calculator.rs","name":"compute_precision","parameter":"bonus: i64"}""");
            Assert.True(addParameter.Success, addParameter.Error);
            Assert.Contains("pub fn compute_precision(&self, left: i64, right: i64, scale: i64, bonus: i64) -> i64 {", fixture.Read("src/calculator.rs"));

            var renameParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"rename_parameter","path":"src/calculator.rs","name":"compute_precision","parameter":"left","new_name":"lhs"}""");
            Assert.True(renameParameter.Success, renameParameter.Error);
            var afterRenameParameter = fixture.Read("src/calculator.rs");
            Assert.Contains("pub fn compute_precision(&self, lhs: i64, right: i64, scale: i64, bonus: i64) -> i64 {", afterRenameParameter);
            Assert.Contains("(lhs + right) * scale + self.seed", afterRenameParameter);

            var editParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"edit_parameter","path":"src/calculator.rs","name":"compute_precision","parameter":"scale","replacement":"factor: i64"}""");
            Assert.True(editParameter.Success, editParameter.Error);
            Assert.Contains("factor: i64", fixture.Read("src/calculator.rs"));

            var deleteParameter = await fixture.InvokeAsync(
                edit,
                """{"operation":"delete_parameter","path":"src/calculator.rs","name":"compute_precision","parameter":"right"}""");
            Assert.True(deleteParameter.Success, deleteParameter.Error);
            _output.WriteLine("src/calculator.rs after parameter edits:");
            _output.WriteLine(fixture.Read("src/calculator.rs"));
            Assert.Contains("pub fn compute_precision(&self, lhs: i64, factor: i64, bonus: i64) -> i64 {", fixture.Read("src/calculator.rs"));

            var replaceMethod = await fixture.InvokeAsync(
                edit,
                """
                {
                  "operation": "replace_function",
                  "path": "src/calculator.rs",
                  "name": "compute_precision",
                  "include_comment": true,
                  "source": "// Computes the precision result.\n    pub fn compute_precision(&self, lhs: i64, factor: i64, bonus: i64) -> i64 {\n        (lhs + 8) * factor + self.seed + bonus\n    }"
                }
                """);
            Assert.True(replaceMethod.Success, replaceMethod.Error);
            Assert.Contains("(lhs + 8) * factor + self.seed + bonus", fixture.Read("src/calculator.rs"));
            _output.WriteLine("src/calculator.rs after replacing compute_precision:");
            _output.WriteLine(fixture.Read("src/calculator.rs"));

            var replaceMain = await fixture.InvokeAsync(
                edit,
                """
                {
                  "operation": "replace_function",
                  "path": "src/main.rs",
                  "name": "main",
                  "source": "fn main() {\n    let calculator = Calculator::new(7);\n    let value = calculator.compute_precision(2, 4, 0);\n    let squared = calculator.square(value);\n    println!(\"Result={}\", squared + DEFAULT_SCALE);\n}"
                }
                """);
            Assert.True(replaceMain.Success, replaceMain.Error);

            var readReplaced = await fixture.InvokeAsync(
                read,
                """{"path":"src/calculator.rs","name":"Calculator.compute_precision"}""");
            Assert.True(readReplaced.Success, readReplaced.Error);
            Assert.Contains("// Computes the precision result.", readReplaced.Output!["text"]!.GetValue<string>());

            _output.WriteLine("--- edited src/main.rs ---");
            _output.WriteLine(fixture.Read("src/main.rs"));
            _output.WriteLine("--- edited src/calculator.rs ---");
            _output.WriteLine(fixture.Read("src/calculator.rs"));

            var cargo = FindOnPath("cargo");
            if (cargo is null)
            {
                _output.WriteLine("cargo was not found on PATH; skipping compile-and-run verification.");
                return;
            }

            var run = await fixture.RunProgramAsync(cargo);
            _output.WriteLine("--- cargo run --quiet stdout ---");
            _output.WriteLine(run.StandardOutput);
            if (!string.IsNullOrWhiteSpace(run.StandardError))
            {
                _output.WriteLine("--- cargo run --quiet stderr ---");
                _output.WriteLine(run.StandardError);
            }

            Assert.Equal(0, run.ExitCode);
            Assert.Contains("Result=2210", run.StandardOutput);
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

        private sealed class ComplexFixture : IDisposable
        {
            public ComplexFixture()
            {
                _ = typeof(RustSyntaxContributor).Assembly;
                RootPath = Path.Combine(Path.GetTempPath(), "aio-rust-e2e-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(RootPath);
                Write("Cargo.toml", """
                    [package]
                    name = "complex-sample"
                    version = "0.1.0"
                    edition = "2021"
                    """);
                Write("src/calculator.rs", CalculatorSource);
                Write("src/main.rs", ProgramSource);
                Write("src/types.rs", TypesSource);
            }

            public string RootPath { get; }

            public string Read(string relativePath) => File.ReadAllText(Path.Combine(RootPath, relativePath));

            public void Write(string relativePath, string content)
            {
                var fullPath = Path.Combine(RootPath, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, content);
            }

            public Task<AIO.Sdk.Capabilities.CapabilityResult> InvokeAsync(
                AIO.Sdk.Capabilities.ICapability capability,
                string json) =>
                new TestPluginContext(RootPath).InvokeAsync(capability, json);

            public async Task<ProcessResult> RunProgramAsync(string cargo)
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = cargo,
                    WorkingDirectory = RootPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false
                };
                startInfo.ArgumentList.Add("run");
                startInfo.ArgumentList.Add("--quiet");
                startInfo.Environment["CARGO_TERM_COLOR"] = "never";
                startInfo.Environment["CARGO_NET_OFFLINE"] = "true";

                using var process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException("Failed to start cargo.");
                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(120));
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(entireProcessTree: true);
                    throw new TimeoutException("The edited Rust project did not finish executing within 120 seconds.");
                }

                return new ProcessResult(process.ExitCode, await stdoutTask, await stderrTask);
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(RootPath, recursive: true);
                }
                catch (IOException)
                {
                }
            }
        }

        private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
    }
}
