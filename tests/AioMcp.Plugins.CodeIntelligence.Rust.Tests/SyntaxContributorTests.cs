using AioMcp.Plugins.CodeIntelligence.Sdk.Syntax;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>Unit tests for the Rust syntax and file extension contribution surfaces.</summary>
    public sealed class SyntaxContributorTests
    {
        /// <summary>Verifies Rust keywords, primitive type names, string forms and comment rules.</summary>
        [Fact]
        public void Syntax_contributor_registers_rust_keywords_strings_and_comments()
        {
            var recorder = new RecordingSyntaxRegistration();
            new RustSyntaxContributor().RegisterTokenKinds(recorder);

            Assert.Equal(TokenKind.KeywordFunction, recorder.Keywords["fn"]);
            Assert.Equal(TokenKind.KeywordStruct, recorder.Keywords["struct"]);
            Assert.Equal(TokenKind.KeywordEnum, recorder.Keywords["enum"]);
            Assert.Equal(TokenKind.KeywordTrait, recorder.Keywords["trait"]);
            Assert.Equal(TokenKind.KeywordModule, recorder.Keywords["mod"]);
            Assert.Equal(TokenKind.KeywordAsync, recorder.Keywords["async"]);
            Assert.Equal(TokenKind.KeywordAwait, recorder.Keywords["await"]);
            Assert.Equal(TokenKind.KeywordMatch, recorder.Keywords["match"]);
            Assert.Equal(TokenKind.KeywordWhere, recorder.Keywords["where"]);
            Assert.Equal(TokenKind.KeywordMutable, recorder.Keywords["mut"]);
            Assert.Equal(TokenKind.KeywordUsing, recorder.Keywords["use"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["i32"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["usize"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["bool"]);
            Assert.Equal(TokenKind.KeywordType, recorder.Keywords["str"]);
            Assert.Contains('"', recorder.StringTypes);
            Assert.Contains("'", recorder.Prefixes);
            Assert.Contains("b'", recorder.Prefixes);
            Assert.Contains("b\"", recorder.Prefixes);
            Assert.Contains("r\"", recorder.Prefixes);
            Assert.Contains("r#\"", recorder.Prefixes);
            Assert.Contains("br#\"", recorder.Prefixes);
            Assert.Contains("//", recorder.LineComments);
            Assert.Contains(("/*", "*/"), recorder.BlockComments);
        }

        /// <summary>Verifies the file extension handler advertises Rust source files.</summary>
        [Fact]
        public void File_extension_handler_reports_rust_extensions()
        {
            var extensions = new RustFileExtensionHandler().GetSupportedExtensions();
            Assert.Equal([".rs"], extensions);
        }

        private sealed class RecordingSyntaxRegistration : ISyntaxRegistration
        {
            public Dictionary<string, TokenKind> Keywords { get; } = new(StringComparer.Ordinal);
            public List<char> StringTypes { get; } = [];
            public List<string> Prefixes { get; } = [];
            public List<string> LineComments { get; } = [];
            public List<(string Open, string Close)> BlockComments { get; } = [];

            public void When(string keyword, TokenKind tokenKind) => Keywords[keyword] = tokenKind;

            public void RegisterStringType(char delimiter) => StringTypes.Add(delimiter);

            public void AddCustomStringReader(string prefix) => Prefixes.Add(prefix);

            public void AddCustomStringReader(string prefix, CustomStringReader reader) => Prefixes.Add(prefix);

            public void RegisterLineComment(string prefix) => LineComments.Add(prefix);

            public void RegisterBlockComment(string open, string close) => BlockComments.Add((open, close));
        }
    }
}
