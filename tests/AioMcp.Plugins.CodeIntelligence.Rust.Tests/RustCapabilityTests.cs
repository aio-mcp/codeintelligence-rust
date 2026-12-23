using AioMcp.Plugins.CodeIntelligence.Capabilities;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>
    /// End-to-end tests for Rust syntax, grammar AST symbols, symbol reads and targeted edits through
    /// the real Code Intelligence capabilities.
    /// </summary>
    public sealed class RustCapabilityTests
    {
        private const string CalculatorSource = """
            //! Calculator module used by tests.

            /// Precision calculator.
            #[derive(Debug, Clone)]
            pub struct Calculator {
                /// Seed added to every calculation.
                seed: i64,
                label: String,
            }

            /// Operations supported by a calculator.
            pub trait Operation {
                /// Applies the operation to two inputs.
                fn apply(&self, left: i64, right: i64) -> i64;
            }

            impl Calculator {
                /// Creates a calculator with the supplied seed.
                pub fn new(seed: i64) -> Self {
                    Self { seed, label: String::from("calc") }
                }

                // Adds two values and the calculator seed.
                pub fn add(&self, left: i64, right: i64) -> i64 {
                    left + right + self.seed
                }

                // Computes the result of adding two values and a scale.
                pub fn compute(&self, left: i64, right: i64, scale: i64) -> i64 {
                    (left + right) * scale + self.seed
                }

                pub fn multiply(&self, left: i64, right: i64) -> i64 {
                    left * right
                }
            }

            impl Operation for Calculator {
                fn apply(&self, left: i64, right: i64) -> i64 {
                    left + right + self.seed
                }
            }
            """;

        private const string ProgramSource = """
            mod calculator;
            mod types;

            use calculator::{Calculator, Operation};
            use types::DEFAULT_SCALE;

            fn main() {
                let calculator = Calculator::new(7);
                let value = calculator.add(1, 2);
                let squared = calculator.multiply(value, 3);
                println!("Result={}", squared + DEFAULT_SCALE);
            }
            """;

        private const string TypesSource = """
            pub type Handler = fn(i64) -> i64;
            pub const DEFAULT_SCALE: i64 = 1;
            pub static COUNTER: i64 = 0;

            #[derive(Debug)]
            pub enum Mode {
                Fast,
                Slow { retries: u32 },
                Custom(u32),
            }

            pub struct Outer;

            impl Outer {
                pub fn ping(&self) -> &'static str {
                    "pong"
                }
            }

            pub struct Inner;

            impl Inner {
                pub fn ping(&self) -> &'static str {
                    "pong"
                }
            }

            pub async fn fetch(url: &str) -> String {
                url.to_string()
            }

            pub fn configure(host: &str, port: u16, retries: u32) -> String {
                format!("{host}:{port}:{retries}")
            }

            macro_rules! double {
                ($x:expr) => { $x * 2 };
            }

            pub mod util {
                pub fn helper() -> i64 { 42 }
            }
            """;

        /// <summary>Verifies symbol search finds Rust declarations and wildcards.</summary>
        [Fact]
        public async Task Symbol_search_finds_rust_declarations_and_wildcards()
        {
            using var fixture = new RustFixture();
            var capability = new SearchSymbolsCapability();

            var structs = await fixture.InvokeAsync(capability, """{"kind":"struct"}""");
            Assert.True(structs.Success, structs.Error);
            var structNames = structs.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            Assert.Contains("Calculator", structNames);
            Assert.Contains("Outer", structNames);
            Assert.Contains("Inner", structNames);
            Assert.DoesNotContain("Calculator", structs.Output["symbols"]!.AsArray()
                .Where(node => node!["kind"]!.GetValue<string>() != "struct")
                .Select(node => node!["qualifiedName"]!.GetValue<string>()));

            var methods = await fixture.InvokeAsync(capability, """{"query":"add","kind":"method"}""");
            Assert.True(methods.Success, methods.Error);
            Assert.Equal(1, methods.Output!["total"]!.GetValue<int>());
            var add = methods.Output["symbols"]![0]!;
            Assert.Equal("add", add["name"]!.GetValue<string>());
            Assert.Equal("Calculator.add", add["qualifiedName"]!.GetValue<string>());

            var wildcard = await fixture.InvokeAsync(capability, """{"query":"mult*"}""");
            Assert.True(wildcard.Success, wildcard.Error);
            Assert.Equal("multiply", wildcard.Output!["symbols"]![0]!["name"]!.GetValue<string>());

            var parameters = await fixture.InvokeAsync(capability, """{"kind":"parameter","path":"calculator.rs"}""");
            Assert.True(parameters.Success, parameters.Error);
            var parameterNames = parameters.Output!["symbols"]!.AsArray()
                .Select(node => node!["name"]!.GetValue<string>())
                .ToList();
            Assert.Contains("left", parameterNames);
            Assert.Contains("right", parameterNames);
            Assert.Contains("self", parameterNames);

            var fields = await fixture.InvokeAsync(capability, """{"kind":"field","path":"calculator.rs"}""");
            Assert.True(fields.Success, fields.Error);
            var fieldNames = fields.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            Assert.Contains("Calculator.seed", fieldNames);
            Assert.Contains("Calculator.label", fieldNames);

            var traits = await fixture.InvokeAsync(capability, """{"kind":"trait"}""");
            Assert.True(traits.Success, traits.Error);
            Assert.Contains("Operation", traits.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>()));
        }

        /// <summary>Verifies reading a Rust method and struct includes preceding comments.</summary>
        [Fact]
        public async Task Symbol_read_includes_rust_comments()
        {
            using var fixture = new RustFixture();
            var capability = new ReadSymbolCapability();

            var method = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.rs","name":"Calculator.compute"}""");
            Assert.True(method.Success, method.Error);
            var methodOutput = method.Output!;
            Assert.Equal("method", methodOutput["kind"]!.GetValue<string>());
            Assert.True(methodOutput["hasComment"]!.GetValue<bool>());
            Assert.Contains("// Computes the result of adding two values and a scale.", methodOutput["comment"]!["text"]!.GetValue<string>());
            Assert.Contains("pub fn compute(&self, left: i64, right: i64, scale: i64) -> i64 {", methodOutput["symbolText"]!.GetValue<string>());
            Assert.Contains("(left + right) * scale + self.seed", methodOutput["text"]!.GetValue<string>());
            Assert.StartsWith("// Computes the result of adding two values and a scale.", methodOutput["text"]!.GetValue<string>());

            var structNode = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.rs","name":"Calculator","kind":"struct"}""");
            Assert.True(structNode.Success, structNode.Error);
            Assert.True(structNode.Output!["hasComment"]!.GetValue<bool>());
            Assert.Contains("/// Precision calculator.", structNode.Output["text"]!.GetValue<string>());
            Assert.Contains("pub struct Calculator", structNode.Output["symbolText"]!.GetValue<string>());

            var traitMethod = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.rs","name":"Operation.apply","kind":"method"}""");
            Assert.True(traitMethod.Success, traitMethod.Error);
            Assert.Contains("fn apply(&self, left: i64, right: i64) -> i64;", traitMethod.Output!["symbolText"]!.GetValue<string>());
        }

        /// <summary>Verifies edits rename Rust symbols with dependency lookup and edit parameters.</summary>
        [Fact]
        public async Task Edits_support_rename_dependency_lookup_and_parameter_operations()
        {
            using var fixture = new RustFixture();
            var capability = new EditCodeCapability();

            var rename = await fixture.InvokeAsync(
                capability,
                """{"operation":"rename_symbol","path":"calculator.rs","name":"add","new_name":"sum_values"}""");
            Assert.True(rename.Success, rename.Error);
            Assert.Equal(2, rename.Output!["occurrences"]!.GetValue<int>());
            Assert.Contains("pub fn sum_values(&self, left: i64, right: i64) -> i64 {", fixture.Read("calculator.rs"));
            Assert.Contains("calculator.sum_values(1, 2)", fixture.Read("main.rs"));

            var parameters = await fixture.InvokeAsync(
                capability,
                """{"operation":"get_parameters","path":"calculator.rs","name":"sum_values"}""");
            Assert.True(parameters.Success, parameters.Error);
            Assert.Equal(
                ["self", "left", "right"],
                parameters.Output!["parameters"]!.AsArray().Select(node => node!["name"]!.GetValue<string>()));

            var addParameter = await fixture.InvokeAsync(
                capability,
                """{"operation":"add_parameter","path":"calculator.rs","name":"sum_values","parameter":"scale: i64"}""");
            Assert.True(addParameter.Success, addParameter.Error);
            Assert.Contains("pub fn sum_values(&self, left: i64, right: i64, scale: i64) -> i64 {", fixture.Read("calculator.rs"));

            var replaceBody = await fixture.InvokeAsync(
                capability,
                """
                {
                  "operation": "replace_function",
                  "path": "calculator.rs",
                  "name": "multiply",
                  "source": "pub fn multiply(&self, left: i64, right: i64) -> i64 {\n        left * right * 2\n    }"
                }
                """);
            Assert.True(replaceBody.Success, replaceBody.Error);
            Assert.Contains("left * right * 2", fixture.Read("calculator.rs"));

            var replaceWithComment = await fixture.InvokeAsync(
                capability,
                """
                {
                  "operation": "replace_function",
                  "path": "calculator.rs",
                  "name": "compute",
                  "source": "// Computes the scaled result.\n    pub fn compute(&self, left: i64, right: i64, scale: i64) -> i64 {\n        (left + right) * scale + self.seed + 1\n    }",
                  "include_comment": true
                }
                """);
            Assert.True(replaceWithComment.Success, replaceWithComment.Error);
            Assert.DoesNotContain("Computes the result of adding", fixture.Read("calculator.rs"));
            Assert.Contains("Computes the scaled result", fixture.Read("calculator.rs"));
        }

        /// <summary>Verifies broad Rust declaration forms parse into searchable symbols.</summary>
        [Fact]
        public async Task Symbol_search_handles_broad_rust_declaration_forms()
        {
            using var fixture = new RustFixture();
            var capability = new SearchSymbolsCapability();

            foreach (var (kind, expected) in new[]
                     {
                         ("struct", "Calculator"),
                         ("struct", "Outer"),
                         ("struct", "Inner"),
                         ("enum", "Mode"),
                         ("trait", "Operation"),
                         ("method", "Outer.ping"),
                         ("method", "Inner.ping"),
                         ("method", "Calculator.add"),
                         ("method", "Operation.apply"),
                         ("field", "Calculator.seed"),
                         ("field", "Calculator.label"),
                         ("field", "Mode.Fast"),
                         ("field", "Mode.Slow"),
                         ("field", "Mode.Custom"),
                         ("field", "Mode.retries"),
                         ("type-alias", "Handler"),
                         ("constant", "DEFAULT_SCALE"),
                         ("variable", "COUNTER"),
                         ("macro", "double"),
                         ("module", "util"),
                         ("function", "util.helper"),
                         ("function", "fetch"),
                         ("function", "configure")
                     })
            {
                var result = await fixture.InvokeAsync(capability, $$"""{"kind":"{{kind}}"}""");
                Assert.True(result.Success, result.Error);
                var qualified = result.Output!["symbols"]!.AsArray()
                    .Select(node => node!["qualifiedName"]!.GetValue<string>())
                    .ToList();
                Assert.Contains(expected, qualified);
            }
        }

        /// <summary>Verifies generics, lifetimes, where clauses, associated types and raw strings parse into symbols.</summary>
        [Fact]
        public async Task Symbol_search_handles_generics_lifetimes_where_clauses_and_raw_strings()
        {
            using var fixture = new RustFixture();
            fixture.Write("generics.rs", """
                pub struct Pair<T, U> where T: Clone, U: Clone {
                    pub first: T,
                    pub second: U,
                }

                impl<T: Clone, U: Clone> Pair<T, U> where T: Clone {
                    pub fn new(first: T, second: U) -> Self {
                        Self { first, second }
                    }

                    pub fn swap(self) -> Pair<U, T> {
                        Pair { first: self.second, second: self.first }
                    }
                }

                pub trait Container<T> {
                    type Item;
                    fn get(&self) -> Option<&T>;
                }

                impl<T> Container<T> for Vec<T> where T: Clone {
                    type Item = T;

                    fn get(&self) -> Option<&T> {
                        self.first()
                    }
                }

                pub const RAW: &str = r#"hello "world""#;
                pub const BYTES: &[u8] = br#"raw bytes"#;

                pub fn longest<'a>(left: &'a str, right: &'a str) -> &'a str {
                    if left.len() >= right.len() { left } else { right }
                }

                pub fn generic_fn<F: Fn(i32) -> i32>(f: F, x: i32) -> i32 {
                    f(x)
                }
                """);

            var search = new SearchSymbolsCapability();
            var read = new ReadSymbolCapability();

            foreach (var (kind, expected) in new[]
                     {
                         ("struct", "Pair"),
                         ("method", "Pair.new"),
                         ("method", "Pair.swap"),
                         ("trait", "Container"),
                         ("method", "Container.get"),
                         ("type-alias", "Container.Item"),
                         ("method", "Vec.get"),
                         ("type-alias", "Vec.Item"),
                         ("constant", "RAW"),
                         ("constant", "BYTES"),
                         ("function", "longest"),
                         ("function", "generic_fn")
                     })
            {
                var result = await fixture.InvokeAsync(search, $$"""{"kind":"{{kind}}","path":"generics.rs"}""");
                Assert.True(result.Success, result.Error);
                var qualified = result.Output!["symbols"]!.AsArray()
                    .Select(node => node!["qualifiedName"]!.GetValue<string>())
                    .ToList();
                Assert.Contains(expected, qualified);
            }

            var fields = await fixture.InvokeAsync(search, """{"kind":"field","path":"generics.rs"}""");
            Assert.True(fields.Success, fields.Error);
            var fieldNames = fields.Output!["symbols"]!.AsArray()
                .Select(node => node!["qualifiedName"]!.GetValue<string>())
                .ToList();
            Assert.Contains("Pair.first", fieldNames);
            Assert.Contains("Pair.second", fieldNames);

            var longest = await fixture.InvokeAsync(read, """{"path":"generics.rs","name":"longest","kind":"function"}""");
            Assert.True(longest.Success, longest.Error);
            Assert.Contains("pub fn longest<'a>(left: &'a str, right: &'a str) -> &'a str {", longest.Output!["symbolText"]!.GetValue<string>());
            Assert.Contains("if left.len() >= right.len()", longest.Output!["text"]!.GetValue<string>());
        }

        /// <summary>Verifies symbol context reports siblings and references for a Rust method.</summary>
        [Fact]
        public async Task Symbol_context_reports_siblings_and_references()
        {
            using var fixture = new RustFixture();
            var capability = new SymbolContextCapability();

            var result = await fixture.InvokeAsync(
                capability,
                """{"path":"calculator.rs","name":"Calculator.add"}""");
            Assert.True(result.Success, result.Error);
            var output = result.Output!;
            Assert.Contains("Calculator.add", output.ToJsonString());
            Assert.Contains("main.rs", output.ToJsonString());
        }

        private sealed class RustFixture : IDisposable
        {
            public RustFixture()
            {
                _ = typeof(RustSyntaxContributor).Assembly;
                RootPath = Path.Combine(Path.GetTempPath(), "aio-rust-capabilities-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(RootPath);
                Write("Cargo.toml", """
                    [package]
                    name = "demo"
                    version = "0.1.0"
                    edition = "2021"
                    """);
                Write("calculator.rs", CalculatorSource);
                Write("main.rs", ProgramSource);
                Write("types.rs", TypesSource);
            }

            public string RootPath { get; }

            public string Read(string relativePath) => File.ReadAllText(Path.Combine(RootPath, relativePath));

            public void Write(string relativePath, string content) =>
                File.WriteAllText(Path.Combine(RootPath, relativePath), content);

            public Task<AIO.Sdk.Capabilities.CapabilityResult> InvokeAsync(
                AIO.Sdk.Capabilities.ICapability capability,
                string json) =>
                new TestPluginContext(RootPath).InvokeAsync(capability, json);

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
    }
}
