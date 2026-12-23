using System.Collections.Generic;
using AioMcp.Plugins.CodeIntelligence.Sdk.Grammar;
using AioMcp.Plugins.CodeIntelligence.Sdk.Tokenisation;
using static AioMcp.Plugins.CodeIntelligence.Sdk.Grammar.Grammar;

namespace AioMcp.Plugins.CodeIntelligence.Rust
{
    /// <summary>
    /// Builds the declarative Rust document grammar using the Code Intelligence SDK combinators.
    /// The builder only composes SDK grammar rules and AST node builders; compilation, tokenisation
    /// and parsing are performed entirely by the shared Code Intelligence engine.
    /// </summary>
    internal sealed class RustGrammarBuilder
    {
        private readonly IGrammarEngine _engine;

        private GrammarRule _identifier = null!;
        private GrammarRule _pathSegment = null!;
        private GrammarRule _typePathWithName = null!;
        private GrammarRule _attributes = null!;
        private GrammarRule _visibility = null!;
        private GrammarRule _parenBlock = null!;
        private GrammarRule _bracketBlock = null!;
        private GrammarRule _braceBlock = null!;
        private GrammarRule _angleBlock = null!;
        private GrammarRule _genericParameterList = null!;
        private GrammarRule _parameter = null!;
        private GrammarRule _parameterList = null!;
        private GrammarRule _returnType = null!;
        private GrammarRule _whereClause = null!;
        private GrammarRule _functionPattern = null!;

        private GrammarRule _functionRule = null!;
        private GrammarRule _methodRule = null!;
        private GrammarRule _fieldRule = null!;
        private GrammarRule _variantRule = null!;
        private GrammarRule _constRule = null!;
        private GrammarRule _staticRule = null!;
        private GrammarRule _typeAliasRule = null!;
        private GrammarRule _macroRule = null!;
        private GrammarRule _useRule = null!;
        private GrammarRule _structBody = null!;
        private GrammarRule _enumBody = null!;
        private GrammarRule _implBody = null!;
        private GrammarRule _traitBody = null!;
        private GrammarRule _structRule = null!;
        private GrammarRule _enumRule = null!;
        private GrammarRule _traitRule = null!;
        private GrammarRule _implRule = null!;
        private GrammarRule _externBlockRule = null!;
        private GrammarRule _moduleItem = null!;
        private GrammarRule _modRule = null!;
        private GrammarRule _topLevel = null!;

        internal RustGrammarBuilder(IGrammarEngine engine)
        {
            _engine = engine;
        }

        internal void RegisterDocument()
        {
            BuildSharedRules();
            BuildDeclarationRules();
            BuildContainerRules();
            BuildTopLevelRule();

            var document = ZeroOrMore(_topLevel)
                .Node(AstNodeType.Document, "Document", (context, fields) => new AstNode(
                    "Document",
                    context.Start,
                    context.End,
                    children: context.Children,
                    fields: fields,
                    nodeType: AstNodeType.Document));

            _engine.Register(document);
        }

        private void BuildSharedRules()
        {
            _identifier = Token.Exact(TokenKind.Identifier);
            _parenBlock = RecursiveDelimited('(', ')');
            _bracketBlock = RecursiveDelimited('[', ']');
            _braceBlock = RecursiveDelimited('{', '}');
            _angleBlock = RecursiveAngle();
            _genericParameterList = _angleBlock;

            // Rust raw identifiers and paths may start with self/Self/super/crate keywords.
            _pathSegment = Choice(
                _identifier,
                Token.Exact(TokenKind.KeywordThis),
                Token.Exact(TokenKind.KeywordSuper),
                Token.Exact(TokenKind.KeywordPackage));
            _typePathWithName = Sequence(
                ZeroOrMore(Sequence(_pathSegment, Token.Character(':'), Token.Character(':'))),
                _pathSegment.As("name"));

            _attributes = ZeroOrMore(Sequence(
                Token.Character('#'),
                Optional(Token.Character('!')),
                _bracketBlock));
            _visibility = Sequence(Token.Text("pub"), Optional(_parenBlock));

            BuildParameterRules();
            BuildSignatureRules();
        }

