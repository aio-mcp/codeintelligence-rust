using AioMcp.Plugins.CodeIntelligence.Sdk.Syntax;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;

namespace AioMcp.Plugins.CodeIntelligence.Rust
{
    /// <summary>
    /// Registers Rust keywords, primitive type names, string, raw-string, byte-string, character and
    /// lifetime literal forms and comment rules with the shared Code Intelligence tokeniser.
    /// </summary>
    public sealed class RustSyntaxContributor : ISyntaxContributor
    {
        private static readonly (string Keyword, TokenKind Kind)[] Keywords =
        [
            ("as", TokenKind.KeywordAs),
            ("async", TokenKind.KeywordAsync),
            ("await", TokenKind.KeywordAwait),
            ("break", TokenKind.KeywordBreak),
            ("const", TokenKind.KeywordConst),
            ("continue", TokenKind.KeywordContinue),
            ("crate", TokenKind.KeywordPackage),
            ("default", TokenKind.KeywordDefault),
            ("dyn", TokenKind.KeywordType),
            ("else", TokenKind.KeywordElse),
            ("enum", TokenKind.KeywordEnum),
            ("extern", TokenKind.KeywordExtern),
            ("false", TokenKind.KeywordFalse),
            ("fn", TokenKind.KeywordFunction),
            ("for", TokenKind.KeywordFor),
            ("if", TokenKind.KeywordIf),
            ("impl", TokenKind.Keyword),
            ("in", TokenKind.KeywordIn),
            ("let", TokenKind.KeywordLet),
            ("loop", TokenKind.Keyword),
            ("macro", TokenKind.KeywordMacro),
            ("macro_rules", TokenKind.KeywordMacro),
            ("match", TokenKind.KeywordMatch),
            ("mod", TokenKind.KeywordModule),
            ("move", TokenKind.Keyword),
            ("mut", TokenKind.KeywordMutable),
            ("pub", TokenKind.KeywordPublic),
            ("ref", TokenKind.KeywordRef),
            ("return", TokenKind.KeywordReturn),
            ("self", TokenKind.KeywordThis),
            ("Self", TokenKind.KeywordThis),
            ("static", TokenKind.KeywordStatic),
            ("struct", TokenKind.KeywordStruct),
            ("super", TokenKind.KeywordSuper),
            ("trait", TokenKind.KeywordTrait),
            ("true", TokenKind.KeywordTrue),
            ("type", TokenKind.KeywordType),
            ("union", TokenKind.Keyword),
            ("unsafe", TokenKind.KeywordUnsafe),
            ("use", TokenKind.KeywordUsing),
            ("where", TokenKind.KeywordWhere),
            ("while", TokenKind.KeywordWhile),
            ("auto", TokenKind.Keyword),
            ("box", TokenKind.Keyword),
            ("yield", TokenKind.KeywordYield),
            ("bool", TokenKind.KeywordType),
            ("char", TokenKind.KeywordType),
            ("str", TokenKind.KeywordType),
            ("i8", TokenKind.KeywordType),
            ("i16", TokenKind.KeywordType),
            ("i32", TokenKind.KeywordType),
            ("i64", TokenKind.KeywordType),
            ("i128", TokenKind.KeywordType),
            ("isize", TokenKind.KeywordType),
            ("u8", TokenKind.KeywordType),
            ("u16", TokenKind.KeywordType),
            ("u32", TokenKind.KeywordType),
            ("u64", TokenKind.KeywordType),
            ("u128", TokenKind.KeywordType),
            ("usize", TokenKind.KeywordType),
            ("f32", TokenKind.KeywordType),
            ("f64", TokenKind.KeywordType)
        ];

        private const int MaxRawStringHashes = 6;

        /// <summary>Registers Rust keyword, literal and comment rules.</summary>
        /// <param name="registration">The system-provided syntax registration surface.</param>
        public void RegisterTokenKinds(ISyntaxRegistration registration)
        {
            RegisterKeywords(registration);
            RegisterLiteralsAndComments(registration);
        }

        private static void RegisterKeywords(ISyntaxRegistration registration)
        {
            foreach (var (keyword, kind) in Keywords)
            {
                registration.When(keyword, kind);
            }
        }

        private static void RegisterLiteralsAndComments(ISyntaxRegistration registration)
        {
            registration.RegisterStringType('"');
            registration.AddCustomStringReader("'", ReadCharLiteralOrLifetime);
            registration.AddCustomStringReader("b'", ReadByteCharLiteral);
            registration.AddCustomStringReader("b\"");
            registration.AddCustomStringReader("c\"");

            foreach (var prefix in new[] { "r", "br", "cr" })
            {
                for (var hashes = 0; hashes <= MaxRawStringHashes; hashes++)
                {
                    var opening = prefix + new string('#', hashes) + "\"";
                    registration.AddCustomStringReader(opening, CreateRawStringReader(hashes));
                }
            }

            registration.RegisterLineComment("//");
            registration.RegisterBlockComment("/*", "*/");
        }

        /// <summary>
        /// Distinguishes Rust character literals (<c>'a'</c>, <c>'\n'</c>, <c>'😀'</c>) from
        /// lifetime tokens (<c>'a</c>, <c>'static</c>). Lifetimes fall back to a single quote token so
        /// the following identifier remains a separate token for generic and reference parsing.
        /// </summary>
        private static int ReadCharLiteralOrLifetime(ReadOnlySpan<char> source, int contentStart)
        {
            if (contentStart >= source.Length)
            {
                return contentStart;
            }

            var c = source[contentStart];
            if (c == '\'')
            {
                return contentStart;
            }

            if (c == '\\')
            {
                return ScanCharBody(source, contentStart, contentStart);
            }

            if (contentStart + 1 < source.Length && source[contentStart + 1] == '\'')
            {
                return contentStart + 2;
            }

            if (char.IsHighSurrogate(c) &&
                contentStart + 2 < source.Length &&
                char.IsLowSurrogate(source[contentStart + 1]) &&
                source[contentStart + 2] == '\'')
            {
                return contentStart + 3;
            }

            return contentStart;
        }

        private static int ReadByteCharLiteral(ReadOnlySpan<char> source, int contentStart)
        {
            if (contentStart >= source.Length)
            {
                return contentStart;
            }

            return ScanCharBody(source, contentStart, contentStart);
        }

        private static int ScanCharBody(ReadOnlySpan<char> source, int index, int fallback)
        {
            var limit = Math.Min(source.Length, index + 12);
            while (index < limit)
            {
                var c = source[index];
                if (c == '\'')
                {
                    return index + 1;
                }

                if (c == '\n' || c == '\r')
                {
                    return fallback;
                }

                if (c == '\\')
                {
                    index += index + 1 < limit ? 2 : 1;
                    continue;
                }

                index++;
            }

            return fallback;
        }

        /// <summary>Creates a reader for raw string literals with the given number of delimiter hashes.</summary>
        private static CustomStringReader CreateRawStringReader(int hashes)
        {
            return (source, contentStart) =>
            {
                for (var i = contentStart; i < source.Length; i++)
                {
                    if (source[i] != '"')
                    {
                        continue;
                    }

                    var closing = i + 1;
                    var matched = 0;
                    while (matched < hashes && closing + matched < source.Length && source[closing + matched] == '#')
                    {
                        matched++;
                    }

                    if (matched == hashes)
                    {
                        return closing + matched;
                    }
                }

                return source.Length;
            };
        }
    }
}
