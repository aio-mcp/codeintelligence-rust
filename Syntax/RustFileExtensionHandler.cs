using System.Collections.Generic;
using AioMcp.Plugins.CodeIntelligence.Sdk.Files;

namespace AioMcp.Plugins.CodeIntelligence.Rust
{
    /// <summary>Advertises Rust source file extensions supported by this module.</summary>
    public sealed class RustFileExtensionHandler : ILanguageFileExtensionHandler
    {
        /// <summary>Gets the stable language identifier used in Rust event names.</summary>
        public string LanguageId => "rust";

        /// <summary>Returns the Rust file extension patterns handled by this module.</summary>
        /// <returns>The extension <c>.rs</c>.</returns>
        public IReadOnlyList<string> GetSupportedExtensions() => [".rs"];
    }
}