        private void BuildParameterRules()
        {
            var parameterType = Sequence(
                Token.Character(':'),
                SkipBalanced(false, StopChars(',', ')')));
            var selfPrefix = ZeroOrMore(Choice(
                Token.Character('&'),
                Token.Exact(TokenKind.KeywordMutable),
                Token.Exact(TokenKind.String),
                _identifier));

            var selfParameter = Sequence(
                    selfPrefix,
                    Token.Text("self").As("name"),
                    Optional(parameterType))
                .Node(AstNodeType.Parameter, "Parameter", (context, fields) => new AstNode(
                    "Parameter",
                    context.Start,
                    context.End,
                    fields: fields,
                    nodeType: AstNodeType.Parameter));

            var namedParameter = Sequence(
                    ZeroOrMore(_attributes),
                    Optional(Token.Exact(TokenKind.KeywordMutable)),
                    _identifier.As("name"),
                    Optional(parameterType))
                .Node(AstNodeType.Parameter, "Parameter", (context, fields) => new AstNode(
                    "Parameter",
                    context.Start,
                    context.End,
                    fields: fields,
                    nodeType: AstNodeType.Parameter));

            var patternParameter = OneOrMore(Sequence(
                    Not(StopChars(',', ')')),
                    Choice(_parenBlock, _bracketBlock, _braceBlock, _angleBlock, Token.AnyToken())))
                .Node(AstNodeType.Parameter, "Parameter", (context, fields) => new AstNode(
                    "Parameter",
                    context.Start,
                    context.End,
                    fields: fields,
                    nodeType: AstNodeType.Parameter));

            _parameter = Choice(selfParameter, namedParameter, patternParameter);
            _parameterList = Between(
                Token.Character('('),
                SeparatedList(_parameter, Token.Character(','), allowTrailing: true),
                Token.Character(')'));
        }

        private void BuildSignatureRules()
        {
            var returnStop = StopChoice(
                Token.Character('{'),
                Token.Character(';'),
                Token.Text("where"));
            _returnType = Sequence(
                Token.Character('-'),
                Token.Character('>'),
                SkipBalanced(false, returnStop));

            _whereClause = Sequence(
                Token.Text("where"),
                SkipBalanced(false, StopChoice(Token.Character('{'), Token.Character(';'))));

            var modifiers = ZeroOrMore(Choice(
                Token.Text("async"),
                Token.Text("unsafe"),
                Token.Text("const"),
                Token.Text("default"),
                Sequence(Token.Text("extern"), Optional(Token.Exact(TokenKind.String)))));

            _functionPattern = Sequence(
                _attributes,
                Optional(_visibility),
                modifiers,
                Token.Exact(TokenKind.KeywordFunction),
                _identifier.As("name"),
                Optional(_genericParameterList),
                _parameterList,
                Optional(_returnType),
                Optional(_whereClause),
                Choice(_braceBlock, Token.Character(';')));

            _functionRule = WithChildren(_functionPattern, AstNodeType.Function, "Function");
            _methodRule = WithChildren(_functionPattern, AstNodeType.Method, "Method");
        }

        private void BuildDeclarationRules()
        {
            _fieldRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    _identifier.As("name"),
                    Token.Character(':'),
                    SkipBalanced(false, StopChars(',', '}')),
                    Optional(Token.Character(','))),
                AstNodeType.Field,
                "Field");

            _variantRule = WithChildren(
                Sequence(
                    _attributes,
                    _identifier.As("name"),
                    Optional(Choice(
                        Sequence(_parenBlock, Optional(_whereClause)),
                        Sequence(
                            Token.Character('{'),
                            ZeroOrMore(Choice(_fieldRule, Sequence(Not(Token.Character('}')), Token.AnyToken()))),
                            Token.Character('}')))),
                    Optional(Sequence(
                        Token.Character('='),
                        SkipBalanced(true, StopChars(',', '}')))),
                    Optional(Token.Character(','))),
                AstNodeType.Field,
                "Variant");

