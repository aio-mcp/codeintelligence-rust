using AioMcp.Plugins.CodeIntelligence.Sdk.Grammar;

namespace AioMcp.Plugins.CodeIntelligence.Rust
{
    /// <summary>
    /// Declarative Rust grammar covering use/mod declarations, functions, methods, structs, enums and
    /// variants, traits, impl blocks, fields, constants, statics, type aliases, macros and parameters.
    /// </summary>
    public sealed class RustGrammarContributor : IGrammarContributor
    {
        /// <summary>Registers the Rust root document grammar with the grammar engine.</summary>
        /// <param name="engine">The system-provided grammar rule engine.</param>
        public void RegisterGrammar(IGrammarEngine engine)
        {
            new RustGrammarBuilder(engine).RegisterDocument();
        }
    }
}
