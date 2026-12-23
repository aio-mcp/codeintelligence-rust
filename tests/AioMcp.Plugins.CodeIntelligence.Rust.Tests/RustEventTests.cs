using AioMcp.Plugins.CodeIntelligence.Sdk.Files;
using Xunit;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Tests
{
    /// <summary>Verifies Rust language identity published to the Code Intelligence event bridge.</summary>
    public sealed class RustEventTests
    {
        /// <summary>Verifies the handler advertises its language id and extensions.</summary>
        [Fact]
        public void File_extension_handler_exposes_rust_language_id()
        {
            var handler = new RustFileExtensionHandler();

            ILanguageFileExtensionHandler languageHandler = handler;
            Assert.Equal("rust", languageHandler.LanguageId);
            Assert.Equal([".rs"], handler.GetSupportedExtensions());
        }
    }
}