            _constRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Token.Text("const"),
                    _identifier.As("name"),
                    Token.Character(':'),
                    SkipBalanced(false, StopChoice(Token.Character('='), Token.Character(';'))),
                    Optional(Sequence(
                        Token.Character('='),
                        SkipBalanced(true, StopChars(';')))),
                    Token.Character(';')),
                AstNodeType.Constant,
                "Constant");

            _staticRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Token.Text("static"),
                    Optional(Token.Text("mut")),
                    _identifier.As("name"),
                    Token.Character(':'),
                    SkipBalanced(false, StopChoice(Token.Character('='), Token.Character(';'))),
                    Optional(Sequence(
                        Token.Character('='),
                        SkipBalanced(true, StopChars(';')))),
                    Token.Character(';')),
                AstNodeType.Variable,
                "Variable");

            _typeAliasRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Token.Text("type"),
                    _identifier.As("name"),
                    Optional(_genericParameterList),
                    Choice(
                        Sequence(
                            Token.Character('='),
                            SkipBalanced(true, StopChars(';')),
                            Optional(Token.Character(';'))),
                        Sequence(
                            Optional(Sequence(
                                Token.Character(':'),
                                SkipBalanced(false, StopChars(';')))),
                            Token.Character(';')))),
                AstNodeType.TypeAlias,
                "TypeAlias");

            _macroRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Choice(
                        Sequence(
                            Token.Text("macro_rules"),
                            Token.Character('!'),
                            _identifier.As("name"),
                            Choice(_braceBlock, _parenBlock, _bracketBlock, Token.Character(';'))),
                        Sequence(
                            Token.Text("macro"),
                            _identifier.As("name"),
                            Optional(_parenBlock),
                            _braceBlock))),
                AstNodeType.Macro,
                "Macro");

            _useRule = Sequence(
                _attributes,
                Optional(_visibility),
                Token.Text("use"),
                ZeroOrMore(Choice(
                    _braceBlock,
                    Sequence(Not(Token.Character(';')), Token.AnyToken()))),
                Token.Character(';'));
        }

        private void BuildContainerRules()
        {
            _structBody = Between(
                Token.Character('{'),
                ZeroOrMore(Choice(_fieldRule, Sequence(Not(Token.Character('}')), Token.AnyToken()))),
                Token.Character('}'));

            _enumBody = Between(
                Token.Character('{'),
                ZeroOrMore(Choice(_variantRule, Sequence(Not(Token.Character('}')), Token.AnyToken()))),
                Token.Character('}'));

            var associatedItems = Recursive(() => Choice(
                _useRule,
                _methodRule,
                _typeAliasRule,
                _constRule,
                _macroRule,
                Sequence(Not(Token.Character('}')), Token.AnyToken())));

            _implBody = Between(
                Token.Character('{'),
                ZeroOrMore(associatedItems),
                Token.Character('}'));

            _traitBody = Between(
                Token.Character('{'),
                ZeroOrMore(associatedItems),
                Token.Character('}'));

            var structKeyword = Choice(Token.Exact(TokenKind.KeywordStruct), Token.Text("union"));
            _structRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    structKeyword,
                    _identifier.As("name"),
                    Optional(_genericParameterList),
                    Choice(
                        Sequence(Optional(_whereClause), _structBody),
                        Sequence(_parenBlock, Optional(_whereClause), Token.Character(';')),
                        Sequence(Optional(_whereClause), Token.Character(';')))),
                AstNodeType.Struct,
                "Struct");

            _enumRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Token.Exact(TokenKind.KeywordEnum),
                    _identifier.As("name"),
                    Optional(_genericParameterList),
                    Optional(_whereClause),
                    _enumBody),
                AstNodeType.Enum,
                "Enum");

            _traitRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    ZeroOrMore(Choice(Token.Text("unsafe"), Token.Text("auto"))),
                    Token.Exact(TokenKind.KeywordTrait),
                    _identifier.As("name"),
                    Optional(_genericParameterList),
                    Optional(Sequence(
                        Token.Character(':'),
                        SkipBalanced(false, StopChoice(
                            Token.Character('{'),
                            Token.Character(';'),
                            Token.Text("where"))))),
                    Optional(_whereClause),
                    _traitBody),
                AstNodeType.Trait,
                "Trait");

            // Trait impl: impl<...> Trait<...> for Type<...> { ... }
            var traitImpl = Sequence(
                _attributes,
                Optional(Token.Text("unsafe")),
                Token.Text("impl"),
                Optional(_genericParameterList),
                ZeroOrMore(Sequence(
                    Not(Token.Text("for")),
                    Not(Token.Character('{')),
                    Not(Token.Character(';')),
                    Token.AnyToken())),
                Token.Text("for"),
                _typePathWithName,
                Optional(_genericParameterList),
                Optional(_whereClause),
                _implBody);

            // Inherent impl: impl<...> Type<...> { ... }
            // Impl blocks use a container node so associated items qualify as Type.method / Type.CONST.
            var inherentImpl = Sequence(
                _attributes,
                Optional(Token.Text("unsafe")),
                Token.Text("impl"),
                Optional(_genericParameterList),
                _typePathWithName,
                Optional(_genericParameterList),
                Optional(_whereClause),
                _implBody);

            _implRule = Choice(traitImpl, inherentImpl)
                .Node(AstNodeType.Class, "Impl", (context, fields) => new AstNode(
                    "Impl",
                    context.Start,
                    context.End,
                    children: context.Children,
                    fields: fields,
                    nodeType: AstNodeType.Class));

            _externBlockRule = Sequence(
                _attributes,
                Optional(_visibility),
                Token.Text("extern"),
                Choice(
                    Sequence(
                        Token.Text("crate"),
                        _identifier,
                        Optional(Sequence(Token.Text("as"), _identifier)),
                        Token.Character(';')),
                    Sequence(
                        Optional(Token.Exact(TokenKind.String)),
                        Between(
                            Token.Character('{'),
                            ZeroOrMore(Choice(
                                _functionRule,
                                _staticRule,
                                _constRule,
                                Sequence(Not(Token.Character('}')), Token.AnyToken()))),
                            Token.Character('}')))));
        }

        private void BuildTopLevelRule()
        {
            var moduleItems = Recursive(() => Choice(
                _useRule,
                _functionRule,
                _structRule,
                _enumRule,
                _traitRule,
                _implRule,
                _typeAliasRule,
                _constRule,
                _staticRule,
                _macroRule,
                _modRule,
                _externBlockRule,
                Sequence(Not(Token.Character('}')), Token.AnyToken())));

            _moduleItem = moduleItems;
            _modRule = WithChildren(
                Sequence(
                    _attributes,
                    Optional(_visibility),
                    Token.Exact(TokenKind.KeywordModule),
                    _identifier.As("name"),
                    Choice(
                        Token.Character(';'),
                        Between(Token.Character('{'), ZeroOrMore(moduleItems), Token.Character('}')))),
                AstNodeType.Module,
                "Module");

            _topLevel = Choice(
                _useRule,
                _functionRule,
                _structRule,
                _enumRule,
                _traitRule,
                _implRule,
                _typeAliasRule,
                _constRule,
                _staticRule,
                _macroRule,
                _modRule,
                _externBlockRule,
                Token.AnyToken());
        }

        private GrammarRule SkipBalanced(bool includeBraces, GrammarRule stop)
        {
            var alternatives = new List<GrammarRule>
            {
                _parenBlock,
                _bracketBlock,
                _angleBlock
            };
            if (includeBraces)
            {
                alternatives.Add(_braceBlock);
            }

            alternatives.Add(Sequence(Not(stop), Token.AnyToken()));
            return ZeroOrMore(Choice(alternatives.ToArray()));
        }

        private static GrammarRule StopChars(params char[] characters)
        {
            var rules = new GrammarRule[characters.Length];
            for (var i = 0; i < characters.Length; i++)
            {
                rules[i] = Token.Character(characters[i]);
            }

            return rules.Length == 1 ? rules[0] : Choice(rules);
        }

        private static GrammarRule StopChoice(params GrammarRule[] rules) =>
            rules.Length == 1 ? rules[0] : Choice(rules);

        private static GrammarRule RecursiveDelimited(char open, char close)
        {
            GrammarRule block = null!;
            block = Recursive(() => Between(
                Token.Character(open),
                ZeroOrMore(Choice(
                    block,
                    Sequence(Not(Token.Character(close)), Token.AnyToken()))),
                Token.Character(close)));
            return block;
        }

        private static GrammarRule RecursiveAngle()
        {
            GrammarRule block = null!;
            block = Recursive(() => Between(
                Token.Character('<'),
                ZeroOrMore(Choice(
                    block,
                    Sequence(Token.Character('-'), Token.Character('>')),
                    Sequence(Token.Character('='), Token.Character('>')),
                    Sequence(Not(Token.Character('>')), Token.AnyToken()))),
                Token.Character('>')));
            return block;
        }

        private static GrammarRule WithChildren(GrammarRule rule, AstNodeType nodeType, string kind) =>
            rule.Node(nodeType, kind, (context, fields) => new AstNode(
                kind,
                context.Start,
                context.End,
                children: context.Children,
                fields: fields,
                nodeType: nodeType));
    }
}
