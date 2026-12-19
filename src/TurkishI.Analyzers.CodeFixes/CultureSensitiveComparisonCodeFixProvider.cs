using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;

namespace TurkishI.Analyzers.CodeFixes;

/// <summary>TRI002: append StringComparison.Ordinal / OrdinalIgnoreCase to the call.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CultureSensitiveComparisonCodeFixProvider)), Shared]
public sealed class CultureSensitiveComparisonCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(Descriptors.CultureSensitiveComparison.Id);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var invocation = root?.FindNode(context.Span, getInnermostNodeForTie: true)
            .FirstAncestorOrSelf<InvocationExpressionSyntax>();
        if (invocation is null)
        {
            return;
        }

        foreach (var member in new[] { "Ordinal", "OrdinalIgnoreCase" })
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: $"Pass StringComparison.{member}",
                    createChangedDocument: ct => AddArgumentAsync(context.Document, invocation, member, ct),
                    equivalenceKey: nameof(CultureSensitiveComparisonCodeFixProvider) + member),
                context.Diagnostics);
        }
    }

    private static async Task<Document> AddArgumentAsync(Document document, InvocationExpressionSyntax invocation, string member, CancellationToken ct)
    {
        var root = await document.GetSyntaxRootAsync(ct).ConfigureAwait(false);

        var comparison = SyntaxFactory.ParseExpression("global::System.StringComparison." + member)
            .WithAdditionalAnnotations(Simplifier.Annotation);

        var newInvocation = invocation.AddArgumentListArguments(SyntaxFactory.Argument(comparison));
        var newDocument = document.WithSyntaxRoot(root!.ReplaceNode(invocation, newInvocation));
        return await Simplifier.ReduceAsync(newDocument, Simplifier.Annotation, cancellationToken: ct).ConfigureAwait(false);
    }
}
