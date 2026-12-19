using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace TurkishI.Analyzers.CodeFixes;

/// <summary>TRI001: ToUpper()/ToLower() → ToUpperInvariant()/ToLowerInvariant().</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CaseConversionCodeFixProvider)), Shared]
public sealed class CaseConversionCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(Descriptors.CaseConversionWithoutCulture.Id);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root?.FindNode(context.Span, getInnermostNodeForTie: true) is not SimpleNameSyntax name)
        {
            return;
        }

        var replacement = name.Identifier.ValueText + "Invariant";
        context.RegisterCodeFix(
            CodeAction.Create(
                title: $"Use {replacement}()",
                createChangedDocument: ct => ReplaceAsync(context.Document, name, replacement, ct),
                equivalenceKey: nameof(CaseConversionCodeFixProvider)),
            context.Diagnostics);
    }

    private static async Task<Document> ReplaceAsync(Document document, SimpleNameSyntax name, string replacement, CancellationToken ct)
    {
        var root = await document.GetSyntaxRootAsync(ct).ConfigureAwait(false);
        var newName = SyntaxFactory.IdentifierName(replacement).WithTriviaFrom(name);
        return document.WithSyntaxRoot(root!.ReplaceNode(name, newName));
    }
}
