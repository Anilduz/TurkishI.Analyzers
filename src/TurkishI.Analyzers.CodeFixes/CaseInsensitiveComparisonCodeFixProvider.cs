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

/// <summary>TRI003: a.ToLower() == b.ToLower() → string.Equals(a, b, StringComparison.OrdinalIgnoreCase).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CaseInsensitiveComparisonCodeFixProvider)), Shared]
public sealed class CaseInsensitiveComparisonCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(Descriptors.CaseInsensitiveComparisonViaConversion.Id);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root?.FindNode(context.Span, getInnermostNodeForTie: true) is not BinaryExpressionSyntax binary
            || UnwrapReceiver(binary.Left) is not { } left
            || UnwrapReceiver(binary.Right) is not { } right)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                title: "Use string.Equals(..., StringComparison.OrdinalIgnoreCase)",
                createChangedDocument: ct => RewriteAsync(context.Document, binary, left, right, ct),
                equivalenceKey: nameof(CaseInsensitiveComparisonCodeFixProvider)),
            context.Diagnostics);
    }

    private static ExpressionSyntax? UnwrapReceiver(ExpressionSyntax expression) =>
        expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }
            ? access.Expression
            : null;

    private static async Task<Document> RewriteAsync(
        Document document, BinaryExpressionSyntax binary, ExpressionSyntax left, ExpressionSyntax right, CancellationToken ct)
    {
        var root = await document.GetSyntaxRootAsync(ct).ConfigureAwait(false);

        ExpressionSyntax replacement = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.StringKeyword)),
                SyntaxFactory.IdentifierName("Equals")),
            SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
            {
                SyntaxFactory.Argument(left.WithoutTrivia()),
                SyntaxFactory.Argument(right.WithoutTrivia()),
                SyntaxFactory.Argument(
                    SyntaxFactory.ParseExpression("global::System.StringComparison.OrdinalIgnoreCase")
                    .WithAdditionalAnnotations(Simplifier.Annotation)),
            })));

        if (binary.IsKind(SyntaxKind.NotEqualsExpression))
        {
            replacement = SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, replacement);
        }

        replacement = replacement.WithTriviaFrom(binary);
        var newDocument = document.WithSyntaxRoot(root!.ReplaceNode(binary, replacement));
        return await Simplifier.ReduceAsync(newDocument, Simplifier.Annotation, cancellationToken: ct).ConfigureAwait(false);
    }
}
